using MediStock.Siniflar;
using Microsoft.Data.Sqlite;

namespace MediStock;

internal sealed record MedicineRecord(long Id, Ilac Medicine);
internal sealed record EmployeeRecord(long Id, Kullanici Employee);

internal sealed class StockDatabase
{
    private readonly string path;
    private readonly string connectionString;
    private bool initialized;

    internal StockDatabase()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MediStock", "medistock.db"))
    {
    }

    internal StockDatabase(string path)
    {
        this.path = Path.GetFullPath(path);
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = this.path,
            DefaultTimeout = 5
        }.ToString();
    }

    private void Initialize()
    {
        if (initialized)
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using var connection = Open();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version;";
        var version = (long)command.ExecuteScalar()!;

        if (version == 0)
        {
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS Medicines (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Quantity INTEGER NOT NULL CHECK (Quantity BETWEEN 0 AND 2147483647)
                );
                CREATE TABLE IF NOT EXISTS Employees (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Role TEXT NOT NULL CHECK (Role IN ('Çalışan', 'Yönetici'))
                );
                INSERT INTO Employees (Name, Role)
                SELECT Name, 'Çalışan'
                FROM (SELECT 'Selin' AS Name UNION ALL SELECT 'Mustafa')
                WHERE NOT EXISTS (SELECT 1 FROM Employees);
                """;
            command.ExecuteNonQuery();
        }

        if (version < 2)
        {
            command.CommandText = """
                CREATE TABLE Accounts (
                    Id INTEGER PRIMARY KEY CHECK (Id = 1),
                    Username TEXT NOT NULL,
                    PasswordSalt BLOB NOT NULL,
                    PasswordHash BLOB NOT NULL,
                    PasswordIterations INTEGER NOT NULL,
                    RecoveryHash BLOB NOT NULL,
                    FailedAttempts INTEGER NOT NULL DEFAULT 0,
                    RetryAfter INTEGER NOT NULL DEFAULT 0
                );
                PRAGMA user_version = 2;
                """;
            command.ExecuteNonQuery();
        }

        transaction.Commit();
        initialized = true;
    }

    internal List<MedicineRecord> ReadMedicines()
    {
        using var connection = Connect();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, Quantity FROM Medicines ORDER BY Id;";
        using var reader = command.ExecuteReader();
        var records = new List<MedicineRecord>();
        while (reader.Read())
        {
            records.Add(new MedicineRecord(reader.GetInt64(0), new Ilac(reader.GetString(1), reader.GetInt32(2))));
        }
        return records;
    }

    internal List<EmployeeRecord> ReadEmployees()
    {
        using var connection = Connect();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, Role FROM Employees ORDER BY Id;";
        using var reader = command.ExecuteReader();
        var records = new List<EmployeeRecord>();
        while (reader.Read())
        {
            records.Add(new EmployeeRecord(reader.GetInt64(0), new Kullanici(reader.GetString(1), reader.GetString(2))));
        }
        return records;
    }

    internal void AddMedicine(Ilac medicine) => Execute(
        "INSERT INTO Medicines (Name, Quantity) VALUES ($name, $quantity);",
        ("$name", medicine.IlacAdi), ("$quantity", medicine.Miktar));

    internal bool UpdateMedicine(MedicineRecord original, Ilac medicine) => Execute(
        """
        UPDATE Medicines SET Name = $name, Quantity = $quantity
        WHERE Id = $id AND Name = $originalName AND Quantity = $originalQuantity;
        """,
        ("$id", original.Id), ("$name", medicine.IlacAdi), ("$quantity", medicine.Miktar),
        ("$originalName", original.Medicine.IlacAdi), ("$originalQuantity", original.Medicine.Miktar)) == 1;

    internal int? ApplyStockMovement(long id, IStokIslemi movement)
    {
        using var connection = Connect();
        // Acquire the write lock before reading the starting quantity.
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT Quantity FROM Medicines WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        if (command.ExecuteScalar() is not long currentQuantity)
            return null;

        int newQuantity = movement.YeniMiktariHesapla((int)currentQuantity);
        command.CommandText = "UPDATE Medicines SET Quantity = $quantity WHERE Id = $id;";
        command.Parameters.AddWithValue("$quantity", newQuantity);
        command.ExecuteNonQuery();
        transaction.Commit();
        return newQuantity;
    }

    internal bool DeleteMedicine(long id) => Execute(
        "DELETE FROM Medicines WHERE Id = $id;", ("$id", id)) == 1;

    internal void AddEmployee(Kullanici employee) => Execute(
        "INSERT INTO Employees (Name, Role) VALUES ($name, $role);",
        ("$name", employee.KullaniciAdi), ("$role", employee.Rol));

    internal bool DeleteEmployee(long id) => Execute(
        "DELETE FROM Employees WHERE Id = $id;", ("$id", id)) == 1;

    private int Execute(string sql, params (string Name, object Value)[] parameters)
    {
        using var connection = Connect();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);
        return command.ExecuteNonQuery();
    }

    internal SqliteConnection Connect()
    {
        Initialize();
        return Open();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
