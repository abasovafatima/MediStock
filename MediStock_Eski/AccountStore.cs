using Microsoft.Data.Sqlite;
using System.Security.Cryptography;

namespace MediStock;

internal sealed class AccountStore(StockDatabase database)
{
    private const int MaximumFailedAttempts = 5;
    private const int RetryDelaySeconds = 60;

    internal bool HasAccount()
    {
        using var connection = database.Connect();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM Accounts WHERE Id = 1);";
        return (long)command.ExecuteScalar()! == 1;
    }

    internal string? CreateInitialAccount(string username, string password)
    {
        username = username.Trim();
        if (!AccountCredentials.IsValidUsername(username))
            throw new ArgumentException("Geçerli bir kullanıcı adı gerekli.", nameof(username));
        var (salt, passwordHash) = CreatePasswordHash(password);
        var (code, recoveryHash) = AccountCredentials.GenerateRecoveryCode();

        using var connection = database.Connect();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Accounts (Id, Username, PasswordSalt, PasswordHash, PasswordIterations, RecoveryHash)
            VALUES (1, $username, $salt, $passwordHash, $iterations, $recoveryHash)
            ON CONFLICT(Id) DO NOTHING;
            """;
        command.Parameters.AddWithValue("$username", username);
        BindNewCredentials(command, salt, passwordHash, recoveryHash);
        return command.ExecuteNonQuery() == 1 ? code : null;
    }

    internal bool VerifyLogin(string username, string password)
    {
        if (password.Length > AccountCredentials.PasswordInputLimit ||
            AccountCredentials.NormalizePassword(password) is not { } normalized)
            return false;

        using var connection = database.Connect();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        var account = ReadAccount(command);
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (account is null || account.RetryAfter > now)
            return false;

        byte[] candidate = AccountCredentials.HashPassword(normalized, account.PasswordSalt, account.PasswordIterations);
        bool matches = CryptographicOperations.FixedTimeEquals(candidate, account.PasswordHash) &&
            string.Equals(username.Trim(), account.Username, StringComparison.OrdinalIgnoreCase);
        RecordAttempt(command, account, now, matches);
        transaction.Commit();
        return matches;
    }

    internal string? ResetPassword(string username, string recoveryCode, string newPassword)
    {
        username = username.Trim();
        using var connection = database.Connect();
        // Code verification and replacement must succeed in the same transaction.
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        var account = ReadAccount(command);
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (account is null || account.RetryAfter > now)
            return null;

        if (!AccountCredentials.MatchesRecoveryCode(recoveryCode, account.RecoveryHash) ||
            !string.Equals(username, account.Username, StringComparison.OrdinalIgnoreCase))
        {
            RecordAttempt(command, account, now, success: false);
            transaction.Commit();
            return null;
        }

        var (salt, passwordHash) = CreatePasswordHash(newPassword);
        var (replacementCode, recoveryHash) = AccountCredentials.GenerateRecoveryCode();
        command.CommandText = """
            UPDATE Accounts SET PasswordSalt = $salt, PasswordHash = $passwordHash,
                PasswordIterations = $iterations, RecoveryHash = $recoveryHash,
                FailedAttempts = 0, RetryAfter = 0
            WHERE Id = 1;
            """;
        BindNewCredentials(command, salt, passwordHash, recoveryHash);
        command.ExecuteNonQuery();
        transaction.Commit();
        return replacementCode;
    }

    private static (byte[] Salt, byte[] Hash) CreatePasswordHash(string password)
    {
        if (AccountCredentials.NewPasswordError(password) is { } error)
            throw new ArgumentException(error, nameof(password));
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        return (salt, AccountCredentials.HashPassword(AccountCredentials.NormalizePassword(password)!,
            salt, AccountCredentials.PasswordIterations));
    }

    private static void BindNewCredentials(SqliteCommand command, byte[] salt, byte[] passwordHash, byte[] recoveryHash)
    {
        command.Parameters.AddWithValue("$salt", salt);
        command.Parameters.AddWithValue("$passwordHash", passwordHash);
        command.Parameters.AddWithValue("$iterations", AccountCredentials.PasswordIterations);
        command.Parameters.AddWithValue("$recoveryHash", recoveryHash);
    }

    private static Account? ReadAccount(SqliteCommand command)
    {
        command.CommandText = """
            SELECT Username, PasswordSalt, PasswordHash, PasswordIterations, RecoveryHash, FailedAttempts, RetryAfter
            FROM Accounts WHERE Id = 1;
            """;
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;
        return new Account(reader.GetString(0), reader.GetFieldValue<byte[]>(1), reader.GetFieldValue<byte[]>(2),
            reader.GetInt32(3), reader.GetFieldValue<byte[]>(4), reader.GetInt32(5), reader.GetInt64(6));
    }

    private static void RecordAttempt(SqliteCommand command, Account account, long now, bool success)
    {
        int failures = success ? 0 : account.FailedAttempts + 1;
        long retryAfter = 0;
        if (failures >= MaximumFailedAttempts)
        {
            failures = 0;
            retryAfter = now + RetryDelaySeconds;
        }

        command.CommandText = "UPDATE Accounts SET FailedAttempts = $failures, RetryAfter = $retryAfter WHERE Id = 1;";
        command.Parameters.AddWithValue("$failures", failures);
        command.Parameters.AddWithValue("$retryAfter", retryAfter);
        command.ExecuteNonQuery();
    }

    private sealed record Account(string Username, byte[] PasswordSalt, byte[] PasswordHash, int PasswordIterations,
        byte[] RecoveryHash, int FailedAttempts, long RetryAfter);
}
