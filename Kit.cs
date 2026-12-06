// A small copy of Blend's look: graphite surfaces, slate-blue accent, rounded cards, recessed fields, Lexend.
// Palette values are Blend's own Dark theme (src/Theme/Theme.cs in iiiPingo/blend).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SeasonFolders
{
    static class Theme
    {
        static Color G(int v) { return Color.FromArgb(255, v, v, v); }

        public static readonly Color Bg = G(32), Bar = G(27), Card = G(45), CardSoft = G(39), CardHi = G(52), CardHover = G(58), CardPress = G(37),
            Border = G(62), BorderHover = G(84), Text = G(242), Sub = G(170), Dim = G(120), Red = Color.FromArgb(240, 96, 96), Ink = Color.FromArgb(22, 22, 22);
        public static readonly Color CardTop = Color.FromArgb(255, 48, 48, 51), CardBottom = Color.FromArgb(255, 42, 42, 44),
            FieldTop = Color.FromArgb(255, 26, 26, 28), FieldBottom = Color.FromArgb(255, 32, 32, 34), FieldMid = Color.FromArgb(255, 29, 29, 31);
        public static readonly Color Accent = Color.FromArgb(255, 107, 130, 158);   // #6B829E, Blend's default
        public static readonly Color AccentTop = Mix(Accent, Color.White, 0.15f), AccentBottom = Mix(Accent, Color.Black, 0.10f);
        public static readonly Color AccentHoverTop = Mix(Mix(Accent, Color.White, 0.22f), Color.White, 0.10f), AccentHoverBottom = Mix(Mix(Accent, Color.White, 0.22f), Color.Black, 0.08f);
        public static readonly Color AccentPressTop = Mix(Mix(Accent, Color.Black, 0.13f), Color.White, 0.05f), AccentPressBottom = Mix(Mix(Accent, Color.Black, 0.13f), Color.Black, 0.11f);

        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d < 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Fill(Graphics g, RectangleF r, Color c, float rad)
        {
            if (r.Width < 1 || r.Height < 1) return;
            using (var p = Round(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void Grad(Graphics g, RectangleF r, Color top, Color bottom, float rad)
        {
            if (r.Width < 1 || r.Height < 1) return;
            using (var p = Round(r, rad)) using (var b = new LinearGradientBrush(r, top, bottom, 90f)) g.FillPath(b, p);
        }

        public static void Stroke(Graphics g, RectangleF r, Color c, float rad, float w)
        {
            if (r.Width < 1 || r.Height < 1) return;
            using (var p = Round(r, rad)) using (var pen = new Pen(c, w)) g.DrawPath(pen, p);
        }

        // a raised surface: soft gradient, rim lighter at the top
        public static void DrawCard(Graphics g, Rectangle r, float rad)
        {
            Grad(g, r, CardTop, CardBottom, rad);
            var sr = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
            using (var p = Round(sr, rad)) using (var br = new LinearGradientBrush(sr, Mix(Border, Color.White, 0.16f), Border, 90f)) using (var pen = new Pen(br, 1f))
                g.DrawPath(pen, p);
        }

        // a recessed surface for inputs and the list
        public static void DrawField(Graphics g, Rectangle r, float rad, bool focused, float scale)
        {
            Grad(g, r, FieldTop, FieldBottom, rad);
            var sr = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
            if (focused)
            {
                Stroke(g, RectangleF.Inflate(sr, 1.2f * scale, 1.2f * scale), Color.FromArgb(68, Accent), rad + 1.2f * scale, Math.Max(2f, 2.4f * scale));
                Stroke(g, sr, Color.FromArgb(235, Accent), rad, Math.Max(1f, scale));
            }
            else Stroke(g, sr, Border, rad, Math.Max(1f, scale));
        }

        [DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute")] static extern int Dwm(IntPtr h, int attr, ref int value, int size);

        static int ColorRef(Color c) { return c.R | (c.G << 8) | (c.B << 16); }

        // Windows 11 title bar in Blend's bar colour with light text
        public static void ApplyTitleBar(IntPtr h)
        {
            try
            {
                int dark = 1, cap = ColorRef(Bar), border = unchecked((int)0xFFFFFFFF), text = unchecked((int)0xFFFFFFFF);
                Dwm(h, 20, ref dark, 4);
                Dwm(h, 35, ref cap, 4);
                Dwm(h, 34, ref border, 4);
                Dwm(h, 36, ref text, 4);
            }
            catch { }
        }

        public const TextFormatFlags Left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        public const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        public const TextFormatFlags Right = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        public const TextFormatFlags Wrap = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
    }

    // Lexend, embedded in the exe (same files and loader idea as Blend); Segoe UI if it can't load
    static class Fonts
    {
        static FontFamily medium, bold;
        static readonly PrivateFontCollection[] pfc = { new PrivateFontCollection(), new PrivateFontCollection() };

        [DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr pb, uint cb, IntPtr pdv, ref uint pcFonts);

        static Fonts()
        {
            try
            {
                string[] names = { "fonts.Lexend-Medium.ttf", "fonts.Lexend-Bold.ttf" };
                for (int i = 0; i < names.Length; i++)
                {
                    byte[] data;
                    using (var st = typeof(Fonts).Assembly.GetManifestResourceStream(names[i]))
                    {
                        if (st == null) return;
                        data = new byte[st.Length];
                        int read = 0;
                        while (read < data.Length) { int n = st.Read(data, read, data.Length - read); if (n <= 0) break; read += n; }
                    }
                    IntPtr mem = Marshal.AllocCoTaskMem(data.Length);   // never freed: GDI and GDI+ both read from it
                    Marshal.Copy(data, 0, mem, data.Length);
                    pfc[i].AddMemoryFont(mem, data.Length);
                    uint count = 0;
                    if (AddFontMemResourceEx(mem, (uint)data.Length, IntPtr.Zero, ref count) == IntPtr.Zero) return;
                }
                if (pfc[0].Families.Length == 0 || pfc[1].Families.Length == 0) return;
                medium = pfc[0].Families[0];
                bold = pfc[1].Families[0];
            }
            catch { medium = bold = null; }
        }

        static Font Make(FontFamily f, float pt, float scale, bool isBold)
        {
            float px = Math.Max(6f, pt * 96f / 72f * scale);
            try
            {
                if (f != null)
                {
                    FontStyle want = isBold ? FontStyle.Bold : FontStyle.Regular;
                    if (f.IsStyleAvailable(want)) return new Font(f, px, want, GraphicsUnit.Pixel);
                }
            }
            catch { }
            return new Font("Segoe UI", px, isBold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }

        public static Font Ui(float pt, float scale) { return Make(medium, pt, scale, false); }
        public static Font Semi(float pt, float scale) { return Make(bold, pt, scale, true); }
    }

    // button: accent when Primary, raised card otherwise
    sealed class Btn : Control
    {
        public bool Primary;
        bool hover, down;
        readonly float s;
        readonly Font font;

        public Btn(string text, float scale, bool primary)
        {
            s = scale; Text = text; Primary = primary;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            BackColor = Theme.Bg;
            font = primary ? Fonts.Semi(10f, s) : Fonts.Ui(10f, s);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); down = true; Focus(); Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); down = false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)) OnClick(EventArgs.Empty); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            float rad = 7.5f * s;
            var body = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fg;
            if (!Enabled)
            {
                fg = Theme.Dim;
                Theme.Fill(g, body, Theme.CardSoft, rad);
                Theme.Stroke(g, body, Theme.Border, rad, Math.Max(1f, s));
            }
            else if (Primary)
            {
                fg = Theme.Ink;
                Theme.Grad(g, body, down ? Theme.AccentPressTop : hover ? Theme.AccentHoverTop : Theme.AccentTop,
                    down ? Theme.AccentPressBottom : hover ? Theme.AccentHoverBottom : Theme.AccentBottom, rad);
            }
            else
            {
                fg = Theme.Text;
                Theme.Grad(g, body, down ? Theme.CardPress : hover ? Theme.Mix(Theme.CardHi, Color.White, 0.05f) : Theme.CardTop,
                    down ? Theme.CardPress : hover ? Theme.CardHi : Theme.CardBottom, rad);
                Theme.Stroke(g, body, hover ? Theme.BorderHover : Theme.Border, rad, Math.Max(1f, s));
            }
            if (Enabled && Focused && ShowFocusCues) Theme.Stroke(g, body, Color.FromArgb(220, Theme.Text), rad, Math.Max(1f, s));
            TextRenderer.DrawText(g, Text, font, ClientRectangle, fg, Theme.Center);
        }

        protected override void Dispose(bool disposing) { if (disposing) font.Dispose(); base.Dispose(disposing); }
    }

    // two or more choices in one recessed track, the chosen one lit in the accent
    sealed class Seg : Control
    {
        readonly string[] items;
        readonly float s;
        readonly Font font;
        int index;
        public event EventHandler Changed;

        public Seg(float scale, params string[] choices)
        {
            s = scale; items = choices;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            font = Fonts.Semi(9.5f, s);
        }

        public int Index
        {
            get { return index; }
            set { if (value != index && value >= 0 && value < items.Length) { index = value; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); } }
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); Index = Math.Min(items.Length - 1, Math.Max(0, e.X * items.Length / Math.Max(1, Width))); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left) Index = index - 1; else if (e.KeyCode == Keys.Right) Index = index + 1;
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.DrawField(g, new Rectangle(0, 0, Width, Height), 8f * s, Focused && ShowFocusCues, s);
            float inset = 3f * s, w = (Width - inset * 2) / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var r = new RectangleF(inset + w * i, inset, w, Height - inset * 2);
                if (i == index) Theme.Grad(g, r, Theme.AccentTop, Theme.AccentBottom, 6f * s);
                TextRenderer.DrawText(g, items[i], font, Rectangle.Round(r), i == index ? Theme.Ink : Theme.Sub, Theme.Center);
            }
        }

        protected override void Dispose(bool disposing) { if (disposing) font.Dispose(); base.Dispose(disposing); }
    }

    // a switch with a title and a line of help under it
    sealed class Toggle : Control
    {
        readonly float s;
        readonly Font fTitle, fSub;
        readonly string sub;
        bool on;
        public event EventHandler CheckedChanged;

        public Toggle(float scale, string title, string help, bool initial)
        {
            s = scale; Text = title; sub = help; on = initial;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            fTitle = Fonts.Ui(9.5f, s);
            fSub = Fonts.Ui(8.5f, s);
        }

        public bool Checked
        {
            get { return on; }
            set { if (on != value) { on = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); Checked = !on; }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space) Checked = !on; }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float tw = 36f * s, th = 20f * s, ty = 2f * s;
            var track = new RectangleF(0.5f, ty, tw - 1, th);
            if (on) Theme.Grad(g, track, Theme.AccentTop, Theme.AccentBottom, th / 2);
            else { Theme.Fill(g, track, Theme.CardSoft, th / 2); Theme.Stroke(g, track, Theme.BorderHover, th / 2, Math.Max(1f, s)); }
            if (Focused && ShowFocusCues) Theme.Stroke(g, RectangleF.Inflate(track, 2 * s, 2 * s), Color.FromArgb(220, Theme.Text), th / 2 + 2 * s, Math.Max(1f, s));
            float k = th - 6f * s, kx = on ? track.Right - k - 3f * s : track.X + 3f * s;
            using (var b = new SolidBrush(on ? Theme.Ink : Theme.Sub)) g.FillEllipse(b, kx, ty + 3f * s, k, k);
            int x = (int)(tw + 12 * s);
            TextRenderer.DrawText(g, Text, fTitle, new Rectangle(x, 0, Width - x, (int)(24 * s)), Theme.Text, Theme.Left);
            TextRenderer.DrawText(g, sub, fSub, new Rectangle(x, (int)(24 * s), Width - x, (int)(18 * s)), Theme.Dim, Theme.Left);
        }

        protected override void Dispose(bool disposing) { if (disposing) { fTitle.Dispose(); fSub.Dispose(); } base.Dispose(disposing); }
    }

    // a recessed text box with a placeholder and the accent focus ring
    sealed class Field : Control
    {
        public readonly TextBox Box;
        readonly float s;
        readonly Font fPlace;
        readonly string placeholder;

        public Field(float scale, string hint)
        {
            s = scale; placeholder = hint;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.ContainerControl | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            fPlace = Fonts.Ui(9.5f, s);
            Box = new TextBox { BorderStyle = BorderStyle.None, BackColor = Theme.FieldMid, ForeColor = Theme.Text, Font = Fonts.Ui(9.5f, s), AutoSize = false, Visible = false };
            Box.GotFocus += delegate { Box.Visible = true; Invalidate(); };
            Box.LostFocus += delegate { Box.Visible = Box.Text.Length > 0; Invalidate(); };
            Box.TextChanged += delegate { if (Box.Text.Length > 0) Box.Visible = true; Invalidate(); };
            Controls.Add(Box);
        }

        public override string Text { get { return Box.Text; } set { Box.Text = value ?? ""; Box.Visible = Box.Text.Length > 0 || Box.Focused; } }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int h = Box.Font.Height + (int)(6 * s);   // Lexend is tall; the box needs room for descenders
            Box.SetBounds((int)(12 * s), (Height - h) / 2 - (int)(2 * s), Math.Max(10, Width - (int)(24 * s)), h);
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Box.Visible = true; Box.Focus(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.DrawField(g, new Rectangle(0, 0, Width, Height), 8f * s, Box.Focused, s);
            if (!Box.Visible)
                TextRenderer.DrawText(g, placeholder, fPlace, new Rectangle((int)(12 * s), 0, Width - (int)(24 * s), Height), Theme.Dim, Theme.Left);
        }

        protected override void Dispose(bool disposing) { if (disposing) { fPlace.Dispose(); Box.Font.Dispose(); } base.Dispose(disposing); }
    }

    // the checklist of airing shows, drawn like Blend's rows
    sealed class ShowList : ListBox
    {
        readonly float s;
        readonly Font fName, fMeta;
        readonly List<bool> ticks = new List<bool>();
        int hot = -1;
        public event EventHandler TicksChanged;

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string ids);

        public ShowList(float scale)
        {
            s = scale;
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            BackColor = Theme.FieldMid;
            ItemHeight = (int)(34 * s);
            fName = Fonts.Ui(9.5f, s);
            fMeta = Fonts.Ui(8.5f, s);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { SetWindowTheme(Handle, "DarkMode_Explorer", null); } catch { }   // dark scroll bar
        }

        public void SetShows(IList<Show> shows)
        {
            BeginUpdate();
            Items.Clear(); ticks.Clear();
            foreach (Show sh in shows) { Items.Add(sh); ticks.Add(true); }
            EndUpdate();
            hot = -1;
            if (TicksChanged != null) TicksChanged(this, EventArgs.Empty);
        }

        public int CheckedCount { get { return ticks.Count(t => t); } }

        public IEnumerable<Show> CheckedShows
        {
            get { for (int i = 0; i < Items.Count; i++) if (ticks[i]) yield return (Show)Items[i]; }
        }

        void Flip(int i)
        {
            if (i < 0 || i >= ticks.Count) return;
            ticks[i] = !ticks[i];
            Invalidate();
            if (TicksChanged != null) TicksChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); int i = IndexFromPoint(e.Location); if (i >= 0) { SelectedIndex = i; Flip(i); } }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int i = IndexFromPoint(e.Location); if (i != hot) { hot = i; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = -1; Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space) Flip(SelectedIndex); }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            int i = e.Index;
            if (i < 0 || i >= Items.Count) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var row = e.Bounds;
            using (var back = new SolidBrush(BackColor)) g.FillRectangle(back, row);
            bool lit = i == hot || (i == SelectedIndex && Focused && ShowFocusCues);
            if (lit) Theme.Fill(g, new RectangleF(row.X + 4 * s, row.Y + 1, row.Width - 8 * s, row.Height - 2), Theme.CardHi, 7f * s);
            float bs = 16f * s, bx = row.X + 14 * s, by = row.Y + (row.Height - bs) / 2;
            var box = new RectangleF(bx, by, bs, bs);
            if (ticks[i])
            {
                Theme.Grad(g, box, Theme.AccentTop, Theme.AccentBottom, 4.5f * s);
                using (var pen = new Pen(Theme.Ink, Math.Max(1.6f, 1.8f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { new PointF(bx + bs * 0.26f, by + bs * 0.52f), new PointF(bx + bs * 0.43f, by + bs * 0.69f), new PointF(bx + bs * 0.75f, by + bs * 0.32f) });
            }
            else
            {
                Theme.Fill(g, box, Theme.CardSoft, 4.5f * s);
                Theme.Stroke(g, new RectangleF(box.X + 0.5f, box.Y + 0.5f, box.Width - 1, box.Height - 1), Theme.BorderHover, 4.5f * s, Math.Max(1f, s));
            }
            var sh = (Show)Items[i];
            string meta = sh.Episodes > 0 ? sh.Episodes + " eps" : "";
            int metaW = meta.Length > 0 ? (int)(64 * s) : 0;
            int tx = (int)(bx + bs + 12 * s);
            TextRenderer.DrawText(g, sh.Name, fName, new Rectangle(tx, row.Y, row.Right - tx - metaW - (int)(14 * s), row.Height), ticks[i] ? Theme.Text : Theme.Sub, Theme.Left);
            if (metaW > 0) TextRenderer.DrawText(g, meta, fMeta, new Rectangle(row.Right - metaW - (int)(14 * s), row.Y, metaW, row.Height), Theme.Dim, Theme.Right);
        }

        protected override void Dispose(bool disposing) { if (disposing) { fName.Dispose(); fMeta.Dispose(); } base.Dispose(disposing); }
    }
}
