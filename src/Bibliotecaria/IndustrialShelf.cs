using System.Drawing.Drawing2D;

namespace Bibliotecaria;

internal sealed class IndustrialShelf : Panel
{
    private readonly RackPanel rack;
    private readonly ToolTip titles = new() { ShowAlways = true };
    private readonly List<Spine> spines = [];
    private int columns = 1;
    private int arrangedWidth;

    public event Action<Book>? BookOpened;
    public Book? FirstBook => spines.Count == 0 ? null : spines[0].Book;

    public IndustrialShelf()
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = Theme.Room;
        AccessibleName = "Scaffale dei libri";
        rack = new RackPanel { Dock = DockStyle.Top };
        rack.Paint += PaintRack;
        rack.SizeChanged += (_, _) =>
        {
            if (arrangedWidth != rack.ClientSize.Width) ArrangeSpines();
        };
        Controls.Add(rack);
    }

    public void SetBooks(Book[] books)
    {
        rack.SuspendLayout();
        titles.RemoveAll();
        foreach (var spine in spines) spine.Dispose();
        spines.Clear();
        AutoScrollPosition = Point.Empty;
        foreach (var book in books)
        {
            var spine = new Spine(book) { TabIndex = spines.Count };
            spine.Click += (_, _) => BookOpened?.Invoke(book);
            spine.KeyDown += MoveFocus;
            titles.SetToolTip(spine, book.Title);
            spines.Add(spine);
            rack.Controls.Add(spine);
        }
        rack.ResumeLayout(false);
        ArrangeSpines();
    }

    public void FocusBook(Guid? id)
    {
        if (spines.Count == 0) return;
        var spine = spines.Find(b => b.Book.Id == id) ?? spines[0];
        if (spine.Focus()) ScrollControlIntoView(spine);
    }

    private int Px(int size) => LogicalToDeviceUnits(size);

    private void ArrangeSpines()
    {
        int edge = Px(17);
        int pitch = Px(35);
        int level = Px(114);
        arrangedWidth = rack.ClientSize.Width;
        columns = Math.Max(1, (arrangedWidth - edge * 2) / pitch);
        int rows = Math.Max(1, (spines.Count + columns - 1) / columns);
        for (int i = 0; i < spines.Count; i++)
        {
            int height = Px(86 + (i % 3) * 4);
            spines[i].SetBounds(edge + i % columns * pitch, i / columns * level + Px(104) - height,
                Px(31), height);
        }
        rack.Height = Math.Max(ClientSize.Height, rows * level + Px(4));
        rack.Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (rack is not null) ArrangeSpines();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ArrangeSpines();
    }

    private void PaintRack(object? sender, PaintEventArgs e)
    {
        int width = rack.ClientSize.Width;
        int level = Px(114);
        int rail = Px(11);
        using var iron = new SolidBrush(Color.FromArgb(57, 56, 52));
        using var lip = new SolidBrush(Color.FromArgb(93, 87, 74));
        using var shadow = new SolidBrush(Color.FromArgb(112, 0, 0, 0));
        using var holes = new SolidBrush(Color.FromArgb(17, 16, 14));
        int right = width - rail - Px(2);
        foreach (int x in new[] { Px(2), right })
        {
            e.Graphics.FillRectangle(iron, x, 0, rail, rack.Height);
            int holePitch = Px(12);
            int start = Math.Max(0, e.ClipRectangle.Top / holePitch * holePitch);
            for (int y = start + Px(4); y < Math.Min(e.ClipRectangle.Bottom, rack.Height); y += holePitch)
                e.Graphics.FillEllipse(holes, x + Px(3), y, Px(5), Px(5));
        }
        for (int row = Math.Max(0, e.ClipRectangle.Top / level); row * level < e.ClipRectangle.Bottom; row++)
        {
            int y = row * level + Px(104);
            e.Graphics.FillRectangle(shadow, rail, y + Px(6), Math.Max(0, width - 2 * rail), Px(10));
            e.Graphics.FillRectangle(iron, rail, y, Math.Max(0, width - 2 * rail), Px(7));
            e.Graphics.FillRectangle(lip, rail, y, Math.Max(0, width - 2 * rail), Px(2));
        }
    }

    private void MoveFocus(object? sender, KeyEventArgs e)
    {
        if (sender is not Spine spine) return;
        int index = spine.TabIndex;
        int next = e.KeyCode switch
        {
            Keys.Left => index - 1,
            Keys.Right => index + 1,
            Keys.Up => index - columns,
            Keys.Down => index + columns,
            Keys.Home => 0,
            Keys.End => spines.Count - 1,
            _ => -1
        };
        if (next < 0 || next >= spines.Count) return;
        spines[next].Focus();
        ScrollControlIntoView(spines[next]);
        e.SuppressKeyPress = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) titles.Dispose();
        base.Dispose(disposing);
    }

    private sealed class RackPanel : Panel
    {
        private readonly Bitmap concrete = MakeConcrete();

        public RackPanel() => DoubleBuffered = true;

        private static Bitmap MakeConcrete()
        {
            var bitmap = new Bitmap(192, 192);
            var random = new Random(412);
            for (int y = 0; y < bitmap.Height; y++)
                for (int x = 0; x < bitmap.Width; x++)
                {
                    var px = x * Math.Tau / bitmap.Width;
                    var py = y * Math.Tau / bitmap.Height;
                    int grain = random.Next(-7, 8);
                    int mottling = (int)(3 * Math.Sin(3 * px + 2 * py) + 4 * Math.Cos(px - 2 * py));
                    int tone = 26 + grain + mottling + (random.Next(100) < 2 ? random.Next(5, 23) : 0);
                    bitmap.SetPixel(x, y, Color.FromArgb(tone + 2, tone + 1, tone));
                }
            return bitmap;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using var wall = new TextureBrush(concrete);
            e.Graphics.FillRectangle(wall, e.ClipRectangle);
            int lightDepth = Math.Min(Height, LogicalToDeviceUnits(600));
            if (Width < 2 || lightDepth < 2) return;
            var litWall = new Rectangle(0, 0, Width, lightDepth);
            using var lampShape = new GraphicsPath();
            lampShape.AddEllipse(-Width * .22f, -lightDepth * .86f, Width * 1.44f, lightDepth * 1.86f);
            using var light = new PathGradientBrush(lampShape)
            {
                CenterPoint = new PointF(Width * .49f, 0),
                CenterColor = Color.FromArgb(65, 199, 173, 126),
                SurroundColors = [Color.Transparent]
            };
            e.Graphics.FillRectangle(light, Rectangle.Intersect(e.ClipRectangle, litWall));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) concrete.Dispose();
            base.Dispose(disposing);
        }
    }

    private sealed class Spine : Button
    {
        private static readonly Color[] Covers =
            [Color.FromArgb(43, 55, 57), Color.FromArgb(72, 49, 42), Color.FromArgb(47, 57, 45), Color.FromArgb(57, 52, 62)];
        public Book Book { get; }
        private readonly Color cover;
        private bool hovered;

        public Spine(Book book)
        {
            Book = book;
            cover = Covers[book.Id.ToByteArray()[0] % Covers.Length];
            Text = book.Title;
            AccessibleName = book.Title;
            UseMnemonic = false;
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            PreviewKeyDown += (_, e) =>
            {
                if (e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End)
                    e.IsInputKey = true;
            };
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData != Keys.Enter) return base.ProcessDialogKey(keyData);
            PerformClick();
            return true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            using var background = new LinearGradientBrush(ClientRectangle,
                hovered ? ControlPaint.Light(cover) : cover, ControlPaint.Dark(cover), 0f);
            using var edge = new Pen(Focused ? Theme.Accent : Color.FromArgb(119, 107, 85));
            using var ink = new SolidBrush(Theme.Ink);
            g.FillRectangle(background, ClientRectangle);
            g.DrawRectangle(edge, 0, 0, Width - 1, Height - 1);
            int inset = LogicalToDeviceUnits(4);
            g.DrawLine(edge, inset, inset, Width - inset - 1, inset);
            g.DrawLine(edge, inset, Height - inset - 1, Width - inset - 1, Height - inset - 1);
            var state = g.Save();
            g.TranslateTransform(0, Height);
            g.RotateTransform(-90);
            using var format = new StringFormat(StringFormatFlags.NoWrap)
            {
                Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter
            };
            g.DrawString(Book.Title, Theme.BookTitle, ink,
                new RectangleF(inset * 2, 0, Height - inset * 4, Width), format);
            g.Restore(state);
            if (Focused) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -2, -2));
        }
    }
}
