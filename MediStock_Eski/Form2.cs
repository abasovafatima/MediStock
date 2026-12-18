namespace MediStock;

public partial class Form2 : Form
{
    private enum Screen { Dashboard, Medicines, Employees }

    private readonly StockDatabase database;
    private readonly StockTheme theme;
    private readonly Panel content;
    private readonly Button themeButton;
    private readonly Dictionary<Screen, Button> navigation = new();
    private Screen currentScreen;

    public Form2() : this(new StockDatabase(), new StockTheme())
    {
    }

    internal Form2(StockDatabase database, StockTheme theme)
    {
        InitializeComponent();
        this.database = database;
        this.theme = theme;
        StockUi.ConfigureWindow(this, "Ana Panel");
        themeButton = StockUi.Button("", ToggleTheme);
        content = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };

        var main = StockUi.Layout(2, 1);
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 184));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.Controls.Add(BuildNavigation(), 0, 0);
        main.Controls.Add(content, 1, 0);

        var layout = StockUi.Layout(1, 2);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(StockUi.TopBar(themeButton), 0, 0);
        layout.Controls.Add(main, 0, 1);
        Controls.Add(layout);

        Shown += (_, _) => OpenScreen(Screen.Dashboard);
        HandleCreated += (_, _) => StockUi.ApplyCaption(this, theme);
        ApplyTheme();
    }

    private Control BuildNavigation()
    {
        var menu = StockUi.Layout(1, 5, new Padding(11, 20, 11, 13));
        menu.AccessibleName = "Ana menü";
        menu.Tag = StockStyle.Surface;
        AddMenuItem(Screen.Dashboard, "Ana Panel", "▦", 0);
        AddMenuItem(Screen.Medicines, "İlaç Yönetimi", "✚", 1);
        AddMenuItem(Screen.Employees, "Yönetici Paneli", "♙", 2);
        menu.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        menu.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        var signOut = StockUi.Button("↪   Çıkış Yap", SignOut, StockStyle.Ghost);
        signOut.AccessibleName = "Çıkış Yap";
        signOut.TextAlign = ContentAlignment.MiddleLeft;
        signOut.Dock = DockStyle.Fill;
        menu.Controls.Add(signOut, 0, 4);
        return menu;

        void AddMenuItem(Screen screen, string name, string icon, int row)
        {
            var button = StockUi.Button(icon + "   " + name, () => OpenScreen(screen));
            button.AccessibleName = name;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(0, 0, 0, 5);
            menu.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
            menu.Controls.Add(button, 0, row);
            navigation.Add(screen, button);
        }
    }

    private void OpenScreen(Screen screen)
    {
        if (content.Controls.Count > 0 && currentScreen == screen)
            return;

        Action back = () => OpenScreen(Screen.Dashboard);
        Control view = screen switch
        {
            Screen.Dashboard => BuildDashboard(),
            Screen.Medicines => new Form3(database, theme, back),
            Screen.Employees => new Form4(database, theme, back),
            _ => throw new ArgumentOutOfRangeException(nameof(screen))
        };
        currentScreen = screen;
        content.SuspendLayout();
        if (content.Controls.Count > 0)
        {
            var previous = content.Controls[0];
            content.Controls.Remove(previous);
            previous.Dispose();
        }
        if (view is Form form)
        {
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.MinimumSize = Size.Empty;
        }
        view.Dock = DockStyle.Fill;
        content.Controls.Add(view);
        ApplyTheme();
        view.Show();
        content.ResumeLayout(true);
        Text = "MediStock - " + navigation[screen].AccessibleName;
    }

    private Control BuildDashboard()
    {
        List<MedicineRecord> medicines = [];
        bool loaded = StockUi.TryData(this, () => medicines = database.ReadMedicines());
        var low = medicines.Where(row => row.Medicine.Miktar <= StockUi.LowStockThreshold)
            .OrderBy(row => row.Medicine.Miktar).ToList();

        var stats = StockUi.Layout(2, 1);
        stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var total = Stat("Toplam ilaç çeşidi", medicines.Count, "▦", StockStyle.Selected);
        var warning = Stat("Düşük stok", low.Count, "!", StockStyle.Warning);
        warning.Margin = new Padding(14, 0, 0, 0);
        stats.Controls.Add(total, 0, 0);
        stats.Controls.Add(warning, 1, 0);
        stats.Margin = new Padding(0, 0, 0, 15);

        var grid = StockUi.Grid("Stok uyarıları", ("İlaç adı", 74), ("Miktar", 26));
        grid.Columns[1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        grid.Columns[1].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        foreach (var record in low)
        {
            var medicine = record.Medicine;
            grid.Rows.Add(medicine.IlacAdi, $"{medicine.Miktar} adet");
        }
        grid.ClearSelection();
        grid.TabStop = false;

        var warnings = StockUi.Layout(1, 3);
        warnings.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        warnings.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        warnings.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        warnings.Controls.Add(
            StockUi.Stack(StockUi.Heading("Stok uyarıları"), StockUi.Muted($"{StockUi.LowStockThreshold} adet ve altı", 9)), 0, 0);
        warnings.Controls.Add(grid, 0, 1);
        if (low.Count == 0)
        {
            var empty = StockUi.Muted(loaded ? "Düşük stoklu ilaç yok." : "Stok bilgisi yüklenemedi.");
            empty.Margin = new Padding(0, 8, 0, 0);
            warnings.Controls.Add(empty, 0, 2);
        }

        var medicinesButton = StockUi.Button("İlaç Yönetimi   ›", () => OpenScreen(Screen.Medicines));
        medicinesButton.AccessibleName = "İlaç Yönetimi";
        medicinesButton.Margin = new Padding(0, 0, 0, 8);
        var staffButton = StockUi.Button("Yönetici Paneli   ›", () => OpenScreen(Screen.Employees));
        staffButton.AccessibleName = "Yönetici Paneli";
        var shortcuts = StockUi.CompactCard(StockUi.Stack(StockUi.Heading("Hızlı erişim"), medicinesButton, staffButton));

        var dashboard = StockUi.Layout(1, 3, new Padding(26, 23, 26, 25));
        dashboard.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute, 113));
        dashboard.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        dashboard.Controls.Add(StockUi.Header("Ana Panel", "İlaç envanterinin güncel durumu."), 0, 0);
        dashboard.Controls.Add(stats, 0, 1);
        dashboard.Controls.Add(StockUi.TwoColumns(StockUi.Card(warnings), shortcuts), 0, 2);
        return dashboard;

        Panel Stat(string label, int count, string symbol, StockStyle style)
        {
            var panel = StockUi.Layout(2, 1);
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 35));
            var icon = new Label
            {
                Size = new Size(34, 31),
                Anchor = AnchorStyles.Right | AnchorStyles.Top,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = symbol,
                Tag = style,
                AccessibleRole = AccessibleRole.Graphic
            };
            panel.Controls.Add(StockUi.Stack(StockUi.Muted(label), StockUi.Count(loaded ? count.ToString() : "—")), 0, 0);
            panel.Controls.Add(icon, 1, 0);
            return StockUi.Card(panel, new Padding(15, 11, 15, 10));
        }
    }

    private void SignOut() { DialogResult = DialogResult.OK; Close(); }

    private void ToggleTheme()
    {
        theme.IsDark = !theme.IsDark;
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        foreach (var (screen, button) in navigation)
            button.Tag = screen == currentScreen ? StockStyle.Selected : StockStyle.Ghost;
        StockUi.ApplyWindowTheme(this, theme, themeButton);
    }
}
