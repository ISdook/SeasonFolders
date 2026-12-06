using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SeasonFolders
{
    // one window, laid out like Blend's dialogs: title, a settings card, actions, then the list of airing shows
    sealed class MainForm : Form
    {
        readonly float s;
        readonly Seg site;
        readonly Field user, clientId, library;
        readonly Toggle tellBlend;
        readonly Btn browse, get, make, getId, howTo;
        readonly ShowList list;
        readonly AppSettings cfg = AppSettings.Load();
        readonly Font fTitle, fSub, fLabel, fSmall, fStatus;

        static readonly Color LinkBlue = Color.FromArgb(255, 76, 168, 255);   // Blend's sky-blue accent preset
        Rectangle card, well, statusRect, blendRect;
        bool overBlend;
        int rowSite, rowUser, rowClient, rowLib, labelX, labelW, capY;
        string status = "";
        bool statusError;

        public MainForm()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) s = g.DpiX / 96f;
            Text = "Season Folders";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(S(540), Math.Min(S(680), Screen.PrimaryScreen.WorkingArea.Height - S(90)));
            MinimumSize = SizeFromClientSize(new Size(S(500), Math.Min(S(600), Screen.PrimaryScreen.WorkingArea.Height - S(90))));

            fTitle = Fonts.Semi(13f, s); fSub = Fonts.Ui(8.75f, s); fLabel = Fonts.Semi(9.25f, s); fSmall = Fonts.Ui(8.5f, s); fStatus = Fonts.Ui(9f, s);

            site = new Seg(s, "AniList", "MyAnimeList");
            user = new Field(s, "Your username");
            clientId = new Field(s, "Paste your MAL Client ID");
            library = new Field(s, "Where the folders go");
            tellBlend = new Toggle(s, "Tell Blend which anime each folder is", "AniSkip, Discord and list sync work from the first episode", true);
            browse = new Btn("Browse", s, false);
            getId = new Btn("Get Client ID", s, false);
            howTo = new Btn("Step-by-step guide", s, false);
            get = new Btn("Get my list", s, false);
            make = new Btn("Create folders", s, true) { Enabled = false };
            list = new ShowList(s) { Visible = false };
            Controls.AddRange(new Control[] { site, user, clientId, library, tellBlend, browse, getId, howTo, get, make, list });

            site.Index = cfg.Site == "mal" ? 1 : 0;
            user.Text = cfg.User;
            library.Text = cfg.Library;
            clientId.Text = cfg.ClientId.Length > 0 ? cfg.ClientId : BlendMap.ClientIdFromBlend();

            site.Changed += delegate { DoLayout(); };
            browse.Click += delegate
            {
                string pick = FolderPicker.Pick(this, "Where this season's folders go", library.Text);
                if (pick != null) library.Text = pick;
            };
            getId.Click += delegate { Links.Open(Links.MalApi); };
            howTo.Click += delegate { using (var guide = new GuideForm(s)) guide.ShowDialog(this); };
            get.Click += GetList;
            make.Click += CreateFolders;
            list.TicksChanged += delegate { make.Enabled = list.CheckedCount > 0; Invalidate(); };
            KeyEventHandler enter = (o, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; GetList(null, null); } };
            user.Box.KeyDown += enter;
            clientId.Box.KeyDown += enter;
            DoLayout();
        }

        int S(float v) { return (int)Math.Round(v * s); }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.ApplyTitleBar(Handle); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (list != null) DoLayout(); }

        void DoLayout()
        {
            int pad = S(20), W = ClientSize.Width, H = ClientSize.Height;
            bool mal = site.Index == 1;
            int rowH = S(44), fh = S(34);
            int top = S(76);
            labelX = pad + S(16);
            labelW = S(104);
            int ix = labelX + labelW, iw = W - pad - S(16) - ix;
            int cy = top + S(16);

            rowSite = cy; site.SetBounds(ix, cy, Math.Min(iw, S(260)), fh); cy += rowH;
            rowUser = cy; user.SetBounds(ix, cy, iw, fh); cy += rowH;
            clientId.Visible = getId.Visible = howTo.Visible = mal;
            rowClient = cy;
            if (mal)
            {
                clientId.SetBounds(ix, cy, iw, fh); cy += fh + S(8);
                getId.SetBounds(ix, cy, S(130), S(30)); howTo.SetBounds(ix + S(140), cy, S(180), S(30)); cy += S(30) + S(14);
            }
            else cy += rowH;
            rowLib = cy; library.SetBounds(ix, cy, iw - S(90), fh); browse.SetBounds(ix + iw - S(80), cy, S(80), fh); cy += rowH;
            tellBlend.SetBounds(labelX, cy + S(2), W - pad * 2 - S(32), S(44)); cy += S(56);
            card = new Rectangle(pad, top, W - pad * 2, cy - top);

            int by = card.Bottom + S(14);
            get.SetBounds(pad, by, S(124), S(36));
            make.SetBounds(W - pad - S(150), by, S(150), S(36));

            capY = by + S(36) + S(16);
            int wy = capY + S(26);
            statusRect = new Rectangle(pad, H - S(48), W - pad * 2, S(36));
            well = new Rectangle(pad, wy, W - pad * 2, Math.Max(S(80), statusRect.Y - S(8) - wy));
            list.SetBounds(well.X + S(5), well.Y + S(5), well.Width - S(10), well.Height - S(10));
            Invalidate();
        }

        // "Helper tool for Blend: ...", with Blend as a blue link to its repo
        void DrawSubtitle(Graphics g, int x, int y, int h)
        {
            const TextFormatFlags tf = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Left;
            Func<string, int> wd = t => TextRenderer.MeasureText(g, t, fSub, new Size(int.MaxValue, h), tf).Width;
            string pre = "Helper tool for ", post = ": one folder per anime you're watching now";
            int wBlend = wd("Blend"), xBlend = x + wd(pre + "Blend") - wBlend;
            TextRenderer.DrawText(g, pre, fSub, new Rectangle(x, y, xBlend - x + S(4), h), Theme.Dim, tf);
            TextRenderer.DrawText(g, "Blend", fSub, new Rectangle(xBlend, y, wBlend + S(4), h), LinkBlue, tf);
            TextRenderer.DrawText(g, post, fSub, new Rectangle(xBlend + wBlend, y, ClientSize.Width - xBlend - wBlend - S(20), h), Theme.Dim, tf);
            blendRect = new Rectangle(xBlend, y, wBlend, h);
            if (overBlend) using (var pen = new Pen(LinkBlue)) g.DrawLine(pen, xBlend, y + h - S(2), xBlend + wBlend, y + h - S(2));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool over = blendRect.Contains(e.Location);
            if (over == overBlend) return;
            overBlend = over;
            Cursor = over ? Cursors.Hand : Cursors.Default;
            Invalidate(blendRect);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (blendRect.Contains(e.Location)) Links.Open(Links.BlendRepo);
        }

        void Say(string text, bool error)
        {
            status = text; statusError = error;
            Invalidate(statusRect);
        }

        void Remember()
        {
            cfg.Site = site.Index == 1 ? "mal" : "anilist"; cfg.User = user.Text.Trim(); cfg.Library = library.Text.Trim(); cfg.ClientId = clientId.Text.Trim();
            cfg.Save();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            int pad = S(20), W = ClientSize.Width;

            TextRenderer.DrawText(g, "Season Folders", fTitle, new Rectangle(pad, S(16), W - pad * 2, S(26)), Theme.Text, Theme.Left);
            DrawSubtitle(g, pad, S(43), S(18));

            Theme.DrawCard(g, card, S(10));
            Action<string, int> label = (text, y) => TextRenderer.DrawText(g, text, fLabel, new Rectangle(labelX, y, labelW, S(34)), Theme.Sub, Theme.Left);
            label("Watching list", rowSite);
            label("Username", rowUser);
            label(site.Index == 1 ? "Client ID" : "API key", rowClient);
            if (site.Index == 0)
                TextRenderer.DrawText(g, "Not needed for AniList. Just keep your list public.", fSmall, new Rectangle(labelX + labelW, rowClient, card.Right - S(16) - labelX - labelW, S(34)), Theme.Dim, Theme.Left);
            label("Library", rowLib);

            TextRenderer.DrawText(g, "Airing now", fLabel, new Rectangle(pad, capY, S(200), S(22)), Theme.Sub, Theme.Left);
            if (list.Items.Count > 0)
                TextRenderer.DrawText(g, list.CheckedCount + " of " + list.Items.Count + " selected", fSmall, new Rectangle(W - pad - S(200), capY, S(200), S(22)), Theme.Dim, Theme.Right);

            Theme.DrawField(g, well, S(10), false, s);
            if (list.Items.Count == 0)
                TextRenderer.DrawText(g, "Press Get my list to see what is airing", fSmall, well, Theme.Dim, Theme.Center);

            TextRenderer.DrawText(g, status, fStatus, statusRect, statusError ? Theme.Red : Theme.Sub, Theme.Wrap);
        }

        async void GetList(object sender, EventArgs e)
        {
            string name = user.Text.Trim(), cid = clientId.Text.Trim();
            bool mal = site.Index == 1;
            if (!get.Enabled) return;
            if (name.Length == 0) { Say("Type your username first.", true); return; }
            if (mal && cid.Length == 0) { Say("MAL needs a Client ID. Make one free at myanimelist.net/apiconfig.", true); return; }
            Remember();
            get.Enabled = make.Enabled = false;
            Say("Reading your list...", false);
            try
            {
                List<Show> shows = await Task.Run(() => mal ? Lists.Mal(name, cid) : Lists.AniList(name));
                list.SetShows(shows);
                list.Visible = shows.Count > 0;
                Say(shows.Count > 0 ? shows.Count + " airing now. Untick any you don't want a folder for."
                                    : "Nothing airing is on your Watching list right now.", false);
            }
            catch (Exception ex) { Say(ex.Message, true); }
            finally { get.Enabled = true; make.Enabled = list.CheckedCount > 0; Invalidate(); }
        }

        void CreateFolders(object sender, EventArgs e)
        {
            string lib = library.Text.Trim();
            if (lib.Length == 0) { Say("Pick a library folder first.", true); return; }
            Remember();
            try
            {
                List<Made> made = Folders.Create(lib, list.CheckedShows.ToList());
                string msg = made.Count(m => !m.Existed) + " folders made, " + made.Count(m => m.Existed) + " already there.";
                if (tellBlend.Checked)
                {
                    int set = BlendMap.Merge(BlendMap.MapPath, made);
                    msg += " Blend now knows " + set + (set < made.Count ? " (the rest you picked yourself)" : "") + ". Restart Blend to pick them up.";
                }
                Say(msg, false);
            }
            catch (Exception ex) { Say(ex.Message, true); }
        }
    }
}
