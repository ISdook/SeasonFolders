using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SeasonFolders
{
    static class Links
    {
        public const string MalApi = "https://myanimelist.net/apiconfig", BlendRepo = "https://github.com/iiiPingo/blend";

        public static void Open(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }
    }

    // the step-by-step "how do I get a MAL Client ID" window (AniList needs no key)
    sealed class GuideForm : Form
    {
        const string Redirect = "http://localhost";
        const string Description = "A personal tool that makes a folder for each anime I am watching this season";

        readonly float s;
        readonly GuideView view;
        readonly Btn open, copyRedirect, copyDesc;
        readonly Font fTitle, fSub;

        public GuideForm(float scale)
        {
            s = scale;
            Text = "MAL Client ID guide";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            DoubleBuffered = true;
            int h = Math.Min(S(660), Screen.PrimaryScreen.WorkingArea.Height - S(70));
            ClientSize = new Size(S(540), h);
            fTitle = Fonts.Semi(13f, s); fSub = Fonts.Ui(8.75f, s);

            view = new GuideView(s);
            open = new Btn("Open MAL API page", s, true);
            copyRedirect = new Btn("Copy Redirect URL", s, false);
            copyDesc = new Btn("Copy Description", s, false);
            Controls.AddRange(new Control[] { view, open, copyRedirect, copyDesc });
            open.Click += delegate { Links.Open(Links.MalApi); };
            copyRedirect.Click += delegate { Copy(copyRedirect, Redirect, "Copy Redirect URL"); };
            copyDesc.Click += delegate { Copy(copyDesc, Description, "Copy Description"); };

            int pad = S(20), by = ClientSize.Height - S(54);
            open.SetBounds(pad, by, S(170), S(36));
            copyRedirect.SetBounds(pad + S(180), by, S(166), S(36));
            copyDesc.SetBounds(pad + S(356), by, S(144), S(36));
            view.SetBounds(0, S(72), ClientSize.Width, by - S(12) - S(72));
        }

        int S(float v) { return (int)Math.Round(v * s); }

        void Copy(Btn b, string text, string back)
        {
            try { Clipboard.SetText(text); } catch { return; }
            b.Text = "Copied";
            var t = new Timer { Interval = 1400 };
            t.Tick += delegate { t.Stop(); t.Dispose(); if (!b.IsDisposed) b.Text = back; };
            t.Start();
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.ApplyTitleBar(Handle); }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            if (keyData == Keys.Down) { view.By(S(48)); return true; }
            if (keyData == Keys.Up) { view.By(-S(48)); return true; }
            if (keyData == Keys.PageDown) { view.By(view.Height - S(40)); return true; }
            if (keyData == Keys.PageUp) { view.By(-(view.Height - S(40))); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Bg);
            int pad = S(20), w = ClientSize.Width - pad * 2;
            TextRenderer.DrawText(g, "Get a MAL Client ID", fTitle, new Rectangle(pad, S(16), w, S(26)), Theme.Text, Theme.Left);
            TextRenderer.DrawText(g, "About two minutes, and you only do it once. AniList needs no key.", fSub, new Rectangle(pad, S(43), w, S(18)), Theme.Dim, Theme.Left);
        }

        protected override void Dispose(bool disposing) { if (disposing) { fTitle.Dispose(); fSub.Dispose(); } base.Dispose(disposing); }

        // numbered steps, then a few notes; scrolls with the wheel or the arrow keys
        sealed class GuideView : Control
        {
            static readonly string[][] Steps =
            {
                new[] { "Sign in to MyAnimeList", "Use the account whose list you want to read. Then press Open MAL API page below, or go to myanimelist.net/apiconfig." },
                new[] { "Press Create ID", "It is the button on the API page." },
                new[] { "Fill in the app details", "App Name: anything, like Season Folders. App Type: other (not web). App Redirect URL: " + Redirect + ". App Description: any sentence. The two Copy buttons below put the redirect URL and a description on your clipboard." },
                new[] { "Finish the form", "Commercial / Non-Commercial: non-commercial. Purpose of Use: hobbyist. Enter your name, tick the agreement box yourself, then press Submit." },
                new[] { "Copy the Client ID", "Press Edit on your new app and copy the Client ID. You do not need the Client Secret, so keep it private." },
                new[] { "Paste it into Season Folders", "Put it in the Client ID box and press Get my list. It is remembered for next time." },
            };

            static readonly string[] Notes =
            {
                "Already use MAL sync in Blend with your own Client ID? Season Folders reads it from Blend's settings, so the box is filled in for you.",
                "Your MAL anime list has to be public, or MAL will not hand it over.",
                "Invalid client id: you copied the Client Secret or only part of the ID. Copy the Client ID again.",
                "Only shows MAL marks as currently airing, and that are on your Watching list, get a folder.",
            };

            readonly float s;
            readonly Font fHead, fBody, fBold;
            int scroll;

            public GuideView(float scale)
            {
                s = scale;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                BackColor = Theme.Bg;
                fHead = Fonts.Semi(10f, s); fBody = Fonts.Ui(9.25f, s); fBold = Fonts.Semi(9.5f, s);
            }

            int S(float v) { return (int)Math.Round(v * s); }
            int Max { get { return Math.Max(0, Flow(null) - Height); } }

            public void By(int dy) { scroll = Math.Max(0, Math.Min(Max, scroll + dy)); Invalidate(); }
            protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); By(-e.Delta / 120 * S(48)); }
            protected override void OnResize(EventArgs e) { base.OnResize(e); scroll = Math.Min(scroll, Max); }

            int Measure(string text, Font f, int width)
            {
                return TextRenderer.MeasureText(text, f, new Size(width, int.MaxValue), Theme.Wrap).Height;
            }

            // lays everything out from the top (shifted up by the scroll); paints when g is given. returns the full content height
            int Flow(Graphics g)
            {
                int pad = S(20), w = Width - pad * 2 - S(12);
                int tx = pad + S(40), tw = w - S(40);
                int y = S(4) - scroll;
                for (int i = 0; i < Steps.Length; i++)
                {
                    int th = Measure(Steps[i][0], fBold, tw), bh = Measure(Steps[i][1], fBody, tw);
                    if (g != null)
                    {
                        var badge = new RectangleF(pad, y, S(26), S(26));
                        Theme.Grad(g, badge, Theme.AccentTop, Theme.AccentBottom, S(13));
                        TextRenderer.DrawText(g, (i + 1).ToString(), fBold, Rectangle.Round(badge), Theme.Ink, Theme.Center);
                        TextRenderer.DrawText(g, Steps[i][0], fBold, new Rectangle(tx, y + S(2), tw, th), Theme.Text, Theme.Wrap);
                        TextRenderer.DrawText(g, Steps[i][1], fBody, new Rectangle(tx, y + S(2) + th + S(3), tw, bh), Theme.Sub, Theme.Wrap);
                    }
                    y += S(2) + th + S(3) + bh + S(20);
                }
                if (g != null) TextRenderer.DrawText(g, "Good to know", fHead, new Rectangle(pad, y, w, S(22)), Theme.Text, Theme.Left);
                y += S(30);
                foreach (string n in Notes)
                {
                    int h = Measure(n, fBody, tw);
                    if (g != null)
                    {
                        using (var b = new SolidBrush(Theme.BorderHover)) g.FillEllipse(b, pad + S(10), y + S(7), S(6), S(6));
                        TextRenderer.DrawText(g, n, fBody, new Rectangle(tx, y, tw, h), Theme.Sub, Theme.Wrap);
                    }
                    y += h + S(12);
                }
                return y + scroll + S(8);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Theme.Bg);
                int total = Flow(g);
                if (total > Height)
                {
                    int th = Math.Max(S(24), Height * Height / total);
                    int ty = (int)((Height - th) * (scroll / (float)Math.Max(1, total - Height)));
                    Theme.Fill(g, new RectangleF(Width - S(10), ty, S(5), th), Theme.Border, S(2.5f));
                }
            }

            protected override void Dispose(bool disposing) { if (disposing) { fHead.Dispose(); fBody.Dispose(); fBold.Dispose(); } base.Dispose(disposing); }
        }
    }
}
