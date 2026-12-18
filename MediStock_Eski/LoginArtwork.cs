using System.Drawing.Drawing2D;

namespace MediStock;

internal sealed class LoginArtwork : Panel
{
    private static readonly Font Title = new("Segoe UI", 28, FontStyle.Bold);
    private static readonly Font Description = new("Segoe UI", 11);
    private static readonly Color Plum = Color.FromArgb(98, 58, 73);
    private static readonly Color DustyPink = Color.FromArgb(223, 169, 190);

    internal LoginArtwork()
    {
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        AccessibleName = "İlaç stok yönetimi";
        DoubleBuffered = true;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Width < 1 || Height < 1)
            return;

        float scale = DeviceDpi / 96F;
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var backdrop = new LinearGradientBrush(ClientRectangle, Color.FromArgb(70, 39, 52), Plum, 55F);
        graphics.FillRectangle(backdrop, ClientRectangle);
        using var grid = new Pen(Color.FromArgb(40, 231, 181, 201));
        float step = 24 * scale;
        for (float x = step; x < Width; x += step)
            graphics.DrawLine(grid, x, 0, x, Height);
        for (float y = step; y < Height; y += step)
            graphics.DrawLine(grid, 0, y, Width, y);

        int margin = (int)(39 * scale);
        var copy = new Rectangle(margin, margin, Math.Max(1, Width - 2 * margin), Height - margin);
        TextRenderer.DrawText(graphics, "İlaç stok\nyönetimi", Title, copy, Color.White,
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        copy.Y += (int)(105 * scale);
        TextRenderer.DrawText(graphics, "Stok durumunu takip et, ilaç ve\nçalışan kayıtlarını yönet.", Description, copy,
            Color.FromArgb(243, 212, 224), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

        float diameter = Math.Min(225 * scale, Math.Min(Width * .62F, Height * .44F));
        float centerX = Width / 2F;
        float centerY = Math.Max(copy.Y + 54 * scale + diameter / 2, Height * .72F);
        using var orbit = new Pen(Color.FromArgb(120, 235, 183, 203));
        graphics.DrawEllipse(orbit, centerX - diameter / 2, centerY - diameter / 2, diameter, diameter);
        orbit.DashStyle = DashStyle.Dot;
        float inner = diameter * .74F;
        graphics.DrawEllipse(orbit, centerX - inner / 2, centerY - inner / 2, inner, inner);

        using var dot = new SolidBrush(Color.FromArgb(244, 200, 216));
        graphics.FillEllipse(dot, centerX + diameter * .31F, centerY - diameter * .38F, 8 * scale, 8 * scale);
        graphics.FillEllipse(dot, centerX - diameter * .39F, centerY + diameter * .33F, 5 * scale, 5 * scale);
        var state = graphics.Save();
        graphics.TranslateTransform(centerX, centerY);
        graphics.RotateTransform(-12);
        float tile = diameter * .48F;
        using var shadow = StockUi.Rounded(new RectangleF(-tile / 2 + 8 * scale, -tile / 2 + 11 * scale, tile, tile), tile / 4);
        using var shape = StockUi.Rounded(new RectangleF(-tile / 2, -tile / 2, tile, tile), tile / 4);
        using var shade = new SolidBrush(Color.FromArgb(60, 32, 44));
        using var fill = new SolidBrush(DustyPink);
        graphics.FillPath(shade, shadow);
        graphics.FillPath(fill, shape);
        MedicalMark.DrawCross(graphics, 0, 0, tile * .17F, tile * .067F, Plum);
        graphics.Restore(state);
    }
}
