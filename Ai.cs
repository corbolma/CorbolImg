// Assistente della Griglia IA: un modello linguistico che "pilota" Real-ESRGAN.
// L'utente scrive cosa vuole ("migliora F3 e salvalo", "dividi D2 in 4x4"), il modello guarda la scacchiera
// (immagine ridotta con la griglia e le etichette) e risponde con un JSON di azioni che CorbolImg esegue.
//   - Claude Code: il programma installato sul PC, con l'abbonamento dell'utente (niente chiave API).
//   - Claude: API Anthropic (POST /v1/messages), con la chiave dell'utente.
//   - Compatibile OpenAI: POST <url>/chat/completions (OpenAI, OpenRouter, Ollama, LM Studio...), modello con visione.
//   - Assistente locale: Ministral 3 o Qwen3.5 con llama-server sul PC, scaricati dall'app (AiLocal.cs).
// Stesso schema di CorbolPad e CorbolIp. Niente SDK: HTTP e JSON a mano, con JavaScriptSerializer.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Corbol;

namespace CorbolImg
{
    // Chiavi API in settings.txt cifrate con DPAPI: le legge solo lo stesso utente Windows sullo stesso PC
    static class Secret
    {
        // Non cambia con il nome dell'app (prima AppImg): con questa sono cifrate le chiavi già salvate
        static readonly byte[] Entropy = Encoding.UTF8.GetBytes("AppImg.ai.v1");

        public static string Protect(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            return "dpapi:" + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), Entropy, DataProtectionScope.CurrentUser));
        }

        public static string Unprotect(string stored)
        {
            if (string.IsNullOrEmpty(stored) || !stored.StartsWith("dpapi:")) return "";
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(stored.Substring(6)), Entropy, DataProtectionScope.CurrentUser)); }
            catch { return ""; }
        }
    }

    // Impostazioni dell'assistente. Quelle dei servizi (servizio scelto, chiavi, modelli, anonimizzazione) stanno
    // nelle impostazioni comuni delle app Corbol (CorbolAi.cs, AiStore) se l'utente le condivide ("ai.shared"),
    // altrimenti in settings.txt (chiavi "ai.*"). Il resto (modello locale, impostazioni proprie di CorbolImg) è sempre qui.
    static class AiSettings
    {
        public const string Claude = "claude", ClaudeCode = "claudecode", OpenAi = "openai", Local = "local";

        // Impostazioni comuni a tutte le app Corbol? Chi aveva già configurato l'assistente tiene le sue finché non sceglie;
        // per chi parte da zero sono comuni.
        public static bool Shared
        {
            get { return Settings.Get("ai.shared", Settings.Get("ai.provider", null) == null); }
            set { Settings.Set("ai.shared", value); }
        }

        static string G(string key, string def) { return Shared && AiStore.IsShared(key) ? AiStore.Get(key, def) : Settings.Get("ai." + key, def); }
        static void S(string key, string v) { if (Shared && AiStore.IsShared(key)) AiStore.Set(key, v); else Settings.Set("ai." + key, v); }
        static string GSecret(string key) { return Shared ? AiStore.GetSecret(key) : Secret.Unprotect(Settings.Get("ai." + key, "")); }
        static void SSecret(string key, string v) { if (Shared) AiStore.SetSecret(key, v); else Settings.Set("ai." + key, Secret.Protect(v)); }

        // Assistente locale: modello del catalogo e variante di llama.cpp ("auto" = scheda video se c'è, "cpu")
        public static string LocalModel { get { return Settings.Get("ai.local.model", AiCatalog.Recommended().Id); } set { Settings.Set("ai.local.model", value); } }
        public static string LocalVariant { get { return Settings.Get("ai.local.variant", "auto"); } set { Settings.Set("ai.local.variant", value); } }

        public static string Provider { get { return G("provider", ClaudeCode); } set { S("provider", value); } }
        public static string ClaudeKey { get { return GSecret("claude.key"); } set { SSecret("claude.key", value); } }
        public static string ClaudeModel { get { return G("claude.model", ClaudeEngine.DefaultModel); } set { S("claude.model", value); } }
        public static string ClaudeCodeModel { get { return G("claudecode.model", ""); } set { S("claudecode.model", value); } }
        // Claude Code: account da usare = cartella di configurazione (CLAUDE_CONFIG_DIR); vuoto = predefinito
        public static string ClaudeCodeConfig { get { return G("claudecode.config", ""); } set { S("claudecode.config", value); } }
        // Servizio compatibile OpenAI: uno di AiPresets (Mistral, OpenAI...) o "" = indirizzo scritto a mano
        public static string OpenAiPreset { get { return G("openai.preset", ""); } set { S("openai.preset", value); } }
        public static string OpenAiUrl { get { return G("openai.url", "https://api.openai.com/v1"); } set { S("openai.url", value); } }
        public static string OpenAiKey { get { return GSecret("openai.key"); } set { SSecret("openai.key", value); } }
        public static string OpenAiModel { get { return G("openai.model", ""); } set { S("openai.model", value); } }
        // Claude Code può cercare e leggere siti internet (spento all'inizio)
        public static bool ClaudeCodeWeb { get { return G("claudecode.web", "0") == "1"; } set { S("claudecode.web", value ? "1" : "0"); } }
        // Dati personali verso i servizi in rete: "standard" (predefinito), "max" o "off"; parole riservate dell'utente
        public static string AnonLevel { get { return G("anon.level", Anonymizer.Standard); } set { S("anon.level", value); } }
        public static string AnonWords { get { return G("anon.words", ""); } set { S("anon.words", value); } }

        // La ricerca su internet è davvero in uso: con Claude Code e il permesso dato
        public static bool WebActive { get { return Provider == ClaudeCode && ClaudeCodeWeb; } }
        // La scacchiera (immagine ridotta) viene mostrata al modello: senza, capisce solo le coordinate
        public static bool SendImage { get { return Settings.Get("ai.sendImage", true); } set { Settings.Set("ai.sendImage", value); } }

        // Tabella dei segnaposti di questa sessione: la stessa per tutte le richieste, così lo stesso valore resta lo
        // stesso segnaposto (anche nello storico rimandato). Si rifà solo se cambiano livello o parole riservate.
        static Anonymizer anon;
        static string anonKey;
        public static Anonymizer Anon
        {
            get
            {
                string k = AnonLevel + "|" + AnonWords;
                lock (typeof(AiSettings))
                {
                    if (anon == null || anonKey != k) { anon = Shared ? AiStore.NewAnonymizer(AnonLevel) : NewAnonymizer(AnonLevel, AnonWords); anonKey = k; }
                    return anon;
                }
            }
        }

        static Anonymizer NewAnonymizer(string level, string words)
        {
            var a = new Anonymizer(level);
            foreach (var w in words.Split(new[] { '\n', ';' }, StringSplitOptions.RemoveEmptyEntries))
                if (w.Trim().Length > 1) a.Words.Add(w.Trim());
            a.AddKnown();
            return a;
        }

        // Motore configurato, o null con il motivo in "missing". Verso i servizi in rete i dati personali partono
        // come segnaposti (AnonEngine), se l'anonimizzazione è accesa.
        public static IAiEngine Create(out string missing)
        {
            var e = CreateRaw(out missing);
            return e == null ? null : AnonEngine.Wrap(e, Anon);
        }

        static IAiEngine CreateRaw(out string missing)
        {
            missing = null;
            if (Provider == Local)
            {
                missing = LocalAi.NotReadyReason();
                return missing == null ? LocalAi.Instance : null;
            }
            if (Provider == Claude)
            {
                string key = ClaudeKey;
                if (key.Length > 0) return new ClaudeEngine { ApiKey = key, Model = ClaudeModel };
                missing = L.T("Manca la chiave API di Claude.", "The Claude API key is missing.");
                return null;
            }
            if (Provider == OpenAi)
            {
                if (OpenAiModel.Length > 0 && OpenAiUrl.Length > 0)
                    return new OpenAiEngine { BaseUrl = OpenAiUrl, ApiKey = OpenAiKey, Model = OpenAiModel, Local = AiCore.IsLocalUrl(OpenAiUrl) };
                missing = L.T("Manca l'indirizzo o il modello del servizio compatibile OpenAI.", "The OpenAI-compatible service address or model is missing.");
                return null;
            }
            return new ClaudeCodeEngine { Model = ClaudeCodeModel, ConfigDir = ClaudeCodeConfig, Web = ClaudeCodeWeb };
        }

        public static string Describe()
        {
            if (Provider == Local) return L.T("Assistente locale", "Local assistant") + " · " + LocalAi.ConfiguredModel().Name;
            if (Provider == Claude) return "Claude API · " + ClaudeModel;
            if (Provider == OpenAi)
            {
                var p = AiPresets.ByUrl(OpenAiUrl);
                return (OpenAiModel.Length > 0 ? OpenAiModel : "OpenAI") + " · " + (p != null ? p.Name : OpenAiUrl);
            }
            return "Claude Code" + (ClaudeCodeModel.Length > 0 ? " · " + ClaudeCodeModel : "") + " · " + (ClaudeCodeEngine.AccountEmail(ClaudeCodeConfig) ?? L.T("login non fatto", "not logged in"));
        }
    }

    // Finestra delle impostazioni dell'assistente. Dimensioni scalate a mano con S() come nelle altre finestre,
    // Ricerca su internet dell'assistente (Claude Code, se l'utente lo permette): pallino verde e note da mostrare
    static class AiWeb
    {
        static Bitmap dot;

        // Pallino verde da mettere dove si apre l'assistente quando la ricerca su internet è attiva
        public static Bitmap Dot(int px)
        {
            if (dot != null && dot.Width == px) return dot;
            var b = new Bitmap(px, px);
            using (var g = Graphics.FromImage(b))
            using (var br = new SolidBrush(Color.FromArgb(34, 197, 94)))
            using (var pen = new Pen(Color.FromArgb(21, 128, 61)))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillEllipse(br, 0.5f, 0.5f, px - 1.5f, px - 1.5f);
                g.DrawEllipse(pen, 0.5f, 0.5f, px - 1.5f, px - 1.5f);
            }
            return dot = b;
        }

        public static string Tip { get { return L.T("Ricerca su internet attiva: l'assistente può cercare e leggere siti", "Internet search on: the assistant can search and read websites"); } }

        public static string Welcome
        {
            get
            {
                return L.T("Ricerca su internet attiva: per rispondere l'assistente può cercare e leggere siti (si cambia nelle impostazioni dell'assistente).",
                           "Internet search is on: to answer, the assistant can search and read websites (change it in the assistant settings).");
            }
        }

        // Nota per una ricerca o una pagina aperta dall'assistente ("search:<cosa>" o "fetch:<indirizzo>", da ClaudeCodeEngine.ToolUse)
        public static string Note(string use)
        {
            bool fetch = use.StartsWith("fetch:");
            string what = use.Substring(use.IndexOf(':') + 1).Trim();
            if (what.Length > 120) what = what.Substring(0, 120) + "…";
            if (fetch) return what.Length == 0 ? L.T("(apre una pagina)", "(opens a page)") : L.F("(apre {0})", "(opens {0})", what);
            return what.Length == 0 ? L.T("(cerca su internet)", "(searches the internet)") : L.F("(cerca su internet: «{0}»)", "(searches the internet: “{0}”)", what);
        }
    }

    // e ogni riga messa sotto la precedente in base all'altezza vera dei testi (che cambia con DPI e lingua).
    class AiSettingsForm : Form
    {
        readonly RadioButton rCode = new RadioButton(), rClaude = new RadioButton(), rOpen = new RadioButton(), rLocal = new RadioButton();
        // servizio compatibile OpenAI già pronto (Mistral, OpenAI...) e dati personali verso i servizi in rete
        readonly ComboBox cPreset = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly ComboBox cAnon = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly TextBox tWords = new TextBox();
        static readonly string[] AnonLevels = { Anonymizer.Standard, Anonymizer.Max, Anonymizer.Off };
        // assistente locale: modello, scheda video, stato del download
        readonly ComboBox cLocalModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly CheckBox chGpu = new CheckBox();
        readonly Label lLocal = new Label { AutoSize = false, ForeColor = Color.DimGray };
        readonly Button btDownload = new Button();
        readonly ProgressBar bar = new ProgressBar { Maximum = 1000, Visible = false };
        readonly LinkLabel lnkRemove = new LinkLabel { AutoSize = true, Visible = false };
        readonly AiDownloader downloader = new AiDownloader();
        static readonly Color OkColor = Color.FromArgb(21, 128, 61);
        readonly ComboBox cCodeModel = new ComboBox(), cClaudeModel = new ComboBox();
        readonly ComboBox cCodeAccount = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly List<string> accountDirs = new List<string>();   // cartella di ogni voce di cCodeAccount ("" = predefinito)
        readonly Label lAccount = new Label { AutoSize = false, ForeColor = Color.DimGray };
        static readonly Color ErrColor = Color.Firebrick;
        readonly TextBox tClaudeKey = new TextBox { UseSystemPasswordChar = true }, tUrl = new TextBox(), tKey = new TextBox { UseSystemPasswordChar = true }, tModel = new TextBox();
        readonly CheckBox chImage = new CheckBox(), chWeb = new CheckBox(), chShared = new CheckBox();
        readonly float scale = 1f;

        int S(int v) { return (int)Math.Round(v * scale); }

        public AiSettingsForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9f);
            using (var g = CreateGraphics()) scale = g.DpiX / 96f;
            Text = L.T("Assistente IA", "AI assistant");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;

            int left = S(20), indent = S(40), field = S(150), width = S(500);
            int fieldW = width - field - left, shortW = S(220);
            var intro = new Label
            {
                AutoSize = true, MaximumSize = new Size(width - 2 * left, 0), ForeColor = Color.DimGray,
                Text = L.T("L'assistente legge le tue richieste e comanda Real-ESRGAN (che gira sul PC). Il miglioramento dei riquadri resta locale; all'assistente vanno solo il testo e, se lo permetti, la scacchiera ridotta. Con Claude Code, se lo permetti, può anche cercare su internet. Con l'assistente locale non esce nulla dal PC.",
                           "The assistant reads your requests and drives Real-ESRGAN (which runs on this PC). Enhancing tiles stays local; the assistant only gets your text and, if you allow it, a reduced view of the grid. With Claude Code, if you allow it, it can also search the internet. With the local assistant nothing leaves this PC.")
            };
            rCode.Text = L.T("Claude Code (abbonamento Claude, nessuna chiave)", "Claude Code (Claude subscription, no key)");
            cCodeModel.Items.Add(L.T("(predefinito)", "(default)")); cCodeModel.Items.AddRange(ClaudeCodeEngine.Models);
            rClaude.Text = L.T("Claude (API Anthropic, con chiave)", "Claude (Anthropic API, with key)");
            cClaudeModel.Items.AddRange(ClaudeEngine.Models);
            rOpen.Text = L.T("Compatibile OpenAI (Mistral, OpenAI, OpenRouter, Ollama, LM Studio...)", "OpenAI-compatible (Mistral, OpenAI, OpenRouter, Ollama, LM Studio...)");
            chImage.Text = L.T("Mostra all'assistente la scacchiera (immagine ridotta con la griglia)", "Show the assistant the grid (reduced image with the grid)");
            rLocal.Text = L.T("Assistente locale sul PC: gratis, i dati non escono", "Local assistant on this PC: free, data stays here");
            chGpu.Text = L.T("Usa la scheda video (più veloce)", "Use the graphics card (faster)");
            foreach (var c in new ButtonBase[] { rCode, rClaude, rOpen, rLocal, chGpu, chImage }) { c.AutoSize = true; c.MaximumSize = new Size(width - 2 * left, 0); }
            Controls.Add(intro);

            int y = S(14);
            intro.Location = new Point(left, y);
            y += intro.PreferredSize.Height + S(14);

            // Una voce a scelta, poi le sue righe "etichetta: campo" rientrate
            Func<RadioButton, int> option = rb =>
            {
                rb.Location = new Point(left, y);
                Controls.Add(rb);
                return y += rb.PreferredSize.Height + S(6);
            };
            Action<string, Control, int> row = (label, ctl, w) =>
            {
                ctl.Location = new Point(field, y);
                ctl.Width = w;
                var l = new Label { Text = label, AutoSize = true };
                Controls.Add(ctl);
                Controls.Add(l);
                l.Location = new Point(indent, y + (ctl.PreferredSize.Height - l.PreferredSize.Height) / 2);
                y += Math.Max(ctl.PreferredSize.Height, l.PreferredSize.Height) + S(6);
            };

            option(rCode);
            row(L.T("Modello:", "Model:"), cCodeModel, shortW);
            // account: uno per ogni login di Claude Code
            cCodeAccount.DropDown += delegate { FillAccounts(SelectedAccount()); };   // dopo il login nella finestra compare l'email
            row(L.T("Account:", "Account:"), cCodeAccount, fieldW);
            var btAddAcc = new Button { Text = L.T("Aggiungi...", "Add..."), Location = new Point(field, y), Size = new Size(S(110), S(26)) };
            var btLoginAcc = new Button { Text = L.T("Accedi di nuovo...", "Log in again..."), Location = new Point(field + S(118), y), Size = new Size(S(150), S(26)) };
            btAddAcc.Click += delegate { AddAccount(); };
            btLoginAcc.Click += delegate { LoginAgain(); };
            Controls.Add(btAddAcc); Controls.Add(btLoginAcc);
            y += S(32);
            lAccount.Location = new Point(field, y); lAccount.Size = new Size(fieldW, S(34));
            Controls.Add(lAccount);
            y += S(36);
            // internet: solo per Claude Code, spento all'inizio
            chWeb.Text = L.T("Permetti di cercare e leggere siti internet", "Allow searching and reading websites");
            chWeb.AutoSize = true; chWeb.MaximumSize = new Size(width - indent - left, 0);
            chWeb.Location = new Point(indent, y);
            Controls.Add(chWeb);
            y += chWeb.PreferredSize.Height + S(2);
            var lWeb = new Label
            {
                Text = L.T("Parole della tua richiesta possono arrivare al motore di ricerca e ai siti aperti. Le informazioni trovate in rete vanno controllate.",
                           "Words from your request may reach the search engine and the sites opened. Check information found online."),
                AutoSize = true, MaximumSize = new Size(width - indent - S(18) - left, 0), ForeColor = Color.DimGray
            };
            lWeb.Location = new Point(indent + S(18), y);
            Controls.Add(lWeb);
            y += lWeb.PreferredSize.Height + S(6);
            y += S(10);
            option(rClaude);
            row(L.T("Chiave API:", "API key:"), tClaudeKey, fieldW);
            row(L.T("Modello:", "Model:"), cClaudeModel, shortW);
            y += S(10);
            option(rOpen);
            foreach (var pr in AiPresets.All) cPreset.Items.Add(pr.Name + (pr.Local ? " " + L.T("(sul PC)", "(on this PC)") : ""));
            cPreset.Items.Add(L.T("Altro (indirizzo a mano)", "Other (type the address)"));
            cPreset.SelectionChangeCommitted += delegate { PresetChosen(); };
            row(L.T("Servizio:", "Service:"), cPreset, shortW);
            row(L.T("Indirizzo:", "Address:"), tUrl, fieldW);
            row(L.T("Chiave API:", "API key:"), tKey, fieldW);
            row(L.T("Modello:", "Model:"), tModel, shortW);
            y += S(10);
            // assistente locale: si scarica una volta sola, poi gira sul PC senza chiavi né internet
            option(rLocal);
            var lLocalNote = new Label
            {
                Text = L.T("Ministral 3 (Mistral AI) o Qwen3.5 (Alibaba) con llama.cpp, che vedono le immagini. Più lento e meno preciso di Claude: va bene per la Griglia IA e per disegni semplici. Serve un PC con almeno 16 GB di RAM.",
                           "Ministral 3 (Mistral AI) or Qwen3.5 (Alibaba) with llama.cpp, which can see images. Slower and less precise than Claude: fine for the AI grid and simple drawings. Needs a PC with at least 16 GB of RAM."),
                AutoSize = true, MaximumSize = new Size(width - indent - left, 0), ForeColor = Color.DimGray
            };
            lLocalNote.Location = new Point(indent, y);
            Controls.Add(lLocalNote);
            y += lLocalNote.PreferredSize.Height + S(6);
            foreach (var m in AiCatalog.Models)
                cLocalModel.Items.Add(m.Name + " · " + AiDownloader.FormatBytes(m.TotalSize) + (m == AiCatalog.Recommended() ? " · " + L.T("consigliato", "recommended") : ""));
            row(L.T("Modello:", "Model:"), cLocalModel, fieldW);
            chGpu.Location = new Point(indent, y);
            Controls.Add(chGpu);
            new ToolTip().SetToolTip(chGpu, L.T("Se la scheda video dà problemi, l'assistente passa da solo al processore.", "If the graphics card fails, the assistant switches to the processor on its own."));
            y += chGpu.PreferredSize.Height + S(4);
            lLocal.Location = new Point(indent, y); lLocal.Size = new Size(width - indent - left, S(48));
            Controls.Add(lLocal);
            y += S(50);
            btDownload.Text = L.T("Scarica", "Download");
            btDownload.Location = new Point(indent, y); btDownload.Size = new Size(S(110), S(28));
            bar.Location = new Point(indent + S(120), y + S(9)); bar.Size = new Size(width - indent - S(120) - left, S(10));
            lnkRemove.Location = new Point(indent + S(120), y + S(6));
            Controls.Add(btDownload); Controls.Add(bar); Controls.Add(lnkRemove);
            y += S(38);
            btDownload.Click += delegate { StartDownload(); };
            lnkRemove.LinkClicked += delegate { RemoveFiles(); };
            downloader.Progress += st => { try { BeginInvoke((Action)(() => OnProgress(st))); } catch { } };
            cLocalModel.SelectedIndexChanged += delegate { UpdateLocal(); };
            chGpu.CheckedChanged += delegate { UpdateLocal(); };
            FormClosing += delegate { if (downloader.Busy) downloader.Cancel(); };   // riprende da dove era arrivato la prossima volta
            y += S(12);
            // dati personali verso i servizi in rete (catalogo dei segnaposti di CorbolAi.cs)
            cAnon.Items.AddRange(new object[] {
                L.T("Nascondili ai servizi in rete (consigliato)", "Hide them from online services (recommended)"),
                L.T("Nascondi tutto, anche IP di casa e nomi dei file", "Hide everything, also home IPs and file names"),
                L.T("Non nasconderli", "Do not hide them") });
            var lAnonTitle = new Label { Text = L.T("Dati personali verso i servizi in rete", "Personal data sent to online services"), AutoSize = true, Location = new Point(left, y) };
            Controls.Add(lAnonTitle);
            y += lAnonTitle.PreferredSize.Height + S(6);
            row(L.T("Dati personali:", "Personal data:"), cAnon, fieldW);
            row(L.T("Parole riservate:", "Private words:"), tWords, fieldW);
            var lAnonNote = new Label
            {
                Text = L.T("Nome del PC e dell'utente, email, telefoni, IBAN, codici fiscali, chiavi API... partono come segnaposti ([PC_1]) e nella risposta tornano veri, solo qui. Le parole riservate (separate da ;) per esempio nomi di clienti o progetti partono anche loro come segnaposti.",
                           "PC and user name, emails, phone numbers, IBANs, tax codes, API keys... leave as placeholders ([PC_1]) and come back real in the answer, only here. Private words (separated by ;) for example names of customers or projects also leave as placeholders."),
                AutoSize = true, MaximumSize = new Size(width - indent - left, 0), ForeColor = Color.DimGray, Location = new Point(indent, y)
            };
            Controls.Add(lAnonNote);
            y += lAnonNote.PreferredSize.Height + S(6);
            y += S(12);
            chImage.Location = new Point(left, y);
            Controls.Add(chImage);
            y += chImage.PreferredSize.Height + S(10);
            // impostazioni comuni a tutte le app Corbol (CorbolAi.cs, AiStore)
            chShared.Text = L.T("Stesse impostazioni in tutte le app Corbol", "Same settings in all Corbol apps");
            chShared.AutoSize = true; chShared.Location = new Point(left, y);
            new ToolTip().SetToolTip(chShared, L.T("Servizio, chiavi, modelli e dati personali valgono anche per CorbolIp e le altre app che le condividono.",
                                                   "Service, keys, models and personal data also apply to CorbolIp and the other apps that share them."));
            chShared.CheckedChanged += delegate { if (!loading) SharedChanged(); };
            Controls.Add(chShared);
            y += chShared.PreferredSize.Height + S(20);

            var ok = new Button { Text = "OK", Size = new Size(S(90), S(30)) };
            var cancel = new Button { Text = L.T("Annulla", "Cancel"), Size = new Size(S(90), S(30)), DialogResult = DialogResult.Cancel };
            ok.Location = new Point(width - left - S(90) - S(8) - S(90), y);
            cancel.Location = new Point(width - left - S(90), y);
            ok.Click += delegate { SaveAll(); DialogResult = DialogResult.OK; Close(); };
            cancel.Click += delegate { Close(); };
            AcceptButton = ok; CancelButton = cancel;
            Controls.Add(ok); Controls.Add(cancel);
            ClientSize = new Size(width, y + S(30) + S(14));

            loading = true;
            chShared.Checked = AiSettings.Shared;
            loading = false;
            cLocalModel.SelectedIndex = Math.Max(0, Array.IndexOf(AiCatalog.Models, LocalAi.ConfiguredModel()));
            chGpu.Checked = AiSettings.LocalVariant != "cpu";
            chImage.Checked = AiSettings.SendImage;
            LoadServices();
        }

        bool loading;

        // Le impostazioni dei servizi (comuni o di CorbolImg, secondo AiSettings.Shared)
        void LoadServices()
        {
            string p = AiSettings.Provider;
            rCode.Checked = p == AiSettings.ClaudeCode; rClaude.Checked = p == AiSettings.Claude; rOpen.Checked = p == AiSettings.OpenAi; rLocal.Checked = p == AiSettings.Local;
            UpdateLocal();
            string cm = AiSettings.ClaudeCodeModel;
            if (cm.Length == 0) cCodeModel.SelectedIndex = 0; else cCodeModel.Text = cm;
            FillAccounts(AiSettings.ClaudeCodeConfig);
            tClaudeKey.Text = AiSettings.ClaudeKey;
            cClaudeModel.Text = AiSettings.ClaudeModel;
            tUrl.Text = AiSettings.OpenAiUrl; tKey.Text = AiSettings.OpenAiKey; tModel.Text = AiSettings.OpenAiModel;
            var pr = AiPresets.ByUrl(AiSettings.OpenAiUrl);
            cPreset.SelectedIndex = pr != null ? Array.IndexOf(AiPresets.All, pr) : AiPresets.All.Length;
            chWeb.Checked = AiSettings.ClaudeCodeWeb;
            cAnon.SelectedIndex = Math.Max(0, Array.IndexOf(AnonLevels, AiSettings.AnonLevel));
            tWords.Text = AiSettings.AnonWords.Replace("\n", "; ");
        }

        // Spunta "Stesse impostazioni in tutte le app": se le altre app hanno già scelto un servizio si mostrano le
        // loro; se no restano queste, che diventeranno comuni con OK. Togliendola si torna a quelle di CorbolImg.
        void SharedChanged()
        {
            bool was = AiSettings.Shared;
            AiSettings.Shared = chShared.Checked;
            if (!chShared.Checked || AiStore.Exists) LoadServices();
            AiSettings.Shared = was;   // si salva solo con OK
        }

        // Scelto un servizio già pronto: indirizzo e, se manca, un modello d'esempio
        void PresetChosen()
        {
            int i = cPreset.SelectedIndex;
            if (i < 0 || i >= AiPresets.All.Length) return;
            var pr = AiPresets.All[i];
            tUrl.Text = pr.Url;
            if (tModel.Text.Trim().Length == 0 || AiPresets.All.Any(x => x.ModelHint == tModel.Text.Trim())) tModel.Text = pr.ModelHint;
            rOpen.Checked = true;
        }

        // Finestra più alta dello schermo (portatili, scala alta): il contenuto scorre, OK e Annulla restano in fondo
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);   // qui la scala per i DPI è già applicata
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            var ok = AcceptButton as Control;
            if (ok == null) return;
            int border = Height - ClientSize.Height;
            if (ok.Bottom + 14 + border <= wa.Height) return;   // ci sta (Windows accorcia da solo le finestre più alte dello schermo)
            IButtonControl accept = AcceptButton, cancel = CancelButton;
            int footTop = ok.Top - 8;
            var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            var foot = new Panel { Dock = DockStyle.Bottom };
            SuspendLayout();
            foreach (Control c in Controls.Cast<Control>().ToList())
            {
                if (c.Top >= footTop) { c.Top -= footTop; foot.Controls.Add(c); }
                else body.Controls.Add(c);
            }
            foot.Height = foot.Controls.Cast<Control>().Max(c => c.Bottom) + 14;
            Controls.Add(body);
            Controls.Add(foot);   // aggiunto dopo: si aggancia in basso per primo, il corpo riempie il resto
            AcceptButton = accept; CancelButton = cancel;   // spostando i pulsanti in un altro contenitore si perdono
            ClientSize = new Size(ClientSize.Width + SystemInformation.VerticalScrollBarWidth, wa.Height - border);
            Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top);
            ResumeLayout();
        }

        // ---------- account di Claude Code (uno per ogni login, ognuno nella sua cartella di configurazione) ----------

        string SelectedAccount()
        {
            int i = cCodeAccount.SelectedIndex;
            return i >= 0 && i < accountDirs.Count ? accountDirs[i] : "";
        }

        void FillAccounts(string select)
        {
            cCodeAccount.Items.Clear();
            accountDirs.Clear();
            foreach (var a in ClaudeCodeEngine.Accounts()) { cCodeAccount.Items.Add(a.Label); accountDirs.Add(a.Dir); }
            int i = accountDirs.FindIndex(x => string.Equals(x, select ?? "", StringComparison.OrdinalIgnoreCase));
            if (i < 0 && !string.IsNullOrEmpty(select))
            {
                // cartella salvata che non è più tra quelle trovate: si mostra lo stesso
                cCodeAccount.Items.Add(select); accountDirs.Add(select);
                i = accountDirs.Count - 1;
            }
            cCodeAccount.SelectedIndex = Math.Max(0, i);
        }

        void AccountNote(string text, bool error)
        {
            lAccount.Text = text;
            lAccount.ForeColor = error ? ErrColor : Color.DimGray;
        }

        // Chiede un nome, crea la cartella e apre Claude Code per il login con l'altro account
        void AddAccount()
        {
            string name = Prompt(L.T("Nome del nuovo account (es. lavoro). Si apre Claude Code in una finestra: fai il login con l'altra utenza, poi chiudi la finestra.",
                                     "Name of the new account (e.g. work). Claude Code opens in a window: log in with the other account, then close the window."));
            if (name == null) return;
            string err;
            string dir = ClaudeCodeEngine.AddAccount(name, out err);
            if (dir == null) { AccountNote(err, true); return; }
            FillAccounts(dir);
            AccountNote(L.T("Fai il login nella finestra di Claude Code; poi riapri l'elenco Account per vedere l'email.",
                            "Log in in the Claude Code window; then reopen the Account list to see the email."), false);
        }

        void LoginAgain()
        {
            string exe = ClaudeCodeEngine.FindExe();
            if (exe == null) { AccountNote(L.T("Claude Code non è installato su questo PC.", "Claude Code is not installed on this PC."), true); return; }
            try { ClaudeCodeEngine.OpenLogin(exe, SelectedAccount()); }
            catch (Exception ex) { AccountNote(ex.Message, true); return; }
            AccountNote(L.T("Nella finestra di Claude Code scrivi /login ed entra con l'utenza giusta, poi riapri l'elenco Account.",
                            "In the Claude Code window type /login and sign in with the right account, then reopen the Account list."), false);
        }

        string Prompt(string text)
        {
            using (var f = new Form { Text = Text, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
                                      StartPosition = FormStartPosition.CenterParent, Font = Font, AutoScaleMode = AutoScaleMode.None,
                                      ClientSize = new Size(S(400), S(150)), BackColor = Color.White })
            {
                var lbl = new Label { Text = text, AutoSize = false, Location = new Point(S(12), S(10)), Size = new Size(S(376), S(54)) };
                var txt = new TextBox { Location = new Point(S(12), S(70)), Width = S(376) };
                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(S(196), S(108)), Size = new Size(S(92), S(28)) };
                var cancel = new Button { Text = L.T("Annulla", "Cancel"), DialogResult = DialogResult.Cancel, Location = new Point(S(296), S(108)), Size = new Size(S(92), S(28)) };
                f.Controls.AddRange(new Control[] { lbl, txt, ok, cancel });
                f.AcceptButton = ok; f.CancelButton = cancel;
                return f.ShowDialog(this) == DialogResult.OK ? txt.Text : null;
            }
        }

        // ---------- assistente locale ----------

        AiModel SelectedModel() { return AiCatalog.Models[Math.Max(0, cLocalModel.SelectedIndex)]; }
        string PackageVariant() { return chGpu.Checked ? "vulkan" : "cpu"; }

        void UpdateLocal()
        {
            if (downloader.Busy) return;
            var m = SelectedModel();
            string v = PackageVariant();
            bool model = AiDownloader.ModelReady(m);
            bool llama = AiDownloader.LlamaReady(v) || (chGpu.Checked && AiDownloader.LlamaReady("cpu"));
            string why = AiCatalog.Unsuitable(m);
            bar.Visible = false;
            if (model && llama)
            {
                string other = AiDownloader.LlamaFromOtherApp(v) ?? AiDownloader.LlamaFromOtherApp("cpu");
                lLocal.Text = L.T("Pronto.", "Ready.") + (other != null ? " " + L.F("Usa llama.cpp già scaricato da {0}.", "Uses llama.cpp already downloaded by {0}.", other) : "");
                lLocal.ForeColor = OkColor;
                btDownload.Visible = false;
            }
            else
            {
                long need = AiDownloader.ModelMissingBytes(m) + (llama ? 0 : AiDownloader.LlamaSize(v));
                lLocal.Text = why ?? (llama
                    ? L.F("Da scaricare: {0} (modello da Hugging Face; llama.cpp c'è già). Si scarica una volta sola.",
                          "To download: {0} (model from Hugging Face; llama.cpp is already here). Downloaded only once.", AiDownloader.FormatBytes(need))
                    : L.F("Da scaricare: {0} (modello da Hugging Face, llama.cpp da GitHub). Si scarica una volta sola.",
                          "To download: {0} (model from Hugging Face, llama.cpp from GitHub). Downloaded only once.", AiDownloader.FormatBytes(need)));
                lLocal.ForeColor = why != null ? ErrColor : Color.DimGray;
                btDownload.Visible = true;
                btDownload.Text = L.T("Scarica", "Download");
                btDownload.Enabled = why == null;
            }
            long used = AiDownloader.UsedBytes();
            lnkRemove.Visible = used > 0;
            lnkRemove.Left = btDownload.Visible ? btDownload.Right + S(10) : btDownload.Left;
            lnkRemove.Text = L.F("Elimina i file scaricati ({0})", "Delete downloaded files ({0})", AiDownloader.FormatBytes(used));
        }

        void StartDownload()
        {
            if (downloader.Busy) { downloader.Cancel(); return; }   // il pulsante diventa "Interrompi"
            btDownload.Text = L.T("Interrompi", "Stop");
            bar.Visible = true; bar.Value = 0;
            lnkRemove.Visible = false;
            lLocal.ForeColor = Color.DimGray;
            lLocal.Text = L.T("Avvio dello scaricamento…", "Starting the download…");
            downloader.Start(SelectedModel(), PackageVariant());
        }

        void OnProgress(AiDownloadStatus st)
        {
            if (IsDisposed) return;
            if (st.Finished)
            {
                UpdateLocal();
                if (st.Error != null) { lLocal.Text = st.Error; lLocal.ForeColor = ErrColor; }
                return;
            }
            string pct = st.Total > 0 ? " " + (st.Done * 100 / st.Total) + "% (" + AiDownloader.FormatBytes(st.Done) + " / " + AiDownloader.FormatBytes(st.Total) + ")" : "";
            lLocal.Text = st.Text + pct;
            lLocal.ForeColor = Color.DimGray;
            bar.Style = st.Total > 0 ? ProgressBarStyle.Continuous : ProgressBarStyle.Marquee;
            if (st.Total > 0) bar.Value = (int)Math.Min(1000, st.Done * 1000 / st.Total);
        }

        void RemoveFiles()
        {
            if (MessageBox.Show(this, L.F("Eliminare i file dell'assistente locale scaricati da CorbolImg ({0})? Si potranno riscaricare. Quelli delle altre app Corbol restano.",
                                          "Delete the local assistant files downloaded by CorbolImg ({0})? They can be downloaded again. Those of the other Corbol apps stay.", AiDownloader.FormatBytes(AiDownloader.UsedBytes())),
                                "CorbolImg", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            LocalAi.Instance.Stop();
            AiDownloader.RemoveAll();
            UpdateLocal();
        }

        void SaveAll()
        {
            AiSettings.Shared = chShared.Checked;   // prima di tutto: decide dove vanno le impostazioni qui sotto
            AiSettings.Provider = rLocal.Checked ? AiSettings.Local : rClaude.Checked ? AiSettings.Claude : rOpen.Checked ? AiSettings.OpenAi : AiSettings.ClaudeCode;
            AiSettings.LocalModel = SelectedModel().Id;
            AiSettings.LocalVariant = chGpu.Checked ? "auto" : "cpu";
            if (AiSettings.Provider != AiSettings.Local) LocalAi.Instance.Stop();   // libera la memoria
            else LocalAi.Crashes = 0;                                               // scelta di nuovo: si riprova
            AiSettings.ClaudeCodeModel = cCodeModel.SelectedIndex == 0 ? "" : cCodeModel.Text.Trim();
            AiSettings.ClaudeCodeConfig = SelectedAccount();
            AiSettings.ClaudeKey = tClaudeKey.Text.Trim();
            AiSettings.ClaudeModel = cClaudeModel.Text.Trim().Length > 0 ? cClaudeModel.Text.Trim() : ClaudeEngine.DefaultModel;
            AiSettings.OpenAiUrl = tUrl.Text.Trim(); AiSettings.OpenAiKey = tKey.Text.Trim(); AiSettings.OpenAiModel = tModel.Text.Trim();
            var pr = AiPresets.ByUrl(tUrl.Text);
            AiSettings.OpenAiPreset = pr != null ? pr.Id : "";
            AiSettings.AnonLevel = AnonLevels[Math.Max(0, cAnon.SelectedIndex)];
            AiSettings.AnonWords = string.Join(";", tWords.Text.Split(';').Select(w => w.Trim()).Where(w => w.Length > 0));
            AiSettings.SendImage = chImage.Checked;
            AiSettings.ClaudeCodeWeb = chWeb.Checked;
            Settings.Save();
        }
    }
}
