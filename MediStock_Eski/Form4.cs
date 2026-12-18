using MediStock.Siniflar;

namespace MediStock;

public partial class Form4 : Form
{
    private readonly StockDatabase database;
    private readonly StockTheme theme;
    private readonly DataGridView grid;
    private readonly TextBox employeeName;
    private readonly Label count = StockUi.Muted("", 8);
    private readonly Label empty = StockUi.Muted("");
    private readonly Label status = StockUi.Muted("");

    public Form4() : this(new StockDatabase(), new StockTheme(), null)
    {
    }

    internal Form4(StockDatabase database, StockTheme theme, Action? back)
    {
        InitializeComponent();
        this.database = database;
        this.theme = theme;
        StockUi.ConfigureWindow(this, "Yönetici Paneli");

        grid = StockUi.Grid("Çalışanlar", ("Çalışan adı", 64), ("Rol", 36));
        var actionColumn = new DataGridViewLinkColumn
        {
            HeaderText = "İşlem",
            Text = "Sil",
            TrackVisitedState = false,
            UseColumnTextForLinkValue = true,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Width = 72
        };
        actionColumn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.Columns.Add(actionColumn);
        grid.CellContentClick += (_, args) =>
        {
            if (args.RowIndex >= 0 && args.ColumnIndex == actionColumn.Index)
                RemoveRecord((EmployeeRecord)grid.Rows[args.RowIndex].Tag!);
        };

        var table = StockUi.RecordTable(StockUi.Stack(StockUi.Heading("Çalışanlar"), count), grid, empty);
        employeeName = StockUi.Input("Çalışan adı", "Ad ve soyad");
        var add = StockUi.Button("Çalışan Ekle", AddEmployee, StockStyle.Primary);
        status.Margin = new Padding(0, 8, 0, 0);
        status.Visible = false;
        var editor = StockUi.CompactCard(StockUi.Stack(StockUi.Heading("Çalışan ekle"),
            StockUi.Text("Çalışan adı"), StockUi.Field(employeeName), add, status));
        Controls.Add(StockUi.RecordPage("Yönetici Paneli", "Çalışan kayıtlarını görüntüle, ekle veya sil.",
            back ?? Close, table, editor));
        Load += (_, _) => Reload();
        StockUi.ApplyTheme(this, theme);
    }

    private void Reload()
    {
        List<EmployeeRecord> records = [];
        bool loaded = StockUi.TryData(this, () => records = database.ReadEmployees());
        grid.Rows.Clear();
        foreach (var record in records)
        {
            var row = grid.Rows[grid.Rows.Add(record.Employee.KullaniciAdi, record.Employee.Rol)];
            row.Tag = record;
            row.Cells[1].Tag = StockStyle.Selected;
        }
        grid.ClearSelection();
        count.Text = loaded ? $"{records.Count} çalışan" : "—";
        empty.Text = loaded ? "Henüz çalışan kaydı yok." : "Çalışan kayıtları yüklenemedi.";
        empty.Visible = records.Count == 0;
        StockUi.ApplyTheme(this, theme);
    }

    private void AddEmployee()
    {
        var name = employeeName.Text.Trim();
        if (name.Length == 0)
        {
            StockUi.ShowStatus(status, theme, "Lütfen çalışan adı giriniz.", error: true);
            employeeName.Focus();
            return;
        }

        var employee = new Kullanici(name, "Çalışan");
        if (!StockUi.TryData(this, () => database.AddEmployee(employee)))
            return;

        Reload();
        employeeName.Clear();
        employeeName.Focus();
        StockUi.ShowStatus(status, theme, "Çalışan eklendi.");
    }

    private void RemoveRecord(EmployeeRecord record)
    {
        if (!StockUi.ConfirmDelete(this, record.Employee.KullaniciAdi, theme))
            return;

        bool removed = false;
        if (!StockUi.TryData(this, () => removed = database.DeleteEmployee(record.Id)))
            return;

        Reload();
        StockUi.ShowStatus(status, theme, removed ? "Çalışan silindi." : "Çalışan kaydı artık listede yok.", error: !removed);
    }
}
