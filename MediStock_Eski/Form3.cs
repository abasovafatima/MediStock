using MediStock.Siniflar;

namespace MediStock;

public partial class Form3 : Form
{
    private readonly StockDatabase database;
    private readonly StockTheme theme;
    private readonly DataGridView grid;
    private readonly TextBox medicineName;
    private readonly TextBox quantity;
    private readonly Label count = StockUi.Muted("", 8);
    private readonly Label empty = StockUi.Muted("");
    private readonly Label status = StockUi.Muted("");
    private readonly Label editorTitle = StockUi.Heading("Yeni ilaç");
    private readonly Button save;
    private readonly Button remove;
    private readonly Button stockIn;
    private readonly Button stockOut;
    private MedicineRecord? selected;
    private bool fillingGrid;

    public Form3() : this(new StockDatabase(), new StockTheme(), null)
    {
    }

    internal Form3(StockDatabase database, StockTheme theme, Action? back)
    {
        InitializeComponent();
        this.database = database;
        this.theme = theme;
        StockUi.ConfigureWindow(this, "İlaç Yönetimi");

        grid = StockUi.Grid("İlaç listesi", ("İlaç adı", 57), ("Adet", 15), ("Stok durumu", 28));
        grid.Columns[1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        grid.Columns[1].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        grid.SelectionChanged += (_, _) => SelectRow();

        medicineName = StockUi.Input("İlaç adı", "Örn. Parol");
        quantity = StockUi.Input("Miktar (adet)", "Örn. 24");
        save = StockUi.Button("İlaç Ekle", SaveRecord, StockStyle.Primary);
        stockIn = StockUi.Button("Stok Girişi", () =>
            OpenStockMovement("Stok Girişi", amount => new StokGirisIslemi(amount)));
        stockOut = StockUi.Button("Stok Çıkışı", () =>
            OpenStockMovement("Stok Çıkışı", amount => new StokCikisIslemi(amount)));
        stockIn.Width = stockOut.Width = 128;
        stockIn.Margin = new Padding(0, 0, 8, 0);
        stockIn.Enabled = stockOut.Enabled = false;
        var stockActions = new FlowLayoutPanel { Height = 38, Margin = new Padding(0, 11, 0, 0) };
        stockActions.Controls.Add(stockIn);
        stockActions.Controls.Add(stockOut);
        remove = StockUi.Button("Sil", RemoveRecord, StockStyle.Danger);
        remove.AccessibleName = "İlaç Sil";
        remove.Margin = new Padding(0, 7, 0, 0);
        remove.Visible = false;
        status.Margin = new Padding(0, 8, 0, 0);
        status.Visible = false;
        var editor = StockUi.CompactCard(StockUi.Stack(editorTitle,
            StockUi.Text("İlaç adı"), StockUi.Field(medicineName),
            StockUi.Text("Miktar (adet)"), StockUi.Field(quantity), save, remove, status));

        var newButton = StockUi.Button("+  Yeni ilaç", StartNew);
        newButton.AccessibleName = "Yeni ilaç";
        newButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        newButton.Width = 108;
        var listingHeader = StockUi.Layout(2, 1);
        listingHeader.AutoSize = true;
        listingHeader.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        listingHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        listingHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        listingHeader.Controls.Add(StockUi.Stack(StockUi.Heading("İlaç listesi"), count), 0, 0);
        listingHeader.Controls.Add(newButton, 1, 0);
        var table = StockUi.RecordTable(listingHeader, grid, empty, stockActions);

        Controls.Add(StockUi.RecordPage("İlaç Yönetimi", "İlaç kayıtlarını ve stok miktarlarını düzenle.",
            back ?? Close, table, editor));
        Load += (_, _) => Reload();
        StockUi.ApplyTheme(this, theme);
    }

    private void Reload(long? keepSelectedId = null)
    {
        List<MedicineRecord> records = [];
        bool loaded = StockUi.TryData(this, () => records = database.ReadMedicines());
        fillingGrid = true;
        grid.Rows.Clear();
        DataGridViewRow? rowToSelect = null;
        foreach (var record in records)
        {
            var medicine = record.Medicine;
            bool low = medicine.Miktar <= StockUi.LowStockThreshold;
            var row = grid.Rows[grid.Rows.Add(medicine.IlacAdi, medicine.Miktar, low ? "Düşük" : "Yeterli")];
            row.Tag = record;
            row.Cells[2].Tag = low ? StockStyle.Warning : StockStyle.Selected;
            if (record.Id == keepSelectedId)
                rowToSelect = row;
        }
        grid.CurrentCell = rowToSelect?.Cells[0];
        grid.ClearSelection();
        if (rowToSelect is not null)
            rowToSelect.Selected = true;
        fillingGrid = false;
        if (rowToSelect is not null)
            SelectRow();
        else if (keepSelectedId.HasValue)
            StartNew();
        count.Text = loaded ? $"{records.Count} kayıt" : "—";
        empty.Text = loaded ? "Henüz ilaç kaydı yok." : "İlaç kayıtları yüklenemedi.";
        empty.Visible = records.Count == 0;
        StockUi.ApplyTheme(this, theme);
    }

    private void SelectRow()
    {
        if (fillingGrid || grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not MedicineRecord record)
            return;

        selected = record;
        editorTitle.Text = "İlacı düzenle";
        medicineName.Text = record.Medicine.IlacAdi;
        quantity.Text = record.Medicine.Miktar.ToString();
        save.Text = save.AccessibleName = "Güncelle";
        stockIn.Enabled = stockOut.Enabled = true;
        remove.Visible = true;
        status.Visible = false;
    }

    private void StartNew()
    {
        fillingGrid = true;
        grid.CurrentCell = null;
        grid.ClearSelection();
        fillingGrid = false;
        selected = null;
        editorTitle.Text = "Yeni ilaç";
        medicineName.Clear();
        quantity.Clear();
        save.Text = save.AccessibleName = "İlaç Ekle";
        stockIn.Enabled = stockOut.Enabled = false;
        remove.Visible = false;
        status.Visible = false;
        medicineName.Focus();
    }

    private void SaveRecord()
    {
        string name = medicineName.Text;
        bool validName = selected is null ? name.Length > 0 : !string.IsNullOrWhiteSpace(name);
        if (!validName || !int.TryParse(quantity.Text, out int amount)
            || amount < 0 || (amount == 0 && selected?.Medicine.Miktar != 0))
        {
            StockUi.ShowStatus(status, theme, "Geçerli ilaç adı ve miktarı giriniz.", error: true);
            (validName ? quantity : medicineName).Focus();
            return;
        }

        var medicine = new Ilac(name, amount);
        var record = selected;
        bool updated = true;
        if (!StockUi.TryData(this, () =>
            {
                if (record is null)
                    database.AddMedicine(medicine);
                else
                    updated = database.UpdateMedicine(record, medicine);
            }))
            return;

        StartNew();
        Reload();
        string message = record is null ? "İlaç eklendi." : "İlaç güncellendi.";
        StockUi.ShowStatus(status, theme,
            updated ? message : "İlaç kaydı değişti veya silindi. Listeden yeniden seçiniz.", error: !updated);
    }

    private void OpenStockMovement(string title, Func<int, IStokIslemi> createMovement)
    {
        if (selected is not { } record)
            return;

        using var dialog = new Form
        {
            Text = "MediStock - " + title,
            Font = StockUi.BodyFont,
            ClientSize = new Size(420, 280),
            AutoScaleDimensions = new SizeF(96, 96),
            AutoScaleMode = AutoScaleMode.Dpi,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ShowInTaskbar = false,
            MinimizeBox = false,
            MaximizeBox = false
        };
        var name = StockUi.Text(record.Medicine.IlacAdi, 4);
        name.AutoSize = false;
        name.Height = 24;
        name.AutoEllipsis = true;
        var amount = StockUi.Input("İşlem miktarı (adet)", "Örn. 5");
        var error = StockUi.Muted("", 9);
        error.Tag = StockStyle.Danger;
        error.Visible = false;
        string? confirmation = null;

        var apply = StockUi.Button("Kaydet", SaveMovement, StockStyle.Primary);
        var cancel = StockUi.Button("Vazgeç", () => dialog.DialogResult = DialogResult.Cancel);
        cancel.DialogResult = DialogResult.Cancel;
        apply.Width = cancel.Width = 105;
        cancel.Margin = new Padding(0, 0, 8, 0);
        var actions = new FlowLayoutPanel
        {
            Height = 40,
            Margin = Padding.Empty,
            FlowDirection = FlowDirection.RightToLeft
        };
        actions.Controls.Add(apply);
        actions.Controls.Add(cancel);
        dialog.AcceptButton = apply;
        dialog.CancelButton = cancel;

        var layout = StockUi.Stack(StockUi.Heading(title), name,
            StockUi.Muted($"Mevcut stok: {record.Medicine.Miktar} adet", 15),
            StockUi.Text("İşlem miktarı (adet)"), StockUi.Field(amount), error, actions);
        layout.Padding = new Padding(18);
        dialog.Controls.Add(layout);
        dialog.HandleCreated += (_, _) => StockUi.ApplyCaption(dialog, theme);
        dialog.Shown += (_, _) => amount.Focus();
        StockUi.ApplyTheme(dialog, theme);

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        Reload(record.Id);
        StockUi.ShowStatus(status, theme, confirmation ?? "İlaç kaydı artık listede yok.", error: confirmation is null);

        void SaveMovement()
        {
            if (!int.TryParse(amount.Text, out int change) || change <= 0)
            {
                ShowError("İşlem miktarı pozitif bir tam sayı olmalıdır.");
                return;
            }

            // Both buttons use this path. The selected implementation supplies the calculation and description.
            IStokIslemi movement = createMovement(change);
            int? newQuantity = null;
            try
            {
                if (!StockUi.TryData(dialog, () => newQuantity = database.ApplyStockMovement(record.Id, movement)))
                    return;
            }
            catch (StokIslemiHatasi exception)
            {
                ShowError(exception.Message);
                return;
            }

            if (newQuantity.HasValue)
                confirmation = movement.AciklamaOlustur(newQuantity.Value);
            dialog.DialogResult = DialogResult.OK;
        }

        void ShowError(string message)
        {
            error.Text = message;
            error.Visible = true;
            amount.Focus();
        }
    }

    private void RemoveRecord()
    {
        var record = selected;
        if (record is null || !StockUi.ConfirmDelete(this, record.Medicine.IlacAdi, theme))
            return;

        bool removed = false;
        if (!StockUi.TryData(this, () => removed = database.DeleteMedicine(record.Id)))
            return;

        StartNew();
        Reload();
        StockUi.ShowStatus(status, theme, removed ? "İlaç silindi." : "İlaç kaydı artık listede yok.", error: !removed);
    }
}
