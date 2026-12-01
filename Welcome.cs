// Presentazione per chi usa CorbolImg per la prima volta: 5 pagine (visualizzatore, convertitore, Griglia IA alla Blade Runner,
// Crea con l'IA, Modifica con l'IA). Compare una volta sola al primo avvio (setting welcome=1) e si riapre dal menu ⋯ → Benvenuto.
// Le illustrazioni sono disegnate qui, con i testi nella lingua dell'app. Come in CorbolPrompt.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CorbolImg
{
    // Guida: la wiki su GitHub nella lingua dell'app (italiano, altrimenti inglese)
    static class Help
    {
        public static string Page(string it, string en) { return AppVersion.RepoUrl + "/wiki/" + (L.Code == "it" ? it : en); }
    }

    class WelcomeForm : Form
    {
        static WelcomeForm open;

        public static void ShowFor(Form owner)
        {
            if (open == null || open.IsDisposed) open = new WelcomeForm(owner.Icon);
            if (!open.Visible) open.Show(owner);
            open.Activate();
        }

        // Al primo avvio, una volta sola
        public static void FirstRun(Form owner)
        {
            if (Settings.Get("welcome", false)) return;
            Settings.Set("welcome", true);
            Settings.Save();
            var t = new Timer { Interval = 700 };
            t.Tick += delegate { t.Stop(); t.Dispose(); if (!owner.IsDisposed) ShowFor(owner); };
            t.Start();
        }

        const int Pages = 5;
        readonly Panel art;
        readonly Label lblTitle, lblText;
        readonly Button btnBack, btnNext;
        readonly LinkLabel lnkSkip, lnkGuide;
        int page;

        static readonly Color ArtBack = Color.FromArgb(243, 245, 248), Accent = Color.FromArgb(124, 58, 237);
        static readonly Color WinBar = Color.FromArgb(250, 250, 250), Line = Color.FromArgb(200, 205, 212);

        WelcomeForm(Icon icon)
        {
            Text = L.T("Benvenuto in CorbolImg", "Welcome to CorbolImg");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;
            if (icon != null) Icon = icon;

            art = new DoubleBufferedPanel { Location = new Point(0, 0), Size = new Size(560, 230), BackColor = ArtBack };
            art.Paint += (s, e) => DrawArt(e.Graphics, art.ClientSize);
            lblTitle = new Label { AutoSize = true, Location = new Point(24, 246), Font = new Font("Segoe UI Semibold", 12f) };
            lblText = new Label { AutoSize = false, Location = new Point(24, 282), Size = new Size(512, 150), Font = new Font("Segoe UI", 10.5f) };
            lnkGuide = new LinkLabel { Text = L.T("Apri la guida completa", "Open the full guide"), AutoSize = false, Location = new Point(24, 438), Size = new Size(260, 26),
                                       TextAlign = ContentAlignment.MiddleLeft, LinkBehavior = LinkBehavior.AlwaysUnderline, Visible = false, LinkColor = Accent, ActiveLinkColor = Accent };
            lnkGuide.LinkClicked += delegate { Util.OpenUrl(Help.Page("Home", "English")); };
            lnkSkip = new LinkLabel { Text = L.T("Salta", "Skip"), AutoSize = false, Location = new Point(24, 485), Size = new Size(200, 26),
                                      TextAlign = ContentAlignment.MiddleLeft, LinkBehavior = LinkBehavior.AlwaysUnderline, LinkColor = Accent, ActiveLinkColor = Accent };
            lnkSkip.LinkClicked += delegate { Close(); };
            btnBack = new Button { Text = L.T("Indietro", "Back"), Location = new Point(332, 482), Size = new Size(100, 32) };
            btnNext = new Button { Location = new Point(440, 482), Size = new Size(100, 32) };
            btnBack.Click += delegate { if (page > 0) { page--; ShowPage(); } };
            btnNext.Click += delegate { if (page < Pages - 1) { page++; ShowPage(); } else Close(); };
            AcceptButton = btnNext;
            KeyPreview = true;
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
                else if (e.KeyCode == Keys.Right && page < Pages - 1) { page++; ShowPage(); }
                else if (e.KeyCode == Keys.Left && page > 0) { page--; ShowPage(); }
            };
            Controls.AddRange(new Control[] { art, lblTitle, lblText, lnkGuide, lnkSkip, btnBack, btnNext });
            ClientSize = new Size(560, 528);
            ShowPage();
            Shown += delegate { btnNext.Focus(); };
        }

        void ShowPage()
        {
            btnBack.Enabled = page > 0;
            btnNext.Text = page < Pages - 1 ? L.T("Avanti", "Next") : L.T("Inizia", "Start");
            lnkSkip.Visible = page < Pages - 1;
            lnkGuide.Visible = page == Pages - 1;
            switch (page)
            {
                case 0:
                    lblTitle.Text = L.T("Il visualizzatore", "The viewer");
                    lblText.Text = L.T("Apri una foto e scorri le altre della cartella con le frecce ← →. Zoom con la rotellina, doppio clic per il 100%, " +
                                       "rotazione, schermo intero (F11) e presentazione (F5). Il tasto I mostra data dello scatto, fotocamera, esposizione " +
                                       "e posizione GPS. Apre anche HEIC, WebP, AVIF, RAW e GIF animate.",
                                       "Open a photo and browse the others in the folder with the ← → keys. Zoom with the mouse wheel, double-click for 100%, " +
                                       "rotation, full screen (F11) and slideshow (F5). The I key shows the date taken, camera, exposure " +
                                       "and GPS location. It also opens HEIC, WebP, AVIF, RAW and animated GIFs.");
                    break;
                case 1:
                    lblTitle.Text = L.T("Il convertitore", "The converter");
                    lblText.Text = L.T("Salva come (Ctrl+S) cambia il formato dell'immagine aperta; Converti (Ctrl+E) ne converte molte insieme, " +
                                       "anche ridotte. Prima di convertire vedi quanto peserà ogni file e il totale. L'originale non viene mai sovrascritto. " +
                                       "Da Esplora file: tasto destro → Invia a → CorbolImg.",
                                       "Save as (Ctrl+S) changes the format of the open image; Convert (Ctrl+E) converts many at once, " +
                                       "also downscaled. Before converting you see how big each file will be and the total. The original is never overwritten. " +
                                       "From File Explorer: right-click → Send to → CorbolImg.");
                    break;
                case 2:
                    lblTitle.Text = L.T("La Griglia IA, come in Blade Runner", "The AI grid, like in Blade Runner");
                    lblText.Text = L.T("Come Deckard davanti alla macchina Esper: «Zooma su B3. Migliora. Spostati a destra. Migliora ancora. Dammi una copia.» " +
                                       "La Griglia IA (tasto G) divide la foto a scacchiera, entra nei riquadri e l'IA ricostruisce i dettagli, sul tuo PC. " +
                                       "Lo chiedi all'assistente scrivendo o a voce, oppure con i pulsanti.",
                                       "Like Deckard at the Esper machine: \"Zoom into B3. Enhance. Track right. Enhance again. Give me a hard copy.\" " +
                                       "The AI grid (G key) divides the photo like a chessboard, goes into the tiles and AI rebuilds the details, on your PC. " +
                                       "Ask the assistant by typing or by voice, or use the buttons.");
                    break;
                case 3:
                    lblTitle.Text = L.T("Crea con l'IA", "Create with AI");
                    lblText.Text = L.T("Il pulsante Crea (Ctrl+N) apre un pad dove descrivi l'immagine che vuoi: un poster, un logo, un biglietto di auguri. " +
                                       "L'assistente la disegna e tu la correggi a parole: «sole più grande», «testo in corsivo». " +
                                       "Si salva in PNG, JPEG, WebP o SVG.",
                                       "The Create button (Ctrl+N) opens a pad where you describe the image you want: a poster, a logo, a greeting card. " +
                                       "The assistant draws it and you fix it in words: \"bigger sun\", \"italic text\". " +
                                       "It saves as PNG, JPEG, WebP or SVG.");
                    break;
                default:
                    lblTitle.Text = L.T("Modifica con l'IA", "Edit with AI");
                    lblText.Text = L.T("Tasto destro su una foto → Modifica con l'IA (Ctrl+M): titoli, frecce, cornici, ritocchi, ritaglio, " +
                                       "chiesti a parole all'assistente. La copia si salva accanto alla foto: l'originale non viene toccato. " +
                                       "Questa presentazione si riapre dal menu ⋯ → Benvenuto.",
                                       "Right-click a photo → Edit with AI (Ctrl+M): titles, arrows, frames, retouching, cropping, " +
                                       "asked in words to the assistant. The copy is saved next to the photo: the original is not touched. " +
                                       "You can reopen this tour from the ⋯ menu → Welcome tour.");
                    break;
            }
            art.Invalidate();
        }

        // ---------- illustrazioni ----------

        void DrawArt(Graphics g, Size sz)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            float u = sz.Height / 230f;
            switch (page)
            {
                case 0: DrawViewer(g, sz, u); break;
                case 1: DrawConverter(g, sz, u); break;
                case 2: DrawEsper(g, sz, u); break;
                case 3: DrawCreate(g, sz, u); break;
                default: DrawEdit(g, sz, u); break;
            }
            float d = 7 * u, gap = 8 * u, w = Pages * d + (Pages - 1) * gap, x = (sz.Width - w) / 2, y = sz.Height - 14 * u;
            for (int i = 0; i < Pages; i++)
                using (var br = new SolidBrush(i == page ? Accent : Line))
                    g.FillEllipse(br, x + i * (d + gap), y, d, d);
        }

        // Finestra chiara con ombra e barra in alto: restituisce l'area del contenuto
        static RectangleF Window(Graphics g, RectangleF r, float u, string title)
        {
            using (var sh = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillRectangle(sh, r.X + 4 * u, r.Y + 4 * u, r.Width, r.Height);
            using (var b = new SolidBrush(WinBar)) g.FillRectangle(b, r);
            using (var p = new Pen(Line)) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
            float th = 22 * u;
            using (var f = new Font("Segoe UI", 8f))
            using (var b = new SolidBrush(Color.FromArgb(70, 70, 70)))
                g.DrawString(title, f, b, r.X + 8 * u, r.Y + (th - f.GetHeight(g)) / 2);
            return new RectangleF(r.X + 1, r.Y + th, r.Width - 1, r.Height - th);
        }

        // La "foto" di esempio: tramonto sul mare con una barca a vela
        static void Photo(Graphics g, RectangleF r)
        {
            var clip = g.Clip;
            g.SetClip(r, CombineMode.Intersect);   // dentro l'eventuale ritaglio di chi chiama (lo zoom)
            float sea = r.Y + r.Height * 0.62f;
            using (var sky = new LinearGradientBrush(new RectangleF(r.X, r.Y, r.Width, sea - r.Y + 1), Color.FromArgb(70, 60, 140), Color.FromArgb(250, 160, 90), 90f))
                g.FillRectangle(sky, r.X, r.Y, r.Width, sea - r.Y + 1);
            float sr = r.Height * 0.16f;
            using (var sun = new SolidBrush(Color.FromArgb(255, 214, 120))) g.FillEllipse(sun, r.X + r.Width * 0.62f - sr, sea - sr * 1.1f, sr * 2, sr * 2);
            using (var hill = new SolidBrush(Color.FromArgb(90, 60, 110)))
                g.FillPolygon(hill, new[] { new PointF(r.X, sea), new PointF(r.X, sea - r.Height * 0.12f), new PointF(r.X + r.Width * 0.18f, sea - r.Height * 0.2f), new PointF(r.X + r.Width * 0.4f, sea) });
            using (var water = new LinearGradientBrush(new RectangleF(r.X, sea, r.Width, r.Bottom - sea + 1), Color.FromArgb(40, 70, 130), Color.FromArgb(20, 35, 80), 90f))
                g.FillRectangle(water, r.X, sea, r.Width, r.Bottom - sea + 1);
            using (var p = new Pen(Color.FromArgb(150, 255, 214, 120), Math.Max(1f, r.Height / 120f)))
                for (int i = 1; i <= 3; i++)
                {
                    float y = sea + i * (r.Bottom - sea) / 4.5f, hw = r.Width * (0.05f + 0.03f * i);
                    g.DrawLine(p, r.X + r.Width * 0.62f - hw, y, r.X + r.Width * 0.62f + hw, y);
                }
            // barca
            float bx = r.X + r.Width * 0.3f, by = sea + r.Height * 0.04f, bs = r.Height * 0.22f;
            using (var b = new SolidBrush(Color.FromArgb(30, 25, 40)))
            {
                g.FillPolygon(b, new[] { new PointF(bx - bs * 0.45f, by), new PointF(bx + bs * 0.45f, by), new PointF(bx + bs * 0.32f, by + bs * 0.14f), new PointF(bx - bs * 0.32f, by + bs * 0.14f) });
                g.FillPolygon(b, new[] { new PointF(bx, by - bs), new PointF(bx, by - bs * 0.05f), new PointF(bx - bs * 0.38f, by - bs * 0.05f) });
                g.FillPolygon(b, new[] { new PointF(bx + bs * 0.04f, by - bs * 0.85f), new PointF(bx + bs * 0.04f, by - bs * 0.05f), new PointF(bx + bs * 0.32f, by - bs * 0.05f) });
            }
            g.Clip = clip;
        }

        static void Shadowed(Graphics g, RectangleF r, float u)
        {
            using (var sh = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillRectangle(sh, r.X + 3 * u, r.Y + 3 * u, r.Width, r.Height);
            g.FillRectangle(Brushes.White, r);
            using (var p = new Pen(Line)) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        }

        void DrawViewer(Graphics g, Size sz, float u)
        {
            var r = new RectangleF(40 * u, 14 * u, sz.Width - 80 * u, 180 * u);
            var c = Window(g, r, u, "tramonto.jpg — CorbolImg");
            using (var b = new SolidBrush(Color.FromArgb(32, 32, 32))) g.FillRectangle(b, c);
            float pw = c.Height * 0.86f * 1.5f, ph = c.Height * 0.86f;
            var photo = new RectangleF(c.X + 24 * u, c.Y + (c.Height - ph) / 2, pw, ph);
            Photo(g, photo);
            // frecce ai lati
            using (var p = new Pen(Color.FromArgb(220, 255, 255, 255), 2.5f * u))
            {
                float cy = c.Y + c.Height / 2;
                g.DrawLines(p, new[] { new PointF(c.X + 16 * u, cy - 8 * u), new PointF(c.X + 9 * u, cy), new PointF(c.X + 16 * u, cy + 8 * u) });
                float ax = photo.Right + 10 * u;
                g.DrawLines(p, new[] { new PointF(ax, cy - 8 * u), new PointF(ax + 7 * u, cy), new PointF(ax, cy + 8 * u) });
            }
            // pannello informazioni
            var info = new RectangleF(photo.Right + 26 * u, c.Y + 8 * u, c.Right - photo.Right - 34 * u, c.Height - 16 * u);
            g.FillRectangle(Brushes.White, info);
            using (var f = new Font("Segoe UI", 7.5f))
            using (var fb = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            using (var grey = new SolidBrush(Color.FromArgb(110, 110, 110)))
            {
                float x = info.X + 7 * u, y = info.Y + 6 * u, lh = f.GetHeight(g) * 1.05f;
                g.DrawString(L.T("Informazioni", "Information"), fb, Brushes.Black, x, y); y += lh * 1.5f;
                string[] rows = { "JPEG · 4032 × 3024", "3,2 MB", L.T("12 ago 2026, 20:41", "Aug 12, 2026, 8:41 PM"), "f/1.8 · 1/250 s · ISO 50", "GPS 43,72° N · 10,40° E" };
                foreach (var s in rows) { g.DrawString(s, f, grey, x, y); y += lh * 1.25f; }
            }
        }

        void DrawConverter(Graphics g, Size sz, float u)
        {
            var r = new RectangleF(60 * u, 10 * u, sz.Width - 120 * u, 194 * u);
            var c = Window(g, r, u, L.T("Converti — CorbolImg", "Convert — CorbolImg"));
            g.FillRectangle(Brushes.White, c);
            using (var f = new Font("Segoe UI", 8f))
            using (var fb = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (var grey = new SolidBrush(Color.FromArgb(110, 110, 110)))
            using (var green = new SolidBrush(Color.FromArgb(22, 130, 60)))
            {
                float lh = f.GetHeight(g) * 1.35f, x0 = c.X + 10 * u, x1 = c.X + c.Width * 0.5f, x2 = c.X + c.Width * 0.72f, y = c.Y + 8 * u;
                g.DrawString(L.T("File", "File"), fb, Brushes.Black, x0, y);
                g.DrawString(L.T("Ora", "Now"), fb, Brushes.Black, x1, y);
                g.DrawString(L.T("Previsto", "Estimated"), fb, Brushes.Black, x2, y);
                y += lh;
                using (var p = new Pen(Line)) g.DrawLine(p, c.X + 6 * u, y - 3 * u, c.Right - 6 * u, y - 3 * u);
                string[,] rows = { { "IMG_2041.HEIC", "2,9 MB", "≈ 310 KB" }, { "IMG_2042.HEIC", "3,1 MB", "≈ 342 KB" }, { "spiaggia.png", "8,4 MB", "≈ 520 KB" }, { "tramonto.jpg", "3,2 MB", "≈ 298 KB" } };
                for (int i = 0; i < rows.GetLength(0); i++)
                {
                    var thumb = new RectangleF(x0, y + 1 * u, 18 * u, 12 * u);
                    Photo(g, thumb);
                    g.DrawString(rows[i, 0], f, Brushes.Black, x0 + 24 * u, y);
                    g.DrawString(rows[i, 1], f, grey, x1, y);
                    g.DrawString(rows[i, 2], f, green, x2, y);
                    y += lh;
                }
                y += 4 * u;
                g.DrawString("JPEG · " + L.T("qualità 85 · lato lungo 2000 px", "quality 85 · long side 2000 px"), f, grey, x0, y);
                string tot = L.T("Totale ≈ 1,4 MB, ora 17,6 MB, −92%", "Total ≈ 1.4 MB, now 17.6 MB, −92%");
                y += lh;
                g.DrawString(tot, fb, green, x0, y);
                var bt = new RectangleF(c.Right - 86 * u, c.Bottom - 30 * u, 76 * u, 22 * u);
                using (var b = new SolidBrush(Accent)) g.FillRectangle(b, bt);
                var sfc = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(L.T("Converti", "Convert"), fb, Brushes.White, bt, sfc);
            }
        }

        // La scena di Blade Runner: la foto su un monitor scuro, la scacchiera, il riquadro B3 ingrandito e gli ordini a voce
        void DrawEsper(Graphics g, Size sz, float u)
        {
            using (var bg = new LinearGradientBrush(new RectangleF(0, 0, sz.Width, sz.Height), Color.FromArgb(14, 18, 24), Color.FromArgb(28, 22, 40), 90f))
                g.FillRectangle(bg, 0, 0, sz.Width, sz.Height);
            Color glow = Color.FromArgb(120, 230, 255);
            var photo = new RectangleF(24 * u, 18 * u, 240 * u, 160 * u);
            Photo(g, photo);
            int cols = 4, rows = 4;
            float cw = photo.Width / cols, ch = photo.Height / rows;
            using (var p = new Pen(Color.FromArgb(170, glow), 1f * u))
            using (var f = new Font("Consolas", 7f, FontStyle.Bold))
            using (var tb = new SolidBrush(glow))
            {
                for (int i = 1; i < cols; i++) g.DrawLine(p, photo.X + i * cw, photo.Y, photo.X + i * cw, photo.Bottom);
                for (int j = 1; j < rows; j++) g.DrawLine(p, photo.X, photo.Y + j * ch, photo.Right, photo.Y + j * ch);
                g.DrawRectangle(p, photo.X, photo.Y, photo.Width, photo.Height);
                for (int i = 0; i < cols; i++)
                    for (int j = 0; j < rows; j++)
                        g.DrawString(((char)('A' + i)).ToString() + (j + 1), f, tb, photo.X + i * cw + 2 * u, photo.Y + j * ch + 1 * u);
            }
            // B3 evidenziato
            var tile = new RectangleF(photo.X + cw, photo.Y + 2 * ch, cw, ch);
            using (var p = new Pen(Color.FromArgb(255, 220, 90), 2f * u)) g.DrawRectangle(p, tile.X, tile.Y, tile.Width, tile.Height);
            // ingrandimento
            float zh = 116 * u, zw = zh * cw / ch;   // stesse proporzioni del riquadro
            var zoom = new RectangleF(photo.Right + (sz.Width - photo.Right - zw) / 2 + 6 * u, 18 * u, zw, zh);
            var state = g.Save();
            g.SetClip(zoom);
            var full = new RectangleF(zoom.X - (tile.X - photo.X) * (zoom.Width / tile.Width), zoom.Y - (tile.Y - photo.Y) * (zoom.Height / tile.Height),
                                      photo.Width * zoom.Width / tile.Width, photo.Height * zoom.Height / tile.Height);
            Photo(g, full);
            using (var scan = new Pen(Color.FromArgb(28, 0, 0, 0), 1f))
                for (float y = zoom.Y; y < zoom.Bottom; y += 3 * u) g.DrawLine(scan, zoom.X, y, zoom.Right, y);
            g.Restore(state);
            using (var p = new Pen(Color.FromArgb(255, 220, 90), 2f * u)) g.DrawRectangle(p, zoom.X, zoom.Y, zoom.Width, zoom.Height);
            using (var p = new Pen(Color.FromArgb(110, 255, 220, 90), 1f * u) { DashStyle = DashStyle.Dash })
            {
                g.DrawLine(p, tile.Right, tile.Y, zoom.X, zoom.Y);
                g.DrawLine(p, tile.Right, tile.Bottom, zoom.X, zoom.Bottom);
            }
            using (var f = new Font("Consolas", 7.5f, FontStyle.Bold))
            using (var b = new SolidBrush(Color.FromArgb(255, 220, 90)))
                g.DrawString("B3 ×4", f, b, zoom.X + 4 * u, zoom.Y + 3 * u);
            // gli ordini, come sullo schermo della macchina Esper
            string[] orders = L.Code == "it"
                ? new[] { "> ZOOMA SU B3", "> MIGLIORA", "> SPOSTATI A DESTRA", "> DAMMI UNA COPIA_" }
                : new[] { "> ZOOM INTO B3", "> ENHANCE", "> TRACK RIGHT", "> GIVE ME A HARD COPY_" };
            using (var f = new Font("Consolas", 8.5f, FontStyle.Bold))
            using (var b = new SolidBrush(glow))
            {
                float y = zoom.Bottom + 8 * u, lh = f.GetHeight(g) * 1.1f;
                foreach (var s in orders) { g.DrawString(s, f, b, zoom.X, y); y += lh; }
            }
        }

        void DrawCreate(Graphics g, Size sz, float u)
        {
            var r = new RectangleF(30 * u, 10 * u, sz.Width - 60 * u, 194 * u);
            var c = Window(g, r, u, L.T("Crea con l'IA — CorbolImg", "Create with AI — CorbolImg"));
            using (var b = new SolidBrush(Color.FromArgb(236, 238, 242))) g.FillRectangle(b, c);
            // poster
            float ph = c.Height - 16 * u, pw = ph * 0.75f;
            var poster = new RectangleF(c.X + 20 * u, c.Y + 8 * u, pw, ph);
            using (var sh = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillRectangle(sh, poster.X + 3 * u, poster.Y + 3 * u, pw, ph);
            Photo(g, poster);
            using (var f = new Font("Georgia", 10f, FontStyle.Bold))
            using (var sfc = new StringFormat { Alignment = StringAlignment.Center })
            {
                g.DrawString(L.T("ESTATE", "SUMMER"), f, Brushes.White, new RectangleF(poster.X, poster.Y + 10 * u, pw, 20 * u), sfc);
            }
            // pannello dell'assistente
            var p = new RectangleF(poster.Right + 24 * u, c.Y + 8 * u, c.Right - poster.Right - 32 * u, c.Height - 16 * u);
            g.FillRectangle(Brushes.White, p);
            using (var f = new Font("Segoe UI", 8f))
            using (var fb = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (var you = new SolidBrush(Color.FromArgb(37, 99, 235)))
            using (var ai = new SolidBrush(Accent))
            {
                float x = p.X + 10 * u, y = p.Y + 8 * u, lh = f.GetHeight(g);
                g.DrawString(L.T("Tu", "You"), fb, you, x, y); y += lh;
                g.DrawString(L.T("un poster con un tramonto sul mare", "a poster with a sunset at sea"), f, Brushes.Black, x, y); y += lh;
                g.DrawString(L.T("e una barca a vela, titolo ESTATE", "and a sailing boat, title SUMMER"), f, Brushes.Black, x, y); y += lh * 1.3f;
                g.DrawString(L.T("Assistente", "Assistant"), fb, ai, x, y); y += lh;
                g.DrawString(L.T("Fatto: cielo al tramonto, sole basso,", "Done: sunset sky, low sun,"), f, Brushes.Black, x, y); y += lh;
                g.DrawString(L.T("barca a sinistra e il titolo in alto.", "boat on the left and the title on top."), f, Brushes.Black, x, y); y += lh * 1.3f;
                g.DrawString(L.T("Tu", "You"), fb, you, x, y); y += lh;
                g.DrawString(L.T("sole più grande", "bigger sun"), f, Brushes.Black, x, y);
            }
        }

        void DrawEdit(Graphics g, Size sz, float u)
        {
            // foto con cornice bianca, titolo e freccia
            var frame = new RectangleF(40 * u, 16 * u, 260 * u, 176 * u);
            using (var sh = new SolidBrush(Color.FromArgb(45, 0, 0, 0))) g.FillRectangle(sh, frame.X + 4 * u, frame.Y + 4 * u, frame.Width, frame.Height);
            g.FillRectangle(Brushes.White, frame);
            var photo = new RectangleF(frame.X + 8 * u, frame.Y + 8 * u, frame.Width - 16 * u, frame.Height - 16 * u);
            Photo(g, photo);
            using (var band = new LinearGradientBrush(new RectangleF(photo.X, photo.Bottom - 40 * u, photo.Width, 40 * u), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(170, 0, 0, 0), 90f))
                g.FillRectangle(band, photo.X, photo.Bottom - 40 * u, photo.Width, 40 * u);
            using (var f = new Font("Segoe UI Semibold", 13f))
            using (var sfc = new StringFormat { Alignment = StringAlignment.Center })
                g.DrawString(L.T("Estate 2026", "Summer 2026"), f, Brushes.White, new RectangleF(photo.X, photo.Bottom - 30 * u, photo.Width, 26 * u), sfc);
            using (var p = new Pen(Color.FromArgb(255, 59, 48), 3f * u) { StartCap = LineCap.Round })
            {
                p.CustomEndCap = new AdjustableArrowCap(3.5f, 3.5f);
                var boat = new PointF(photo.X + photo.Width * 0.33f, photo.Y + photo.Height * 0.5f);
                g.DrawBezier(p, new PointF(photo.X + photo.Width * 0.08f, photo.Y + photo.Height * 0.12f), new PointF(photo.X + photo.Width * 0.1f, photo.Y + photo.Height * 0.35f),
                             new PointF(boat.X - 30 * u, boat.Y - 20 * u), new PointF(boat.X - 14 * u, boat.Y - 6 * u));
            }
            // menu del tasto destro
            string[] items = { L.T("Copia", "Copy"), L.T("Ruota a destra", "Rotate right"), L.T("Modifica con l'IA...", "Edit with AI..."), L.T("Salva come...", "Save as...") };
            using (var f = new Font("Segoe UI", 9f))
            using (var grey = new SolidBrush(Color.FromArgb(120, 120, 120)))
            {
                float lh = f.GetHeight(g) * 1.45f, w = 0;
                foreach (var it in items) w = Math.Max(w, g.MeasureString(it, f).Width);
                w += g.MeasureString("Ctrl+M", f).Width + 36 * u;
                float mx = Math.Min(318 * u, sz.Width - 16 * u - w);
                var m = new RectangleF(mx, 26 * u, w, items.Length * lh + 8 * u);
                Shadowed(g, m, u);
                float y = m.Y + 4 * u;
                for (int i = 0; i < items.Length; i++)
                {
                    if (i == 2) using (var hb = new SolidBrush(Color.FromArgb(237, 233, 254))) g.FillRectangle(hb, m.X + 2 * u, y, m.Width - 4 * u, lh);
                    g.DrawString(items[i], f, Brushes.Black, m.X + 12 * u, y + (lh - f.GetHeight(g)) / 2);
                    if (i == 2) { var ks = g.MeasureString("Ctrl+M", f); g.DrawString("Ctrl+M", f, grey, m.Right - ks.Width - 8 * u, y + (lh - f.GetHeight(g)) / 2); }
                    y += lh;
                }
                using (var fs = new Font("Segoe UI", 8f))
                using (var ok = new SolidBrush(Color.FromArgb(22, 130, 60)))
                {
                    g.DrawString(L.T("✓ tramonto.jpg resta com'è", "✓ sunset.jpg stays as it is"), fs, ok, m.X, m.Bottom + 12 * u);
                    g.DrawString(L.T("✓ salva tramonto (modificata).jpg", "✓ saves sunset (edited).jpg"), fs, ok, m.X, m.Bottom + 12 * u + fs.GetHeight(g) * 1.3f);
                }
            }
        }

        class DoubleBufferedPanel : Panel
        {
            public DoubleBufferedPanel() { DoubleBuffered = true; ResizeRedraw = true; }
        }
    }
}
