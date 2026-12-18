using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;

namespace MediStock;

internal enum StockStyle
{
    Canvas, Surface, Muted, Primary, Selected, Warning, Danger, Ghost
}

internal sealed class StockTheme
{
    internal bool IsDark { get; set; } =
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme", 1) is 0;

    internal Color Canvas => Pick(0xFAEFF3, 0x21171C);
    internal Color Surface => Pick(0xFFFBFC, 0x302128);
    internal Color Soft => Pick(0xF8E9EF, 0x3B2A32);
    internal Color Ink => Pick(0x39242D, 0xFAEAF0);
    internal Color Muted => Pick(0x735360, 0xD4B7C2);
    internal Color Line => Pick(0xE8CDD7, 0x59414D);
    internal Color Brand => Pick(0x884D63, 0xE5B1C4);
    internal Color BrandInk => Pick(0xFFFFFF, 0x2D1923);
    internal Color Selected => Pick(0xF1D9E3, 0x543441);
    internal Color Warning => Pick(0x8A4B10, 0xFFD092);
    internal Color WarningBackground => Pick(0xFCEEDB, 0x3A2C21);
    internal Color Danger => Pick(0xA62B32, 0xFFACAF);

    private Color Pick(int light, int dark) => StockUi.ColorFromRgb(IsDark ? dark : light);
}

internal static class StockUi
{
    internal const int LowStockThreshold = 10;
    internal static readonly Size WindowSize = new(1020, 640);
    internal static readonly Size MinimumWindowSize = new(910, 630);
    internal static readonly Font BodyFont = new("Segoe UI", 10);
    private static readonly Font ButtonFont = new("Segoe UI Semibold", 9.5F);
    private static readonly Font PageFont = new("Segoe UI", 25, FontStyle.Bold);
    private static readonly Font SectionFont = new("Segoe UI Semibold", 13);
    private static readonly Font SmallFont = new("Segoe UI", 9);
    private static readonly Font StatFont = new("Segoe UI", 25, FontStyle.Bold);
    private static readonly Font BrandFont = new("Segoe UI", 13, FontStyle.Bold);

    internal static Color ColorFromRgb(int rgb) => Color.FromArgb(rgb | unchecked((int)0xFF000000));

    internal static void ConfigureWindow(Form form, string name)
    {
        form.SuspendLayout();
        form.AutoScaleDimensions = new SizeF(96, 96);
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.Font = BodyFont;
        form.ClientSize = WindowSize;
        form.MinimumSize = MinimumWindowSize;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.Text = "MediStock - " + name;
        form.Tag = StockStyle.Canvas;
        form.ResumeLayout(false);
    }

    internal static TableLayoutPanel Layout(int columns, int rows, Padding? padding = null) => new()
    {
        ColumnCount = columns,
        RowCount = rows,
        Dock = DockStyle.Fill,
        Margin = Padding.Empty,
        Padding = padding ?? Padding.Empty,
        GrowStyle = TableLayoutPanelGrowStyle.FixedSize
    };

    internal static TableLayoutPanel Stack(params Control[] controls)
    {
        var stack = Layout(1, controls.Length);
        stack.Dock = DockStyle.Top;
        stack.AutoSize = true;
        stack.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var control in controls)
        {
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            control.Dock = DockStyle.Top;
            stack.Controls.Add(control);
        }
        return stack;
    }

    internal static TableLayoutPanel TwoColumns(Control left, Control right)
    {
        var split = Layout(2, 1);
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.Margin = new Padding(14, 0, 0, 0);
        split.Controls.Add(left, 0, 0);
        split.Controls.Add(right, 1, 0);
        return split;
    }

    internal static Label Title(string text) => Text(text, PageFont, 5);
    internal static Label Heading(string text) => Text(text, SectionFont, 8);
    internal static Label Count(string text) => Text(text, StatFont, 0);
    internal static Label Brand(string text) => Text(text, BrandFont, 0);
    internal static Label Muted(string text, int bottom = 0) => Text(text, SmallFont, bottom, StockStyle.Muted);
    internal static Label Text(string text, int bottom = 0) => Text(text, ButtonFont, bottom);

    private static Label Text(string text, Font font, int bottom, StockStyle? style = null) => new()
    {
        Text = text,
        AutoSize = true,
        Font = font,
        Margin = new Padding(0, 0, 0, bottom),
        Tag = style,
        UseMnemonic = false
    };

    internal static Button Button(string text, Action action, StockStyle style = StockStyle.Surface)
    {
        var button = new StockButton
        {
            Text = text,
            AccessibleName = text,
            Font = ButtonFont,
            Height = 38,
            Tag = style,
            Margin = Padding.Empty
        };
        button.Click += (_, _) => action();
        return button;
    }

    internal static TableLayoutPanel TopBar(Button theme)
    {
        var bar = Layout(3, 1, new Padding(23, 0, 23, 0));
        bar.Tag = StockStyle.Surface;
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        var mark = new MedicalMark { Anchor = AnchorStyles.Left, Size = new Size(30, 30) };
        var brand = Brand("MediStock");
        brand.Anchor = AnchorStyles.Left;
        theme.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        bar.Controls.Add(mark, 0, 0);
        bar.Controls.Add(brand, 1, 0);
        bar.Controls.Add(theme, 2, 0);
        return bar;
    }

    internal static TableLayoutPanel Header(string name, string description, Action? back = null)
    {
        var title = Title(name);
        var subtitle = Muted(description, 17);
        if (back is null)
            return Stack(title, subtitle);

        var button = Button("‹  Ana panele dön", back);
        button.AccessibleName = "Ana panele dön";
        button.Width = 169;
        button.Margin = new Padding(0, 0, 0, 10);
        var heading = Stack(button, title, subtitle);
        button.Dock = DockStyle.None;
        button.Anchor = AnchorStyles.Left;
        return heading;
    }

    internal static TextBox Input(string name, string placeholder, bool password = false) => new()
    {
        AccessibleName = name,
        PlaceholderText = placeholder,
        UseSystemPasswordChar = password,
        BorderStyle = BorderStyle.None,
        Font = BodyFont,
        Dock = DockStyle.Fill,
        Margin = Padding.Empty
    };

    internal static Panel Field(TextBox input) => new StockInputFrame(input);

    internal static Panel Card(Control content, Padding? padding = null)
    {
        var card = new StockCard
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = padding ?? new Padding(15),
            Tag = StockStyle.Surface
        };
        card.Controls.Add(content);
        return card;
    }

    internal static Panel CompactCard(Control content)
    {
        var card = Card(content);
        card.Dock = DockStyle.Top;
        card.AutoSize = true;
        card.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        return card;
    }

    internal static TableLayoutPanel RecordPage(string title, string description, Action back, Control table, Control editor)
    {
        var page = Layout(1, 2, new Padding(26, 23, 26, 25));
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.Controls.Add(Header(title, description, back), 0, 0);
        page.Controls.Add(TwoColumns(table, editor), 0, 1);
        return page;
    }

    internal static Panel RecordTable(Control title, DataGridView grid, Label empty, Control? actions = null)
    {
        var layout = Layout(1, 3);
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(grid, 0, 1);
        empty.Margin = new Padding(0, 9, 0, 0);
        layout.Controls.Add(actions is null ? empty : Stack(empty, actions), 0, 2);
        return Card(layout);
    }

    internal static bool ConfirmDelete(IWin32Window owner, string name, StockTheme theme)
    {
        using var dialog = new Form
        {
            Text = "MediStock",
            Font = BodyFont,
            ClientSize = new Size(400, 158),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ShowInTaskbar = false,
            MinimizeBox = false,
            MaximizeBox = false,
            AutoScaleMode = AutoScaleMode.Dpi
        };
        var cancel = Button("Vazgeç", () => dialog.DialogResult = DialogResult.Cancel);
        var remove = Button("Kaydı Sil", () => dialog.DialogResult = DialogResult.Yes, StockStyle.Danger);
        cancel.Width = remove.Width = 102;
        cancel.Margin = new Padding(0, 0, 8, 0);
        dialog.AcceptButton = dialog.CancelButton = cancel;
        cancel.DialogResult = DialogResult.Cancel;

        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft };
        actions.Controls.Add(remove);
        actions.Controls.Add(cancel);
        var description = Muted($"“{name}” kaydı silinecek.");
        description.AutoSize = false;
        description.AutoEllipsis = true;
        description.Dock = DockStyle.Fill;
        var layout = Layout(1, 3, new Padding(17));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.Controls.Add(Heading("Kayıt silinsin mi?"), 0, 0);
        layout.Controls.Add(description, 0, 1);
        layout.Controls.Add(actions, 0, 2);
        dialog.Controls.Add(layout);
        dialog.HandleCreated += (_, _) => ApplyCaption(dialog, theme);
        ApplyTheme(dialog, theme);
        return dialog.ShowDialog(owner) == DialogResult.Yes;
    }

    internal static DataGridView Grid(string name, params (string Title, float Weight)[] columns)
    {
        var grid = new DataGridView
        {
            AccessibleName = name,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToResizeColumns = false,
            RowHeadersVisible = false,
            ColumnHeadersHeight = 35,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            RowTemplate = { Height = 39 },
            ReadOnly = true,
            MultiSelect = false,
            EnableHeadersVisualStyles = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            StandardTab = true
        };
        foreach (var (title, weight) in columns)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = title,
                FillWeight = weight,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                MinimumWidth = 65
            });
        }
        return grid;
    }

    internal static void ShowStatus(Label label, StockTheme theme, string text, bool error = false)
    {
        label.Text = text;
        label.Tag = error ? StockStyle.Danger : StockStyle.Muted;
        label.ForeColor = error ? theme.Danger : theme.Muted;
        label.Visible = text.Length != 0;
    }

    internal static void ApplyWindowTheme(Form form, StockTheme theme, Button toggle)
    {
        toggle.AccessibleName = theme.IsDark ? "Açık tema" : "Koyu tema";
        toggle.Text = (theme.IsDark ? "☀  " : "☾  ") + toggle.AccessibleName;
        ApplyTheme(form, theme);
        ApplyCaption(form, theme);
    }

    internal static void ApplyTheme(Control control, StockTheme theme)
    {
        switch (control)
        {
            case LoginArtwork:
                break;
            case StockButton button:
                button.Apply(theme);
                break;
            case MedicalMark mark:
                mark.Apply(theme);
                break;
            case StockInputFrame frame:
                frame.Apply(theme);
                break;
            case DataGridView grid:
                ApplyGridTheme(grid, theme);
                break;
            case TextBox:
                control.BackColor = theme.Surface;
                control.ForeColor = theme.Ink;
                break;
            case StockCard card:
                card.LineColor = theme.Line;
                card.BackColor = theme.Surface;
                card.ForeColor = theme.Ink;
                break;
            case Label label:
                label.ForeColor = label.Tag switch
                {
                    StockStyle.Muted => theme.Muted,
                    StockStyle.Warning => theme.Warning,
                    StockStyle.Selected => theme.Brand,
                    StockStyle.Danger => theme.Danger,
                    _ => theme.Ink
                };
                label.BackColor = label.Tag switch
                {
                    StockStyle.Warning => theme.WarningBackground,
                    StockStyle.Selected => theme.Selected,
                    _ => Color.Transparent
                };
                break;
            default:
                control.ForeColor = theme.Ink;
                control.BackColor = control.Tag is StockStyle.Surface ? theme.Surface : theme.Canvas;
                if (control is TableLayoutPanel { Tag: null } or Panel { Tag: null })
                    control.BackColor = control.Parent?.BackColor ?? theme.Canvas;
                break;
        }
        foreach (Control child in control.Controls)
            ApplyTheme(child, theme);
        control.Invalidate();
    }

    internal static void ApplyCaption(Form form, StockTheme theme)
    {
        if (!form.TopLevel || !form.IsHandleCreated || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18985))
            return;

        int enabled = theme.IsDark ? 1 : 0;
        DwmSetWindowAttribute(form.Handle, 20, ref enabled, sizeof(int));
    }

    internal static bool TryData(IWin32Window owner, Action operation)
    {
        try
        {
            operation();
            return true;
        }
        catch (Exception error) when (error is SqliteException or IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
            MessageBox.Show(owner, "SQLite işlemi tamamlanamadı. Lütfen tekrar dene.", "MediStock",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private static void ApplyGridTheme(DataGridView grid, StockTheme theme)
    {
        grid.BackgroundColor = theme.Surface;
        grid.GridColor = theme.Line;
        grid.DefaultCellStyle.BackColor = theme.Surface;
        grid.DefaultCellStyle.ForeColor = theme.Ink;
        grid.DefaultCellStyle.SelectionBackColor = theme.Selected;
        grid.DefaultCellStyle.SelectionForeColor = theme.Ink;
        grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
        grid.ColumnHeadersDefaultCellStyle.BackColor = theme.Soft;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = theme.Muted;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = theme.Soft;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = theme.Muted;
        grid.ColumnHeadersDefaultCellStyle.Font = ButtonFont;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
        foreach (var column in grid.Columns.OfType<DataGridViewLinkColumn>())
        {
            column.LinkColor = theme.Danger;
            column.ActiveLinkColor = theme.Danger;
            column.VisitedLinkColor = theme.Danger;
        }
        foreach (DataGridViewRow row in grid.Rows)
        {
            foreach (DataGridViewCell cell in row.Cells)
            {
                if (cell.Tag is StockStyle.Warning)
                {
                    cell.Style.ForeColor = theme.Warning;
                    cell.Style.SelectionForeColor = theme.Warning;
                }
                if (cell.Tag is StockStyle.Selected)
                {
                    cell.Style.ForeColor = theme.Brand;
                    cell.Style.SelectionForeColor = theme.Brand;
                }
            }
        }
    }

    internal static GraphicsPath Rounded(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float side = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        path.AddArc(bounds.Left, bounds.Top, side, side, 180, 90);
        path.AddArc(bounds.Right - side, bounds.Top, side, side, 270, 90);
        path.AddArc(bounds.Right - side, bounds.Bottom - side, side, side, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - side, side, side, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
}

internal sealed class StockCard : Panel
{
    internal Color LineColor { get; set; }

    internal StockCard() => DoubleBuffered = true;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? BackColor);
        if (Width < 2 || Height < 2)
            return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var outline = StockUi.Rounded(new RectangleF(.5F, .5F, Width - 1, Height - 1), 11);
        using var surface = new SolidBrush(BackColor);
        using var border = new Pen(LineColor);
        e.Graphics.FillPath(surface, outline);
        e.Graphics.DrawPath(border, outline);
    }
}

internal sealed class StockButton : Button
{
    private StockTheme? theme;

    internal StockButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        UseMnemonic = false;
        Cursor = Cursors.Hand;
    }

    internal void Apply(StockTheme palette)
    {
        theme = palette;
        (BackColor, ForeColor) = Tag switch
        {
            StockStyle.Primary => (palette.Brand, palette.BrandInk),
            StockStyle.Selected => (palette.Selected, palette.Brand),
            StockStyle.Danger => (palette.Surface, palette.Danger),
            _ => (palette.Surface, palette.Ink)
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (theme is null || Width < 2 || Height < 2)
        {
            base.OnPaint(e);
            return;
        }

        e.Graphics.Clear(Parent?.BackColor ?? BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var outline = StockUi.Rounded(new RectangleF(.5F, .5F, Width - 1, Height - 1), 7);
        bool hover = Enabled && ClientRectangle.Contains(PointToClient(MousePosition));
        using var fill = new SolidBrush(hover && Tag is StockStyle.Surface or StockStyle.Danger or StockStyle.Ghost ? theme.Soft : BackColor);
        using var border = new Pen(Tag is StockStyle.Primary or StockStyle.Selected or StockStyle.Ghost ? fill.Color : theme.Line);
        e.Graphics.FillPath(fill, outline);
        e.Graphics.DrawPath(border, outline);

        var textBounds = Rectangle.Inflate(ClientRectangle, -9, -2);
        var align = TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
        TextRenderer.DrawText(e.Graphics, Text, Font, textBounds, Enabled ? ForeColor : theme.Muted,
            align | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), ForeColor, BackColor);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
}

internal sealed class StockInputFrame : Panel
{
    private readonly TextBox input;
    private StockTheme? theme;

    internal StockInputFrame(TextBox input)
    {
        this.input = input;
        DoubleBuffered = true;
        Height = 41;
        Margin = new Padding(0, 4, 0, 12);
        input.Dock = DockStyle.None;
        input.GotFocus += (_, _) => Invalidate();
        input.LostFocus += (_, _) => Invalidate();
        Controls.Add(input);
    }

    internal void Apply(StockTheme palette)
    {
        theme = palette;
        BackColor = palette.Surface;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (input is null)
            return;

        int inset = (int)Math.Round(10 * DeviceDpi / 96F);
        input.SetBounds(inset, (Height - input.PreferredHeight) / 2,
            Math.Max(0, Width - inset * 2), input.PreferredHeight);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (theme is null || Width < 2 || Height < 2)
        {
            base.OnPaintBackground(e);
            return;
        }

        e.Graphics.Clear(Parent?.BackColor ?? BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var outline = StockUi.Rounded(new RectangleF(.5F, .5F, Width - 1, Height - 1), 8);
        using var fill = new SolidBrush(theme.Surface);
        using var border = new Pen(input.Focused ? theme.Brand : theme.Line);
        e.Graphics.FillPath(fill, outline);
        e.Graphics.DrawPath(border, outline);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        input.Focus();
    }
}

internal sealed class MedicalMark : Control
{
    internal void Apply(StockTheme theme)
    {
        BackColor = theme.Surface;
        ForeColor = theme.Brand;
        Tag = theme.BrandInk;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var tile = StockUi.Rounded(new RectangleF(0, 0, Width, Height), 7);
        using var fill = new SolidBrush(ForeColor);
        e.Graphics.FillPath(fill, tile);
        DrawCross(e.Graphics, Width / 2F, Height / 2F, Width / 4F, Width / 9F,
            Tag is Color color ? color : Color.White);
    }

    internal static void DrawCross(Graphics graphics, float x, float y, float arm, float thickness, Color color)
    {
        using var pen = new Pen(color, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        graphics.DrawLine(pen, x - arm, y, x + arm, y);
        graphics.DrawLine(pen, x, y - arm, x, y + arm);
    }
}
