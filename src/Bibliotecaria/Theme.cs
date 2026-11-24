using System.Drawing.Drawing2D;

namespace Bibliotecaria;

internal static class Theme
{
    public static readonly Color Room = Color.FromArgb(15, 15, 14);
    public static readonly Color Steel = Color.FromArgb(36, 36, 34);
    public static readonly Color Accent = Color.FromArgb(227, 204, 161);
    public static readonly Color Muted = Color.FromArgb(171, 165, 151);
    public static readonly Color Sheet = Color.FromArgb(37, 36, 33);
    public static readonly Color Ink = Color.FromArgb(239, 229, 209);
    public static readonly Font Body = new("Segoe UI", 10);
    public static readonly Font Small = new("Segoe UI", 9);
    public static readonly Font Section = new("Segoe UI", 15, FontStyle.Bold);
    public static readonly Font BookTitle = new("Segoe UI", 10, FontStyle.Bold);
    public static readonly Font Heading = new("Segoe UI", 19, FontStyle.Bold);

    public static Label Text(string text, Font? font = null, Color? color = null) => new()
    {
        Text = text, Font = font ?? Body, ForeColor = color ?? Accent, AutoSize = true,
        UseMnemonic = false, Margin = new Padding(0, 0, 0, 7)
    };

    public static Button Action(string text, bool light = false) => new()
    {
        Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, UseMnemonic = false,
        FlatStyle = FlatStyle.Flat, Font = Small, Padding = new Padding(9, 3, 9, 3),
        BackColor = light ? Color.FromArgb(59, 55, 47) : Steel,
        ForeColor = light ? Ink : Accent, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 7, 6)
    };

    public static FlowLayoutPanel Flow(bool wrap = true) => new()
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = wrap,
        Dock = DockStyle.Fill, Margin = Padding.Empty
    };

    public static Icon CabinetIcon() => new(typeof(Theme), "Bibliotecaria.ico");

    public static Bitmap PersonGlyph()
    {
        var bitmap = new Bitmap(18, 18);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var line = new Pen(Accent, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawEllipse(line, 6, 2, 6, 6);
        g.DrawArc(line, 3, 10, 12, 10, 180, 180);
        return bitmap;
    }
}
