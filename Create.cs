// Pad Crea: un'immagine da zero, disegnata dall'assistente. L'utente scrive cosa vuole ("un tramonto sul mare in
// stile poster", "aggiungi una barca a vela a sinistra"), il modello risponde con un JSON di azioni che costruiscono
// la scena (Scene.cs): forme, tracciati, sfumature, testo. CorbolImg la disegna, la mostra e la rimanda all'assistente
// alla richiesta successiva, così l'immagine si costruisce un passo alla volta. Si salva in PNG/JPEG/WebP o SVG e si
// può aprire nella Griglia IA.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Corbol;

namespace CorbolImg
{
    // Tela del pad: l'immagine adattata alla finestra, su una scacchiera dove è trasparente
    class CreateCanvas : Control
    {
        public Bitmap Image;
        public string Message = "";

        public CreateCanvas() { DoubleBuffered = true; ResizeRedraw = true; }

        public Rectangle ImageRect()
        {
            if (Image == null) return Rectangle.Empty;
            int m = 16;
            var box = new Rectangle(m, m, Math.Max(1, Width - 2 * m), Math.Max(1, Height - 2 * m));
            double k = Math.Min((double)box.Width / Image.Width, (double)box.Height / Image.Height);
            int w = Math.Max(1, (int)(Image.Width * k)), h = Math.Max(1, (int)(Image.Height * k));
            return new Rectangle(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            if (Image != null)
            {
                var r = ImageRect();
                using (var shadow = new SolidBrush(Color.FromArgb(28, 0, 0, 0))) g.FillRectangle(shadow, r.X + 3, r.Y + 3, r.Width, r.Height);
                int sq = 10;
                using (var light = new SolidBrush(Color.White))
                using (var dark = new SolidBrush(Color.FromArgb(225, 225, 225)))
                {
                    g.FillRectangle(light, r);
                    var st = g.Save();
                    g.SetClip(r);
                    for (int y = r.Top; y < r.Bottom; y += sq)
                        for (int x = r.Left + (((y - r.Top) / sq) % 2) * sq; x < r.Right; x += sq * 2)
                            g.FillRectangle(dark, x, y, sq, sq);
                    g.Restore(st);
                }
                g.InterpolationMode = r.Width < Image.Width ? InterpolationMode.HighQualityBicubic : InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(Image, r);
                using (var p = new Pen(Color.FromArgb(200, 200, 200))) g.DrawRectangle(p, r.X - 1, r.Y - 1, r.Width + 1, r.Height + 1);
            }
            if (!string.IsNullOrEmpty(Message))
                TextRenderer.DrawText(g, Message, Font, ClientRectangle, ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }
    }

    // Dettatura vocale di Windows (Win+H) nella casella della richiesta: CorbolImg non tocca il microfono
    static class VoiceTyping
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, int flags, IntPtr extra);

        public static void Start(Control owner, TextBox input)
        {
            input.Focus();
            input.SelectionStart = input.TextLength;
            if (input.TextLength > 0 && !char.IsWhiteSpace(input.Text[input.TextLength - 1])) input.AppendText(" ");
            // Dopo che il fuoco è arrivato alla casella
            owner.BeginInvoke((Action)delegate
            {
                const byte LWin = 0x5B, H = 0x48;
                const int KeyUp = 2;
                keybd_event(LWin, 0, 0, IntPtr.Zero);
                keybd_event(H, 0, 0, IntPtr.Zero);
                keybd_event(H, 0, KeyUp, IntPtr.Zero);
                keybd_event(LWin, 0, KeyUp, IntPtr.Zero);
            });
        }
    }

    class CreateForm : Form
    {
        const string SystemPrompt =
@"You draw images from scratch in the Create pad of CorbolImg, a Windows image app. You cannot output pixels: you build a vector scene in JSON, which CorbolImg renders with GDI+ (antialiased) on the user's PC, shows to the user, and sends back to you as an image with the next request. Build the image step by step with the user.

The scene: a canvas (width x height pixels, origin top-left, y grows downwards) with a background and a list of items painted in order (later items are on top). Every item has a unique ""id"" (short descriptive English, like ""sky"", ""sun"", ""boat_hull"") so you can change it later, and optionally a ""group"" (like ""boat"") to move or change several items together.

Item types and their geometry (pixels):
  {""type"":""rect"",""x"":0,""y"":0,""width"":100,""height"":50,""r"":8}  r = corner radius
  {""type"":""ellipse"",""cx"":50,""cy"":50,""rx"":40,""ry"":20}   {""type"":""circle"",""cx"":50,""cy"":50,""r"":40}
  {""type"":""line"",""x1"":0,""y1"":0,""x2"":100,""y2"":100}
  {""type"":""polygon"",""points"":[[0,0],[100,0],[50,80]]}   {""type"":""polyline"",""points"":[...]} (open)
  {""type"":""path"",""d"":""M10 80 C 40 10, 65 10, 95 80 Z""}  SVG path data: M L H V C S Q T A Z, absolute and relative; the best choice for organic shapes (hills, waves, leaves, clouds, silhouettes)
  {""type"":""star"",""cx"":50,""cy"":50,""r"":40,""r2"":18,""points"":5}
  {""type"":""text"",""text"":""Hello"",""x"":960,""y"":540,""size"":96,""font"":""Segoe UI"",""bold"":true,""italic"":false,""align"":""middle"",""width"":800}  x,y = start of the baseline like SVG; align start/middle/end; width (optional) wraps lines; \n for new lines. Windows fonts: Segoe UI, Segoe UI Black, Segoe Script, Segoe Print, Arial, Arial Black, Georgia, Times New Roman, Bahnschrift, Impact, Consolas, Comic Sans MS, Gabriola
Style, for every type:
  ""fill"": color or gradient (default black for closed shapes; ""none"" for no fill)
  ""stroke"": color or gradient, ""stroke_width"": 2, ""dash"": [8,4] or ""dashed""/""dotted"", ""linecap"": round/butt/square, ""linejoin"": round/miter/bevel
  ""opacity"": 0..1   ""blur"": pixels (soft edges, glows, mist, light rays, soft shadows)   ""shadow"": {""dx"":6,""dy"":6,""blur"":12,""color"":""#00000066""}
  ""rotate"": degrees (around the item center, or ""origin"":[x,y])   ""scale"": 1.5 or [sx,sy]   ""flip"": ""h"" or ""v""   ""translate"": [dx,dy]
  ""fill_rule"": ""evenodd"" (holes in paths)   ""hidden"": true
Colors: ""#rrggbb"", ""#rrggbbaa"", ""rgb(…)"", ""rgba(…)"", ""hsl(…)"" or CSS names.
Gradients: {""type"":""linear"",""angle"":90,""stops"":[[0,""#ff7e5f""],[1,""#feb47b""]]} (angle in degrees over the item's box: 0 = left to right, 90 = top to bottom; or give x1,y1,x2,y2 in canvas pixels); {""type"":""radial"",""cx"":960,""cy"":400,""r"":300,""stops"":[[0,""#fff""],[1,""#fff0""]]} (center and radius in pixels, default the item's box). Outside the gradient the end colors continue.

Reply ONLY with one JSON object and nothing else:
{""say"": ""short message for the user, in the user's language"", ""actions"": [ ... ]}
The actions run in order:
{""do"":""canvas"",""width"":1920,""height"":1080,""background"":""#ffffff"",""title"":""Sunset at sea""}  any of these fields; size 16-6000 px; background color, gradient or ""none"" (transparent); title names the saved file. Changing the size does not move or scale the items.
{""do"":""add"",""items"":[{...},{...}]}  add items on top (or ""item"":{...}); ""below"":""id"" inserts them just under that item
{""do"":""set"",""id"":""sun"",""props"":{""fill"":""#ffcc00"",""r"":90}}  change properties (null removes a property); ""group"" or ""ids"":[...] instead of ""id"" changes several
{""do"":""replace"",""id"":""sun"",""item"":{...}}  replace an item completely, same place in the order
{""do"":""move"",""id"":""boat"",""dx"":-200,""dy"":0}  or ""group"":""boat"": moves by adding to ""translate""
{""do"":""remove"",""id"":""cloud2""}  or ""group"" / ""ids""
{""do"":""order"",""id"":""sun"",""to"":""front""}  front, back, forward, backward
{""do"":""scene"",""scene"":{""width"":1920,""height"":1080,""background"":...,""items"":[...]}}  replace the whole scene (for a fresh start)
{""do"":""clear""}  remove all items
{""do"":""undo""}  undo your previous answer (all its actions)
{""do"":""save"",""format"":""png""}  save in the user's Pictures folder; format png, jpg, webp or svg
{""do"":""grid""}  open the image in the AI grid of CorbolImg (to enhance or retouch details of the rendered pixels)
{""do"":""edit"",""id"":""photo"",""op"":""brightness"",""amount"":20}  add a retouch to a picture item (see below); same fields as one entry of ""edits""
{""do"":""crop"",""x"":100,""y"":50,""width"":1600,""height"":900}  cut the canvas to that rectangle (canvas pixels): every item is moved so the content stays in place

Pictures: {""type"":""image"",""src"":""C:\\path\\photo.jpg"",""x"":0,""y"":0,""width"":4000,""height"":3000,""r"":0,""edits"":[...]} draws a picture from a file on the user's PC, stretched to width x height (keep the proportions unless asked), clipped to rounded corners with r; stroke draws a frame; opacity, rotate, scale, translate, shadow work as for other items. ""src"" can only be a file already used in the scene (the user opened it): you cannot add other files. ""edits"" retouch its pixels in order, each {""op"":...,""amount"":...}:
  brightness, contrast, saturation: -100..100 (saturation -100 = black and white); temperature: -100..100 (> 0 warmer, < 0 cooler)
  auto_levels: no amount, fixes dull, hazy or color-tinted photos; grayscale, sepia: no amount
  sharpen, denoise: 1..100; blur: 1..100
  pixelate: 2..100 = number of blocks across the short side of the area (6-10 hides a face or a plate)
  rotate: only a small angle from -45 to 45 to straighten a tilted horizon (the edges are cropped); to turn the picture by 90 degrees use the item ""rotate"" and swap the canvas size
  flip: with ""dir"":""horizontal"" or ""vertical""
  ""area"":[x,y,w,h] (optional, not for rotate and flip): only that part of the picture, as fractions 0-1 of the picture, 0,0 = top-left
To change or remove retouches, set the whole ""edits"" list with set; undo also works.
Editing a photo: when the scene has a picture item with id ""photo"", the user opened that photo to edit it. Keep it and work around it: retouch it (edits), add titles, captions, labels, arrows, circles, highlights, frames, borders, stickers, watermarks or a logo on top, hide parts (pixelate, blur or cover with a shape), crop it (crop), or make room for borders and captions (canvas, then move the items). Use its real content: if you see the image, place things where they belong (a caption on an empty area, an arrow pointing at the right object). You cannot change what the photo shows (remove a person, replace the sky, change faces): say so briefly and offer what you can do.

How to draw well:
- Plan the composition first: background, then large shapes far away, then the subject, then details, light and text on top. Use groups for objects made of several items.
- Rich results need many items: layered paths with gradients for depth, soft blurred shapes for light, haze and shadows, highlights with low opacity. 20-150 items are normal for an illustration; keep each answer under about 150 items and continue in the next turn if needed, telling the user.
- Prefer smooth bezier paths (C, S, Q) to polygons for natural shapes. Keep coordinates inside the canvas unless something should be cut by the edge.
- For changes, use set/move/remove/add on existing ids instead of rebuilding everything; the current scene JSON is in the state.
- If you see the rendered image, check it critically against what the user asked and fix what looks wrong (proportions, overlaps, text overflowing).
- This is vector illustration: posters, logos, icons, banners, flat or layered illustrations, diagrams, cards, backgrounds, patterns, lettering. Photorealism is not possible: say so briefly and offer a stylized version.
- If the request is unclear, ask in ""say"" with no actions. Do not claim results: the app reports problems in the next message. If the user just chats, answer with no actions.";

        Scene scene = new Scene();
        Bitmap rendered;
        float scale = 1f;
        readonly List<string> undo = new List<string>(), redo = new List<string>();
        bool turnSaved;                 // la scena prima di questa risposta dell'assistente è già nella lista "annulla"
        int version, savedVersion = -1; // modifiche, per riusare l'ultimo PNG salvato
        string savedPng;
        // File che possono comparire negli elementi "image": solo quelli aperti dall'utente con Modifica con l'IA.
        // L'assistente non può far leggere a CorbolImg altri file del PC (finirebbero anche nell'anteprima che gli si manda).
        readonly HashSet<string> allowedSrc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string photoDir;                // cartella della foto aperta: lì si salvano le versioni modificate

        readonly ToolStrip bar = new ToolStrip();
        readonly ToolStripButton bNew = new ToolStripButton(), bUndo = new ToolStripButton(), bRedo = new ToolStripButton(), bSave = new ToolStripButton(), bGrid = new ToolStripButton();
        readonly ToolStripLabel lSize = new ToolStripLabel(), lX = new ToolStripLabel("×");
        readonly ToolStripDropDownButton bPresets = new ToolStripDropDownButton();
        readonly NumericUpDown nW = new NumericUpDown { Minimum = Scene.MinSide, Maximum = Scene.MaxSide, Width = 64 }, nH = new NumericUpDown { Minimum = Scene.MinSide, Maximum = Scene.MaxSide, Width = 64 };
        readonly CreateCanvas canvas = new CreateCanvas();
        readonly Panel side = new Panel();
        readonly Label lAi = new Label(), lProvider = new Label();
        readonly PictureBox webDot = new PictureBox { SizeMode = PictureBoxSizeMode.CenterImage, Visible = false, BackColor = Color.Transparent };
        readonly LinkLabel lnkSettings = new LinkLabel(), lnkHelp = new LinkLabel();
        readonly RichTextBox log = new RichTextBox();
        AiInputBar ask;                 // domanda e pulsanti dell'assistente, come in CorbolPrompt
        readonly ToolTip tips = new ToolTip();
        readonly StatusStrip status = new StatusStrip();
        readonly ToolStripStatusLabel sText = new ToolStripStatusLabel(), sInfo = new ToolStripStatusLabel(), sStop = new ToolStripStatusLabel();

        CancellationTokenSource cts;
        bool working, aiRunning, syncing;
        readonly List<AiMessage> history = new List<AiMessage>();
        readonly List<string> results = new List<string>();
        readonly Queue<object> queue = new Queue<object>();

        static readonly Color CUser = Color.FromArgb(30, 30, 30), CAi = Color.FromArgb(91, 33, 182), CAction = Color.FromArgb(110, 110, 110), CError = Color.FromArgb(185, 28, 28);

        // Ultima creazione, ripresa alla prossima apertura
        static string LastPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CorbolImg", "creazione.json"); } }

        static readonly int[][] Presets =
        {
            new[] { 1920, 1080 }, new[] { 1080, 1920 }, new[] { 1080, 1080 }, new[] { 1080, 1350 }, new[] { 1200, 630 },
            new[] { 1500, 500 }, new[] { 512, 512 }, new[] { 2480, 3508 }, new[] { 3508, 2480 }, new[] { 3840, 2160 }
        };

        public CreateForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9f);
            using (var g = CreateGraphics()) scale = g.DpiX / 96f;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(S(Settings.Get("createWidth", 1240)), S(Settings.Get("createHeight", 760)));
            MinimumSize = new Size(S(820), S(520));
            if (Settings.Get("createMaximized", false)) WindowState = FormWindowState.Maximized;
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildBar();
            BuildSide();
            status.BackColor = Color.White;
            sText.Spring = true; sText.TextAlign = ContentAlignment.MiddleLeft;
            sInfo.ForeColor = Color.DimGray;
            sStop.IsLink = true; sStop.Visible = false;
            sStop.Click += delegate { if (cts != null) cts.Cancel(); };
            status.Items.AddRange(new ToolStripItem[] { sText, sInfo, sStop });

            canvas.Dock = DockStyle.Fill;
            canvas.BackColor = Color.FromArgb(243, 243, 243);
            canvas.ForeColor = Color.FromArgb(110, 110, 110);
            Controls.Add(canvas);
            Controls.Add(side);
            Controls.Add(status);
            Controls.Add(bar);

            bool resumed = LoadLast();
            Render();
            ApplyTexts();
            if (resumed)
                Log(L.T("Ho ripreso l'ultima immagine a cui stavi lavorando. Per ricominciare da capo: Nuova.",
                        "I picked up the last image you were working on. To start over: New."), CAction);
            Welcome();

            FormClosing += (s, e) =>
            {
                if (cts != null) cts.Cancel();
                SaveLast();
                Settings.Set("createMaximized", WindowState == FormWindowState.Maximized);
                var b = WindowState == FormWindowState.Normal ? ClientSize : RestoreBounds.Size - (Size - ClientSize);
                Settings.Set("createWidth", (int)(b.Width / scale));
                Settings.Set("createHeight", (int)(b.Height / scale));
                Settings.Save();
            };
            FormClosed += delegate { if (rendered != null) rendered.Dispose(); rendered = null; };
            Shown += delegate { ask.Input.Focus(); };
        }

        int S(int v) { return (int)Math.Round(v * scale); }
        bool Busy { get { return working || aiRunning; } }

        // ===================== Interfaccia =====================

        void BuildBar()
        {
            bar.GripStyle = ToolStripGripStyle.Hidden;
            bar.Padding = new Padding(S(6), S(3), S(6), S(3));
            bar.RenderMode = ToolStripRenderMode.System;
            bar.BackColor = Color.White;
            var dark = Color.FromArgb(50, 50, 50);
            bNew.Image = Glyphs.Make(Glyphs.New, S(18), dark);
            bUndo.Image = Glyphs.Make(Glyphs.Undo, S(18), dark);
            bRedo.Image = Glyphs.Make(Glyphs.Redo, S(18), dark);
            bSave.Image = Glyphs.Make(Glyphs.SaveAs, S(18), dark);
            bGrid.Image = Glyphs.Make(Glyphs.Grid, S(18), dark);
            foreach (var b in new ToolStripItem[] { bNew, bUndo, bRedo, bSave, bGrid, bPresets })
            {
                b.ImageScaling = ToolStripItemImageScaling.None;
                b.Padding = new Padding(S(4), S(2), S(4), S(2));
            }
            bNew.DisplayStyle = bSave.DisplayStyle = bGrid.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            bUndo.DisplayStyle = bRedo.DisplayStyle = ToolStripItemDisplayStyle.Image;
            bPresets.DisplayStyle = ToolStripItemDisplayStyle.Text;
            bNew.Click += delegate { if (!Busy) NewScene(); };
            bUndo.Click += delegate { if (!Busy) Undo(); };
            bRedo.Click += delegate { if (!Busy) Redo(); };
            bSave.Click += delegate { if (!Busy) SaveDialog(); };
            bGrid.Click += delegate { if (!Busy) OpenInGrid(null); };
            nW.ValueChanged += delegate { if (!syncing) ResizeCanvas((int)nW.Value, scene.Height); };
            nH.ValueChanged += delegate { if (!syncing) ResizeCanvas(scene.Width, (int)nH.Value); };
            foreach (var p in Presets)
            {
                int w = p[0], h = p[1];
                var mi = new ToolStripMenuItem { Tag = p };
                mi.Click += delegate { if (!Busy) ResizeCanvas(w, h); };
                bPresets.DropDownItems.Add(mi);
            }
            Menus.Setup(bPresets);
            var hw = new ToolStripControlHost(nW) { Margin = new Padding(S(4), S(2), S(2), S(2)) };
            var hh = new ToolStripControlHost(nH) { Margin = new Padding(S(2), S(2), S(4), S(2)) };
            bSave.Alignment = bGrid.Alignment = ToolStripItemAlignment.Right;
            bar.Items.AddRange(new ToolStripItem[] { bNew, new ToolStripSeparator(), bUndo, bRedo, new ToolStripSeparator(), lSize, hw, lX, hh, bPresets, bGrid, bSave });
        }

        void BuildSide()
        {
            side.Dock = DockStyle.Right;
            side.Width = S(380);
            side.BackColor = Color.White;
            side.Padding = new Padding(S(14), S(10), S(12), S(10));
            side.Paint += (s, e) => { using (var p = new Pen(Color.FromArgb(225, 225, 225))) e.Graphics.DrawLine(p, 0, 0, 0, side.Height); };
            lAi.Font = new Font("Segoe UI Semibold", 11f);
            lProvider.ForeColor = Color.DimGray;
            lProvider.AutoEllipsis = true;
            foreach (var l in new[] { lnkSettings, lnkHelp })
            {
                l.LinkBehavior = LinkBehavior.HoverUnderline;
                l.LinkColor = l.ActiveLinkColor = Color.FromArgb(124, 58, 237);
                l.TextAlign = ContentAlignment.TopRight;
            }
            lnkSettings.LinkClicked += delegate { ShowAiSettings(); };
            lnkHelp.LinkClicked += delegate { ShowCommands(); };
            log.ReadOnly = true;
            log.BorderStyle = BorderStyle.None;
            log.BackColor = Color.FromArgb(248, 248, 248);
            log.Font = new Font("Segoe UI", 9f);
            log.DetectUrls = false;
            side.Controls.AddRange(new Control[] { lAi, webDot, lnkHelp, lnkSettings, lProvider, log });
            ask = new AiInputBar(side, S, tips);
            ask.SendClicked += SendOrStop;
            ask.NewChatClicked += NewChat;
            ask.RunningChanged += LayoutSide;
            webDot.BringToFront();
            side.Resize += delegate { LayoutSide(); };
        }

        void LayoutSide()
        {
            int x = side.Padding.Left, w = side.ClientSize.Width - side.Padding.Horizontal, y = side.Padding.Top;
            lAi.SetBounds(x, y, w - S(180), S(24));
            webDot.SetBounds(x + TextRenderer.MeasureText(lAi.Text, lAi.Font).Width, y, S(14), S(24));
            lnkHelp.SetBounds(x + w - S(180), y + S(4), S(90), S(18));
            lnkSettings.SetBounds(x + w - S(90), y + S(4), S(90), S(18));
            y += S(24);
            lProvider.SetBounds(x, y, w, S(18)); y += S(24);
            int bottom = side.ClientSize.Height - side.Padding.Bottom;
            int top = ask.Layout(x, w, bottom);
            log.SetBounds(x, y, w, Math.Max(S(40), top - S(6) - y));
        }

        public void ApplyTexts()
        {
            Text = L.T("Crea con l'IA", "Create with AI") + (scene.Title.Length > 0 ? " - " + scene.Title : "") + " - CorbolImg";
            bNew.Text = L.T("Nuova", "New");
            bNew.ToolTipText = L.T("Ricomincia con una tela vuota (si può annullare)", "Start over with an empty canvas (can be undone)");
            bUndo.ToolTipText = L.T("Annulla (Ctrl+Z)", "Undo (Ctrl+Z)");
            bRedo.ToolTipText = L.T("Ripeti (Ctrl+Y)", "Redo (Ctrl+Y)");
            lSize.Text = L.T("Tela", "Canvas");
            bPresets.Text = L.T("Formati", "Sizes");
            string[] names =
            {
                L.T("Orizzontale Full HD", "Landscape Full HD"), L.T("Verticale (storie, telefono)", "Portrait (stories, phone)"), L.T("Quadrato (post)", "Square (post)"),
                L.T("Post verticale 4:5", "Portrait post 4:5"), L.T("Anteprima link / Facebook", "Link preview / Facebook"), L.T("Copertina X/Twitter", "X/Twitter header"),
                L.T("Icona", "Icon"), L.T("A4 verticale a 300 dpi", "A4 portrait at 300 dpi"), L.T("A4 orizzontale a 300 dpi", "A4 landscape at 300 dpi"), "4K UHD"
            };
            for (int i = 0; i < bPresets.DropDownItems.Count; i++)
            {
                var p = (int[])bPresets.DropDownItems[i].Tag;
                bPresets.DropDownItems[i].Text = names[i] + "  ·  " + p[0] + "×" + p[1];
            }
            bSave.Text = L.T("Salva...", "Save...");
            bSave.ToolTipText = L.T("Salva in PNG, JPEG, WebP o SVG (Ctrl+S)", "Save as PNG, JPEG, WebP or SVG (Ctrl+S)");
            bGrid.Text = L.T("Griglia IA", "AI grid");
            bGrid.ToolTipText = L.T("Salva l'immagine e aprila nella Griglia IA, per migliorare o ritoccare i dettagli", "Save the image and open it in the AI grid, to enhance or retouch details");
            lAi.Text = L.T("Assistente", "Assistant");
            lnkSettings.Text = L.T("Impostazioni", "Settings");
            lnkHelp.Text = L.T("Comandi", "Commands");
            tips.SetToolTip(lnkHelp, L.T("Cosa puoi chiedere all'assistente", "What you can ask the assistant"));
            ask.ApplyTexts();
            sStop.Text = L.T("Annulla", "Cancel");
            UpdateUi();
        }

        void UpdateUi()
        {
            syncing = true;
            nW.Value = scene.Width; nH.Value = scene.Height;
            syncing = false;
            bNew.Enabled = bUndo.Enabled = bRedo.Enabled = bSave.Enabled = bGrid.Enabled = nW.Enabled = nH.Enabled = bPresets.Enabled = !Busy;
            bUndo.Enabled &= undo.Count > 0;
            bRedo.Enabled &= redo.Count > 0;
            lProvider.Text = AiSettings.Describe();
            bool web = AiSettings.WebActive;
            if (web && webDot.Image == null) webDot.Image = AiWeb.Dot(S(10));
            webDot.Visible = web;
            webDot.Left = lAi.Left + TextRenderer.MeasureText(lAi.Text, lAi.Font).Width;
            tips.SetToolTip(webDot, web ? AiWeb.Tip : "");
            tips.SetToolTip(lProvider, web ? AiWeb.Tip : "");
            sInfo.Text = scene.Width + "×" + scene.Height + "  ·  " + L.F("elementi: {0}", "items: {0}", scene.Items.Count);
            sStop.Visible = cts != null && aiRunning;
        }

        void SetStatus(string text)
        {
            sText.Text = text ?? "";
            sStop.Visible = cts != null && aiRunning;
        }

        void Log(string text, Color color, bool bold = false)
        {
            log.SelectionStart = log.TextLength;
            log.SelectionLength = 0;
            log.SelectionColor = color;
            log.SelectionFont = new Font(log.Font, bold ? FontStyle.Bold : FontStyle.Regular);
            log.AppendText((log.TextLength > 0 ? "\n" : "") + text);
            log.SelectionStart = log.TextLength;
            log.ScrollToCaret();
        }

        void ShowCommands()
        {
            int start = log.TextLength;
            Log(L.T("Cosa puoi chiedere", "What you can ask"), CAi, true);
            Log(L.T("Scrivi o detta con parole tue. L'assistente disegna con forme, curve, sfumature, ombre e testo: va benissimo per poster, loghi, icone, biglietti, copertine, sfondi, illustrazioni in stile piatto o a strati. Le foto realistiche invece non si possono fare.",
                    "Type or dictate in your own words. The assistant draws with shapes, curves, gradients, shadows and text: great for posters, logos, icons, cards, covers, backgrounds, flat or layered illustrations. Realistic photos are not possible."), CAction);
            Log(L.T("Per cominciare", "To start"), CUser, true);
            Log(L.T("• «un poster verticale con una montagna al tramonto, stile minimal»\n" +
                    "• «il logo di una gelateria che si chiama Polo Nord, blu e bianco»\n" +
                    "• «un biglietto di auguri quadrato con la scritta Buon Natale e dei fiocchi di neve»\n" +
                    "• «una copertina per YouTube 1280×720 con il titolo Ricette veloci»",
                    "• \"a portrait poster with a mountain at sunset, minimal style\"\n" +
                    "• \"a logo for an ice cream shop called North Pole, blue and white\"\n" +
                    "• \"a square greeting card that says Merry Christmas with snowflakes\"\n" +
                    "• \"a YouTube thumbnail 1280×720 with the title Quick recipes\""), CUser);
            Log(L.T("Per correggere", "To fix it"), CUser, true);
            Log(L.T("• «sole più grande e più in basso», «sposta la barca a sinistra», «togli le nuvole»\n" +
                    "• «colori più caldi», «sfondo sfumato dal blu al viola», «aggiungi un'ombra al testo»\n" +
                    "• «testo più grande, in grassetto, font Georgia», «annulla l'ultima modifica»",
                    "• \"bigger and lower sun\", \"move the boat to the left\", \"remove the clouds\"\n" +
                    "• \"warmer colors\", \"background fading from blue to purple\", \"add a shadow to the text\"\n" +
                    "• \"bigger bold text, Georgia font\", \"undo the last change\""), CUser);
            Log(L.T("Per modificare una foto", "To edit a photo"), CUser, true);
            Log(L.T("• Nel visualizzatore: tasto destro → Modifica con l'IA (Ctrl+M), o la freccia accanto a Crea\n" +
                    "• «aggiungi il titolo Estate 2026 in basso», «una freccia rossa sul campanile», «una cornice bianca con l'ombra»\n" +
                    "• «schiarisci», «livelli automatici», «più nitida», «bianco e nero», «copri la targa», «ritaglia quadrato»\n" +
                    "• L'originale non viene toccato: la copia si salva accanto. Togliere persone o cambiare il cielo non si può.",
                    "• In the viewer: right-click → Edit with AI (Ctrl+M), or the arrow next to Create\n" +
                    "• \"add the title Summer 2026 at the bottom\", \"a red arrow on the bell tower\", \"a white frame with a shadow\"\n" +
                    "• \"brighten\", \"auto levels\", \"sharper\", \"black and white\", \"hide the plate\", \"crop it square\"\n" +
                    "• The original is not touched: the copy is saved next to it. Removing people or changing the sky is not possible."), CUser);
            Log(L.T("Alla fine", "When you are done"), CUser, true);
            Log(L.T("• «salva in PNG» (nella cartella Immagini), «salva in SVG» (vettoriale, si ingrandisce senza perdere qualità)\n" +
                    "• «aprila nella Griglia IA»: per migliorare o ritoccare i dettagli\n" +
                    "• Dimensioni della tela: Tela e Formati, nella barra in alto. Annulla e Ripeti: Ctrl+Z e Ctrl+Y.",
                    "• \"save as PNG\" (in the Pictures folder), \"save as SVG\" (vector, scales up without losing quality)\n" +
                    "• \"open it in the AI grid\": to enhance or retouch details\n" +
                    "• Canvas size: Canvas and Sizes, in the top bar. Undo and Redo: Ctrl+Z and Ctrl+Y."), CUser);
            log.SelectionStart = Math.Min(start + 1, log.TextLength);
            log.SelectionLength = 0;
            log.ScrollToCaret();
        }

        void ShowAiSettings()
        {
            using (var f = new AiSettingsForm()) f.ShowDialog(this);
            UpdateUi();
        }

        // ===================== Scena =====================

        List<string> lastProblems = new List<string>();

        void Render()
        {
            var problems = new List<string>();
            Bitmap b = null;
            try { b = SceneRenderer.Render(scene, problems); }
            catch (Exception ex) { problems.Add("render failed: " + ex.Message); }
            if (b != null)
            {
                var old = rendered;
                rendered = b;
                canvas.Image = b;
                if (old != null) old.Dispose();
            }
            lastProblems = problems;
            canvas.Invalidate();
            Text = L.T("Crea con l'IA", "Create with AI") + (scene.Title.Length > 0 ? " - " + scene.Title : "") + " - CorbolImg";
            UpdateUi();
        }

        // Prima di una modifica: la scena attuale va nella lista "annulla" (una volta per risposta dell'assistente)
        void Checkpoint(bool fromAi)
        {
            if (fromAi && turnSaved) return;
            if (fromAi) turnSaved = true;
            undo.Add(scene.ToJson());
            if (undo.Count > 60) undo.RemoveAt(0);
            redo.Clear();
            version++;
        }

        void Undo()
        {
            if (undo.Count == 0) return;
            redo.Add(scene.ToJson());
            scene = Scene.FromJson(undo[undo.Count - 1]) ?? new Scene();
            undo.RemoveAt(undo.Count - 1);
            version++;
            results.Add("the user pressed Undo");
            Render();
        }

        void Redo()
        {
            if (redo.Count == 0) return;
            undo.Add(scene.ToJson());
            scene = Scene.FromJson(redo[redo.Count - 1]) ?? new Scene();
            redo.RemoveAt(redo.Count - 1);
            version++;
            results.Add("the user pressed Redo");
            Render();
        }

        // Nuova chat: l'assistente dimentica la conversazione, l'immagine resta
        void NewChat()
        {
            if (aiRunning && cts != null) cts.Cancel();
            history.Clear();
            log.Clear();
            Welcome();
            ask.Input.Focus();
        }

        void Welcome()
        {
            Log(L.T("Descrivi l'immagine che vuoi, per esempio: «un poster con un tramonto sul mare e una barca a vela», «il logo di una pasticceria, rosa e oro», «un biglietto di auguri con la scritta Buon compleanno Anna». Poi correggi a parole: «sole più grande», «sposta la barca a sinistra», «testo in corsivo». Tutti i comandi: Comandi, qui sopra, oppure scrivi ?.",
                    "Describe the image you want, for example: \"a poster with a sunset at sea and a sailing boat\", \"a logo for a pastry shop, pink and gold\", \"a greeting card that says Happy birthday Anna\". Then fix it in words: \"bigger sun\", \"move the boat to the left\", \"italic text\". All the commands: Commands, above, or type ?."), CAction);
            Log(L.T("Oppure modifica una foto: aprila nel visualizzatore e scegli Modifica con l'IA dal tasto destro (Ctrl+M). Titoli, frecce, cornici, ritocchi e ritaglio, senza toccare l'originale.",
                    "Or edit a photo: open it in the viewer and choose Edit with AI from the right-click menu (Ctrl+M). Titles, arrows, frames, retouching and cropping, without touching the original."), CAction);
        }

        void NewScene()
        {
            if (scene.Items.Count > 0 || scene.Title.Length > 0) Checkpoint(false);
            int w = scene.Width, h = scene.Height;
            scene = new Scene { Width = w, Height = h };
            history.Clear();
            results.Clear();
            Render();
            Log("— " + L.T("Nuova immagine", "New image") + " —", CAction, true);
        }

        void ResizeCanvas(int w, int h)
        {
            w = Scene.Clamp(w); h = Scene.Clamp(h);
            if (w == scene.Width && h == scene.Height) { UpdateUi(); return; }
            Checkpoint(false);
            scene.Width = w; scene.Height = h;
            results.Add("the user changed the canvas size to " + w + "x" + h + " (items were not moved)");
            Render();
        }

        bool LoadLast()
        {
            try
            {
                if (!File.Exists(LastPath)) return false;
                var s = Scene.FromJson(File.ReadAllText(LastPath, Encoding.UTF8));
                if (s == null || s.Items.Count == 0) return false;
                scene = s;
                // le foto della creazione ripresa restano utilizzabili
                foreach (var it in scene.Items.Where(i => SceneRenderer.TypeOf(i) == "image"))
                {
                    string src = AiJson.Str(it, "src") ?? "";
                    allowedSrc.Add(src);
                    if (AiJson.Str(it, "id") == "photo") { try { photoDir = Path.GetDirectoryName(src); } catch { } }
                }
                return true;
            }
            catch { return false; }
        }

        void SaveLast()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LastPath));
                File.WriteAllText(LastPath, scene.ToJson(), new UTF8Encoding(false));
            }
            catch { }
        }

        // Modifica con l'IA: la foto aperta nel visualizzatore (con la rotazione non ancora salvata) diventa l'elemento "photo"
        // di una scena nuova, grande come la foto; l'assistente ci lavora sopra e intorno
        public void EditImage(string path, int quarterTurns)
        {
            if (Busy) { Activate(); return; }
            string err;
            var size = SceneImages.NaturalSize(path, quarterTurns, out err);
            if (size.IsEmpty)
            {
                MessageBox.Show(this, L.F("Impossibile aprire {0}\n{1}", "Cannot open {0}\n{1}", Path.GetFileName(path), err), "CorbolImg", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // una creazione non salvata non si perde senza chiedere (alla chiusura resterebbe solo la foto)
            if (scene.Items.Count > 0 && savedVersion != version && !(scene.Items.Count == 1 && scene.ById("photo") != null))
            {
                Activate();
                if (MessageBox.Show(this, L.T("Nel pad Crea c'è un'immagine non salvata. Vuoi metterla da parte e modificare la foto?\n\nSe cambi idea, Annulla (Ctrl+Z) la riporta finché il pad resta aperto.",
                                              "The Create pad has an unsaved image. Put it aside and edit the photo?\n\nIf you change your mind, Undo (Ctrl+Z) brings it back while the pad stays open."),
                                    "CorbolImg", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            }
            if (scene.Items.Count > 0 || scene.Title.Length > 0) Checkpoint(false);
            // tela al massimo di 6000 px per lato: le foto più grandi si riducono
            double k = Math.Min(1.0, (double)Scene.MaxSide / Math.Max(size.Width, size.Height));
            int w = Scene.Clamp((int)Math.Round(size.Width * k)), h = Scene.Clamp((int)Math.Round(size.Height * k));
            allowedSrc.Add(path);
            try { photoDir = Path.GetDirectoryName(path); } catch { photoDir = null; }
            scene = new Scene
            {
                Width = w, Height = h, Background = "none",
                Title = Path.GetFileNameWithoutExtension(path) + " " + L.T("(modificata)", "(edited)")
            };
            var photo = new Dictionary<string, object> { { "id", "photo" }, { "type", "image" }, { "src", path }, { "x", 0 }, { "y", 0 }, { "width", w }, { "height", h } };
            if (((quarterTurns % 4) + 4) % 4 != 0) photo["quarter_turns"] = ((quarterTurns % 4) + 4) % 4;
            scene.Items.Add(photo);
            history.Clear();
            results.Clear();
            Render();
            log.Clear();
            Log(L.F("Modifica di {0}", "Editing {0}", Path.GetFileName(path)) + (k < 1 ? "  ·  " + L.F("ridotta a {0}×{1}", "reduced to {0}×{1}", w, h) : ""), CUser, true);
            Log(L.T("Dimmi cosa cambiare, per esempio: «aggiungi il titolo Estate 2026 in basso», «schiarisci e rendi i colori più caldi», «una cornice bianca con l'ombra», «una freccia rossa sul campanile», «copri la targa», «ritaglia quadrato». L'originale non viene toccato: si salva una copia accanto (Salva o «salvala»).",
                    "Tell me what to change, for example: \"add the title Summer 2026 at the bottom\", \"brighten it and make the colors warmer\", \"a white frame with a shadow\", \"a red arrow on the bell tower\", \"hide the plate\", \"crop it square\". The original is not touched: a copy is saved next to it (Save or \"save it\")."), CAction);
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            ask.Input.Focus();
        }

        // Elemento "image" con un file che l'utente non ha aperto: non si accetta
        bool BadImage(Dictionary<string, object> it)
        {
            return SceneRenderer.TypeOf(it) == "image" && !allowedSrc.Contains(AiJson.Str(it, "src") ?? "");
        }

        static Dictionary<string, object> AsItem(object o)
        {
            var d = o as Dictionary<string, object>;
            if (d == null) return null;
            // copia, così la scena non condivide oggetti con il messaggio dell'assistente
            return AiJson.Parse(AiJson.Json.Serialize(d)) as Dictionary<string, object>;
        }

        // ===================== Salvataggio =====================

        string BaseName
        {
            get
            {
                string n = scene.Title.Trim();
                if (n.Length == 0) n = L.T("Creazione", "Creation") + " " + DateTime.Now.ToString("yyyy-MM-dd HH.mm", CultureInfo.InvariantCulture);
                foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, ' ');
                n = n.Trim().TrimEnd('.');
                return n.Length > 80 ? n.Substring(0, 80) : n;
            }
        }

        static string PicturesDir { get { return Environment.GetFolderPath(Environment.SpecialFolder.MyPictures); } }

        // Con una foto aperta (Modifica con l'IA) si salva accanto a lei, se la cartella è scrivibile; se era un'immagine
        // incollata dagli appunti, nella cartella Immagini. null = nessuna foto: cartella scelta dall'utente o Immagini
        string SaveDir
        {
            get
            {
                if (string.IsNullOrEmpty(photoDir) || scene.ById("photo") == null) return null;
                var photo = AiJson.Str(scene.ById("photo"), "src") ?? "";
                string dir = ClipboardImages.SaveDir(photo);
                try
                {
                    string t = Path.Combine(dir, ".corbolimg-" + Guid.NewGuid().ToString("N").Substring(0, 6));
                    File.WriteAllText(t, "");
                    File.Delete(t);
                    return dir;
                }
                catch { return PicturesDir; }
            }
        }

        class SaveKind { public string Id, Name, Ext; public OutputFormat Format; }

        static List<SaveKind> Kinds()
        {
            var l = new List<SaveKind>();
            foreach (var o in Imaging.Outputs().Where(o => o.Id == "png" || o.Id == "jpg" || o.Id == "webp"))
                l.Add(new SaveKind { Id = o.Id, Name = o.Name, Ext = o.Ext, Format = o });
            l.Add(new SaveKind { Id = "svg", Name = L.T("SVG (vettoriale)", "SVG (vector)"), Ext = ".svg" });
            return l;
        }

        void SaveDialog()
        {
            var kinds = Kinds();
            using (var d = new SaveFileDialog
            {
                Title = L.T("Salva immagine", "Save image"),
                Filter = string.Join("|", kinds.Select(k => k.Name + " (*" + k.Ext + ")|*" + k.Ext)),
                AddExtension = true,
                OverwritePrompt = true,
                InitialDirectory = SaveDir ?? Settings.Get("createDir", PicturesDir),
                FileName = BaseName,
            })
            {
                int fi = kinds.FindIndex(k => k.Id == Settings.Get("createFormat", "png"));
                d.FilterIndex = (fi >= 0 ? fi : 0) + 1;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string ext = Path.GetExtension(d.FileName).ToLowerInvariant();
                if (ext == ".jpeg") ext = ".jpg";
                var k2 = kinds.FirstOrDefault(k => k.Ext == ext) ?? kinds[Math.Max(0, Math.Min(kinds.Count - 1, d.FilterIndex - 1))];
                Settings.Set("createFormat", k2.Id);
                if (SaveDir == null) Settings.Set("createDir", Path.GetDirectoryName(d.FileName));
                Settings.Save();
                Save(d.FileName, k2, null);
            }
        }

        // Salvataggio automatico (dall'assistente o per la Griglia IA) nella cartella Immagini, senza sovrascrivere
        void SaveAuto(string format, Action<string> done)
        {
            var kinds = Kinds();
            string id = (format ?? "png").Trim().ToLowerInvariant().TrimStart('.').Replace("jpeg", "jpg");
            var k = kinds.FirstOrDefault(x => x.Id == id) ?? kinds[0];
            string dir = SaveDir ?? PicturesDir;
            string dest = Path.Combine(dir, BaseName + k.Ext);
            for (int i = 2; File.Exists(dest); i++) dest = Path.Combine(dir, BaseName + " (" + i + ")" + k.Ext);
            Save(dest, k, done);
        }

        void Save(string dest, SaveKind k, Action<string> done)
        {
            int quality = Settings.Get("quality", 90);
            string svg = k.Id == "svg" ? SceneRenderer.ToSvg(scene) : null;
            Bitmap bmp = null;
            if (svg == null)
            {
                bmp = new Bitmap(rendered.Width, rendered.Height, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    // JPEG non ha trasparenza: sotto ci va il bianco
                    g.Clear(k.Format.Alpha ? Color.Transparent : Color.White);
                    g.DrawImageUnscaled(rendered, 0, 0);
                }
            }
            int ver = version;
            working = true;
            SetStatus(L.T("Salvataggio...", "Saving..."));
            UpdateUi();
            Program.RunSta(delegate
            {
                string err = null;
                try
                {
                    if (svg != null) File.WriteAllText(dest, svg, new UTF8Encoding(false));
                    else using (bmp) Imaging.Save(Imaging.FromGdi(bmp, 96, 96), dest, k.Format, quality);
                }
                catch (Exception ex) { err = ConverterForm.ShortError(ex); }
                Ui(delegate
                {
                    working = false;
                    UpdateUi();
                    if (err == null)
                    {
                        long len = 0;
                        try { len = new FileInfo(dest).Length; } catch { }
                        SetStatus(L.F("Salvato: {0} ({1})", "Saved: {0} ({1})", dest, Util.FormatBytes(len)));
                        results.Add("saved: " + Path.GetFileName(dest));
                        Log("▸ " + L.F("Salvato: {0}", "Saved: {0}", dest), CAction);
                        if (k.Id == "png") { savedPng = dest; savedVersion = ver; }
                    }
                    else
                    {
                        SetStatus("");
                        results.Add("save failed: " + err);
                        if (aiRunning) Log(L.T("Salvataggio non riuscito:", "Saving failed:") + " " + err, CError);
                        else MessageBox.Show(this, L.T("Salvataggio non riuscito:", "Saving failed:") + "\n" + err, "CorbolImg", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    if (done != null) done(err == null ? dest : null);
                });
            });
        }

        // La Griglia IA lavora su un file: si salva un PNG (o si riusa l'ultimo, se nel frattempo non è cambiato nulla)
        void OpenInGrid(Action<bool> done)
        {
            Action<string> open = path =>
            {
                if (path != null)
                {
                    Program.OpenGrid(path, 0);
                    results.Add("opened in the AI grid: " + Path.GetFileName(path));
                }
                if (done != null) done(path != null);
            };
            if (savedPng != null && savedVersion == version && File.Exists(savedPng)) open(savedPng);
            else SaveAuto("png", open);
        }

        void Ui(Action a)
        {
            try { if (!IsDisposed) BeginInvoke(a); } catch { }
        }

        // ===================== Assistente =====================

        void SendOrStop()
        {
            if (aiRunning) { if (cts != null) cts.Cancel(); return; }
            if (Busy) return;
            string text = ask.Input.Text.Trim();
            if (text.Length == 0) return;
            string word = text.ToLowerInvariant().TrimEnd('.', '!', '?');
            if (word.Length == 0 || new[] { "aiuto", "comandi", "help", "commands" }.Contains(word))
            {
                ask.Input.Clear();
                ShowCommands();
                return;
            }
            string missing;
            var provider = AiSettings.Create(out missing);
            if (provider == null)
            {
                MessageBox.Show(this, missing, "CorbolImg", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ShowAiSettings();
                return;
            }
            ask.Remember(text);
            ask.Input.Clear();
            Log(text, CUser, true);

            byte[] jpeg = null;
            if (AiSettings.SendImage && scene.Items.Count > 0) { try { jpeg = Jpeg(1280); } catch { } }
            var req = new AiRequest { System = SystemPrompt };
            req.Messages.AddRange(history);
            var msg = new AiMessage("user", State(text, jpeg != null), jpeg);
            req.Messages.Add(msg);

            cts = new CancellationTokenSource();
            var token = cts.Token;
            aiRunning = true;
            turnSaved = false;
            SetStatus(L.F("{0} sta disegnando...", "{0} is drawing...", AiCore.DisplayName(provider)));
            ask.SetRunning(true, AiCore.DisplayName(provider));
            var cc = AiCore.Unwrap(provider) as ClaudeCodeEngine;   // il motore vero, dentro l'anonimizzazione
            if (cc != null && cc.Web)
                cc.ToolUse = use => { string note = AiWeb.Note(use); Ui(delegate { if (aiRunning) Log(note, CAction); }); };
            UpdateUi();
            ThreadPool.QueueUserWorkItem(delegate
            {
                var res = provider.Run(req, null, token);
                Ui(delegate { OnAnswer(msg, res); });
            });
        }

        // Immagine attuale ridotta, su fondo bianco, per l'assistente
        byte[] Jpeg(int maxSide)
        {
            double k = Math.Min(1.0, (double)maxSide / Math.Max(rendered.Width, rendered.Height));
            int w = Math.Max(1, (int)(rendered.Width * k)), h = Math.Max(1, (int)(rendered.Height * k));
            using (var b = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(b))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(rendered, 0, 0, w, h);
                }
                var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                using (var ep = new EncoderParameters(1))
                using (var ms = new MemoryStream())
                {
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);
                    b.Save(ms, codec, ep);
                    return ms.ToArray();
                }
            }
        }

        string State(string request, bool image)
        {
            var st = new Dictionary<string, object>
            {
                { "scene", scene.ToDict() },
                { "image_attached", image },
                { "user_language", L.Code }
            };
            if (image && (rendered.Width > 1280 || rendered.Height > 1280)) st["image_note"] = "the attached image is scaled down; coordinates are in canvas pixels";
            var all = results.Concat(lastProblems.Select(p => "drawing problem: " + p)).Distinct().ToArray();
            if (all.Length > 0) st["results_of_previous_actions"] = all;
            results.Clear();
            return "State:\n" + AiJson.Json.Serialize(st) + "\n\nUser request:\n" + request;
        }

        void OnAnswer(AiMessage msg, AiResult res)
        {
            if (res.Cancelled) { EndAi(L.T("Interrotto.", "Stopped.")); return; }
            if (!res.Ok) { Log(res.Error, CError); EndAi(""); return; }
            ask.Acting();
            // nella cronologia la scena non serve (è già nello stato più recente): si tiene solo la richiesta
            string req = msg.Text;
            int ur = req.IndexOf("\n\nUser request:\n", StringComparison.Ordinal);
            history.Add(new AiMessage("user", ur >= 0 ? "(scene state omitted)" + req.Substring(ur) : req));
            history.Add(new AiMessage("assistant", res.Text));
            while (history.Count > 16) history.RemoveRange(0, 2);

            var o = AiJson.ExtractObject(res.Text);
            if (o == null) { Log(res.Text.Trim(), CAi); EndAi(""); return; }
            string say = AiJson.Str(o, "say");
            if (!string.IsNullOrEmpty(say)) Log(say, CAi);
            queue.Clear();
            var acts = AiJson.Get(o, "actions") as IList;
            if (acts != null) foreach (var a in acts) queue.Enqueue(a);
            RunNext();
        }

        void EndAi(string statusText)
        {
            aiRunning = false;
            ask.SetRunning(false, null);
            queue.Clear();
            bool changed = turnSaved;
            turnSaved = false;
            if (changed)
            {
                Render();
                if (lastProblems.Count > 0)
                    Log(L.F("Elementi non disegnati: {0}. Li segnalo all'assistente alla prossima richiesta.", "Items not drawn: {0}. I will tell the assistant with the next request.", lastProblems.Count), CError);
                SaveLast();
            }
            SetStatus(statusText);
            UpdateUi();
            ask.Input.Focus();
        }

        // Elementi nuovi: id unico, controllo del tipo
        List<Dictionary<string, object>> NewItems(object a)
        {
            var list = new List<Dictionary<string, object>>();
            var many = AiJson.Get(a, "items") as IList;
            var src = many != null ? many.Cast<object>() : new[] { AiJson.Get(a, "item") }.Where(x => x != null);
            foreach (var x in src)
            {
                var it = AsItem(x);
                if (it == null) continue;
                if (BadImage(it)) { results.Add("item \"" + AiJson.Str(it, "id") + "\" not added: image src must be a file already in the scene (only files the user opened)"); continue; }
                string id = AiJson.Str(it, "id");
                if (string.IsNullOrEmpty(id) || scene.ById(id) != null || list.Any(l => AiJson.Str(l, "id") == id))
                {
                    string nid = scene.NewId(string.IsNullOrEmpty(id) ? SceneRenderer.TypeOf(it) : id + "_");
                    while (list.Any(l => AiJson.Str(l, "id") == nid)) nid += "x";
                    if (!string.IsNullOrEmpty(id)) results.Add("id \"" + id + "\" already used: the new item is \"" + nid + "\"");
                    it["id"] = nid;
                }
                list.Add(it);
            }
            return list;
        }

        void RunNext()
        {
            while (aiRunning)
            {
                if (cts.IsCancellationRequested) { EndAi(L.T("Interrotto.", "Stopped.")); return; }
                if (queue.Count == 0) { EndAi(""); return; }
                var a = queue.Dequeue();
                string what = (AiJson.Str(a, "do") ?? "").ToLowerInvariant();
                try
                {
                    switch (what)
                    {
                        case "canvas":
                            {
                                Checkpoint(true);
                                if (AiJson.Get(a, "width") != null) scene.Width = Scene.Clamp(SceneVal.Int(a, "width", scene.Width));
                                if (AiJson.Get(a, "height") != null) scene.Height = Scene.Clamp(SceneVal.Int(a, "height", scene.Height));
                                var d = a as IDictionary<string, object>;
                                object bg;
                                if (d != null && d.TryGetValue("background", out bg)) scene.Background = bg ?? "none";
                                if (AiJson.Get(a, "title") != null) scene.Title = AiJson.Str(a, "title");
                                Log("▸ " + L.F("Tela {0}×{1}", "Canvas {0}×{1}", scene.Width, scene.Height), CAction);
                                break;
                            }
                        case "add":
                            {
                                var items = NewItems(a);
                                if (items.Count == 0) { results.Add("add: no items"); break; }
                                if (scene.Items.Count + items.Count > Scene.MaxItems) { results.Add("add: too many items (max " + Scene.MaxItems + ")"); break; }
                                Checkpoint(true);
                                var below = scene.ById(AiJson.Str(a, "below"));
                                int at = below != null ? scene.Items.IndexOf(below) : scene.Items.Count;
                                scene.Items.InsertRange(at, items);
                                Log("▸ " + L.F("Elementi aggiunti: {0}", "Items added: {0}", items.Count), CAction);
                                break;
                            }
                        case "set":
                        case "update":
                            {
                                var sel = scene.Select(a);
                                var props = AiJson.Get(a, "props") as IDictionary<string, object> ?? AiJson.Get(a, "set") as IDictionary<string, object>;
                                if (sel.Count == 0 || props == null) { results.Add("set: " + (sel.Count == 0 ? "no item with that id/group" : "missing props")); break; }
                                // un elemento non può diventare una foto presa da un file che l'utente non ha aperto
                                if (sel.Any(it => BadImage(new Dictionary<string, object>
                                    {
                                        { "type", props.ContainsKey("type") ? props["type"] : AiJson.Get(it, "type") },
                                        { "src", props.ContainsKey("src") ? props["src"] : AiJson.Get(it, "src") }
                                    })))
                                { results.Add("set: image src must be a file already in the scene (only files the user opened)"); break; }
                                Checkpoint(true);
                                foreach (var it in sel)
                                    foreach (var kv in props)
                                    {
                                        if (kv.Key == "id") continue;
                                        if (kv.Value == null) it.Remove(kv.Key);
                                        else it[kv.Key] = AiJson.Parse(AiJson.Json.Serialize(kv.Value));
                                    }
                                Log("▸ " + L.F("Modifica {0}", "Change {0}", Names(sel)), CAction);
                                break;
                            }
                        case "replace":
                            {
                                var old = scene.ById(AiJson.Str(a, "id"));
                                var it = AsItem(AiJson.Get(a, "item"));
                                if (old == null || it == null) { results.Add("replace: " + (old == null ? "no item with that id" : "missing item")); break; }
                                if (BadImage(it)) { results.Add("replace: image src must be a file already in the scene (only files the user opened)"); break; }
                                Checkpoint(true);
                                it["id"] = AiJson.Str(old, "id");
                                scene.Items[scene.Items.IndexOf(old)] = it;
                                Log("▸ " + L.F("Rifà {0}", "Redo {0}", AiJson.Str(old, "id")), CAction);
                                break;
                            }
                        case "move":
                            {
                                var sel = scene.Select(a);
                                if (sel.Count == 0) { results.Add("move: no item with that id/group"); break; }
                                Checkpoint(true);
                                float dx = SceneVal.F(a, "dx", 0), dy = SceneVal.F(a, "dy", 0);
                                foreach (var it in sel)
                                {
                                    var t = SceneVal.Points(AiJson.Get(it, "translate"));
                                    float tx = t.Count > 0 ? t[0].X : 0, ty = t.Count > 0 ? t[0].Y : 0;
                                    it["translate"] = new object[] { Math.Round(tx + dx, 2), Math.Round(ty + dy, 2) };
                                }
                                Log("▸ " + L.F("Sposta {0}", "Move {0}", Names(sel)), CAction);
                                break;
                            }
                        case "remove":
                        case "delete":
                            {
                                var sel = scene.Select(a);
                                if (sel.Count == 0) { results.Add("remove: no item with that id/group"); break; }
                                Checkpoint(true);
                                foreach (var it in sel) scene.Items.Remove(it);
                                Log("▸ " + L.F("Toglie {0}", "Remove {0}", Names(sel)), CAction);
                                break;
                            }
                        case "order":
                            {
                                var sel = scene.Select(a);
                                if (sel.Count == 0) { results.Add("order: no item with that id/group"); break; }
                                Checkpoint(true);
                                string to = (AiJson.Str(a, "to") ?? "front").ToLowerInvariant();
                                var ordered = scene.Items.Where(sel.Contains).ToList();
                                if (to == "front" || to == "back")
                                {
                                    foreach (var it in ordered) scene.Items.Remove(it);
                                    if (to == "front") scene.Items.AddRange(ordered); else scene.Items.InsertRange(0, ordered);
                                }
                                else
                                {
                                    bool fwd = to.StartsWith("forward") || to == "up";
                                    if (fwd) ordered.Reverse();
                                    foreach (var it in ordered)
                                    {
                                        int i = scene.Items.IndexOf(it), j = fwd ? i + 1 : i - 1;
                                        if (j < 0 || j >= scene.Items.Count || sel.Contains(scene.Items[j])) continue;
                                        scene.Items[i] = scene.Items[j]; scene.Items[j] = it;
                                    }
                                }
                                break;
                            }
                        case "scene":
                            {
                                var sc = AiJson.Get(a, "scene");
                                var s2 = sc != null ? Scene.FromJson(AiJson.Json.Serialize(sc)) : null;
                                if (s2 == null) { results.Add("scene: missing or invalid"); break; }
                                Checkpoint(true);
                                var items = s2.Items;
                                s2.Items = new List<Dictionary<string, object>>();
                                if (string.IsNullOrEmpty(s2.Title)) s2.Title = scene.Title;
                                scene = s2;
                                scene.Items.AddRange(NewItems(new Dictionary<string, object> { { "items", items.Take(Scene.MaxItems).ToArray() } }));
                                Log("▸ " + L.F("Nuova scena, elementi: {0}", "New scene, items: {0}", scene.Items.Count), CAction);
                                break;
                            }
                        case "edit":
                            {
                                // un ritocco in più in fondo agli "edits" della foto
                                var it = scene.ById(AiJson.Str(a, "id") ?? "photo");
                                if (it == null || SceneRenderer.TypeOf(it) != "image") { results.Add("edit: no picture item with that id"); break; }
                                string perr;
                                var op = ImageEdits.Parse(a, out perr);
                                if (op == null) { results.Add("edit: " + perr); Log(L.F("Ritocco non valido: {0}", "Invalid edit: {0}", perr), CError); break; }
                                Checkpoint(true);
                                var entry = new Dictionary<string, object> { { "op", op.Op } };
                                if (ImageEdits.HasAmount(op.Op)) entry["amount"] = op.Amount;
                                if (op.Op == "flip") entry["dir"] = op.Dir;
                                if (!op.Whole) entry["area"] = new object[] { Math.Round(op.Area.X, 4), Math.Round(op.Area.Y, 4), Math.Round(op.Area.Width, 4), Math.Round(op.Area.Height, 4) };
                                var list = (AiJson.Get(it, "edits") as IList ?? new object[0]).Cast<object>().ToList();
                                list.Add(entry);
                                it["edits"] = list.ToArray();
                                Log("▸ " + L.F("Ritocca {0}: {1}", "Edit {0}: {1}", AiJson.Str(it, "id"), op.Describe()), CAction);
                                break;
                            }
                        case "crop":
                            {
                                float cx = SceneVal.F(a, "x", 0), cy = SceneVal.F(a, "y", 0);
                                float cw = SceneVal.F(a, "width", scene.Width - cx), ch = SceneVal.F(a, "height", scene.Height - cy);
                                int nw = Scene.Clamp((int)Math.Round(cw)), nh = Scene.Clamp((int)Math.Round(ch));
                                if (cw < Scene.MinSide || ch < Scene.MinSide) { results.Add("crop: the rectangle is too small"); break; }
                                Checkpoint(true);
                                // tutti gli elementi si spostano di -x,-y: il contenuto resta dov'era rispetto al ritaglio
                                foreach (var it in scene.Items)
                                {
                                    var t = SceneVal.Points(AiJson.Get(it, "translate"));
                                    float tx = t.Count > 0 ? t[0].X : 0, ty = t.Count > 0 ? t[0].Y : 0;
                                    it["translate"] = new object[] { Math.Round(tx - cx, 2), Math.Round(ty - cy, 2) };
                                }
                                scene.Width = nw; scene.Height = nh;
                                Log("▸ " + L.F("Ritaglia a {0}×{1}", "Crop to {0}×{1}", nw, nh), CAction);
                                break;
                            }
                        case "clear":
                            Checkpoint(true);
                            scene.Items.Clear();
                            Log("▸ " + L.T("Tela vuota", "Empty canvas"), CAction);
                            break;
                        case "undo":
                            if (turnSaved) { results.Add("undo: ignored, this answer already changed the scene"); break; }
                            if (undo.Count == 0) { results.Add("undo: nothing to undo"); break; }
                            redo.Add(scene.ToJson());
                            scene = Scene.FromJson(undo[undo.Count - 1]) ?? new Scene();
                            undo.RemoveAt(undo.Count - 1);
                            version++;
                            turnSaved = true;   // si ridisegna alla fine, senza un altro passo "annulla"
                            Log("▸ " + L.T("Annulla l'ultima modifica", "Undo the last change"), CAction);
                            break;
                        case "save":
                            if (turnSaved) Render();
                            SaveAuto(AiJson.Str(a, "format"), path => { if (path != null) RunNext(); else EndAi(""); });
                            return;
                        case "grid":
                            if (turnSaved) Render();
                            Log("▸ " + L.T("Apre nella Griglia IA", "Open in the AI grid"), CAction);
                            OpenInGrid(ok => { if (ok) RunNext(); else EndAi(""); });
                            return;
                        default:
                            results.Add("unknown action ignored: " + what);
                            break;
                    }
                }
                catch (Exception ex) { results.Add(what + ": failed (" + ex.Message + ")"); }
            }
        }

        static string Names(List<Dictionary<string, object>> sel)
        {
            var ids = sel.Select(i => AiJson.Str(i, "id")).ToList();
            return ids.Count <= 4 ? string.Join(", ", ids) : string.Join(", ", ids.Take(3)) + " … (" + ids.Count + ")";
        }

        // ===================== Tastiera =====================

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            bool inText = ActiveControl is TextBox || ActiveControl is NumericUpDown || ActiveControl is RichTextBox
                          || (ActiveControl != null && ActiveControl.GetType().Name.Contains("UpDown"));
            if (!Busy)
            {
                switch (keyData)
                {
                    case Keys.Control | Keys.S: SaveDialog(); return true;
                    case Keys.Control | Keys.Z: if (inText && ask.Input.TextLength > 0) break; Undo(); return true;
                    case Keys.Control | Keys.Y: case Keys.Control | Keys.Shift | Keys.Z: if (inText && ask.Input.TextLength > 0) break; Redo(); return true;
                }
            }
            if (keyData == Keys.Escape && cts != null && aiRunning) { cts.Cancel(); return true; }
            if (keyData == (Keys.Control | Keys.W)) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
