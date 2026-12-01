// Parte bassa del riquadro dell'assistente, uguale a CorbolPrompt e comune a Griglia IA e pad Crea:
// la domanda, la riga "Sta scrivendo… N s" mentre l'assistente lavora e quattro pulsanti grandi col testo
// (Detta, Recenti, Nuova chat, Chiedi/Ferma). ↑/↓ nella domanda sfogliano le domande già fatte.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace CorbolImg
{
    // Domande fatte all'assistente, comuni a Griglia IA e pad Crea e ricordate tra un avvio e l'altro:
    // %APPDATA%\CorbolImg\questions.txt, una per riga (a capo scritto \n, barra rovesciata \\)
    static class QuestionHistory
    {
        const int Max = 200;
        static readonly string Path_ = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CorbolImg", "questions.txt");
        static List<string> items;

        public static List<string> Items
        {
            get
            {
                if (items != null) return items;
                items = new List<string>();
                try
                {
                    if (File.Exists(Path_))
                        foreach (var ln in File.ReadAllLines(Path_, Encoding.UTF8))
                            if (ln.Length > 0) items.Add(Unescape(ln));
                }
                catch { }
                return items;
            }
        }

        public static void Add(string q)
        {
            var l = Items;
            l.Remove(q);   // la stessa domanda rifatta torna in fondo, senza doppioni
            l.Add(q);
            if (l.Count > Max) l.RemoveRange(0, l.Count - Max);
            Save();
        }

        public static void Clear() { Items.Clear(); Save(); }

        static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path_));
                File.WriteAllLines(Path_, Items.Select(Escape), new UTF8Encoding(false));
            }
            catch { }
        }

        static string Escape(string s) { return s.Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n"); }

        static string Unescape(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length) { i++; sb.Append(s[i] == 'n' ? "\r\n" : s[i].ToString()); }
                else sb.Append(s[i]);
            }
            return sb.ToString();
        }
    }

    class AiInputBar
    {
        public readonly TextBox Input = new TextBox();
        public readonly Button Mic = new Button(), Recent = new Button(), NewChat = new Button(), Send = new Button();
        public readonly Label Busy = new Label { ForeColor = Color.DimGray, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Visible = false };

        public event Action SendClicked, NewChatClicked;
        public event Action RunningChanged;     // la riga "Sta scrivendo…" compare o sparisce: va rifatta la disposizione

        readonly Control owner;
        readonly Func<int, int> S;
        readonly ToolTip tips;
        readonly Timer busyTimer = new Timer { Interval = 1000 };
        DateTime busyStart;
        string busyWho = "";
        bool running, acting;
        int histPos = -1;        // domanda della cronologia mostrata con ↑/↓ (-1 = nessuna: si sta scrivendo)
        string histDraft = "";
        bool browsing;           // il testo lo sta cambiando la cronologia, non l'utente

        public AiInputBar(Control parent, Func<int, int> scale, ToolTip tooltips)
        {
            owner = parent;
            S = scale;
            tips = tooltips;
            Input.Multiline = true;
            Input.ScrollBars = ScrollBars.Vertical;
            Input.Font = new Font("Segoe UI", 9.5f);
            Input.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && !e.Shift) { e.SuppressKeyPress = true; Fire(SendClicked); }
                // ↑ sulla prima riga / ↓ sull'ultima: sfoglia le domande già fatte, come in CorbolPrompt
                else if (e.KeyCode == Keys.Up && e.Modifiers == Keys.None && Input.GetLineFromCharIndex(Input.SelectionStart) == 0)
                { if (Browse(-1)) e.Handled = e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Down && e.Modifiers == Keys.None && Input.GetLineFromCharIndex(Input.SelectionStart) == Input.GetLineFromCharIndex(Input.TextLength))
                { if (Browse(1)) e.Handled = e.SuppressKeyPress = true; }
            };
            // se si modifica una domanda ripresa, diventa la nuova bozza
            Input.TextChanged += delegate { if (histPos >= 0 && !browsing) histPos = -1; };
            foreach (var b in new[] { Mic, Recent, NewChat, Send }) b.UseMnemonic = false;
            // icone di Segoe Fluent/MDL2 invece delle emoji 🎤 🕘, che nei pulsanti di WinForms diventano quadratini
            var dark = Color.FromArgb(50, 50, 50);
            Mic.Image = Glyphs.Make(Glyphs.Mic, S(16), dark);
            Recent.Image = Glyphs.Make(Glyphs.History, S(16), dark);
            foreach (var b in new[] { Mic, Recent })
            {
                b.ImageAlign = ContentAlignment.MiddleCenter;
                b.TextImageRelation = TextImageRelation.ImageBeforeText;
            }
            Send.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            Send.Click += delegate { Fire(SendClicked); };
            NewChat.Click += delegate { Fire(NewChatClicked); };
            Recent.Click += delegate { ShowRecent(); };
            Mic.Click += delegate { VoiceTyping.Start(owner, Input); };
            busyTimer.Tick += delegate { UpdateBusy(); };
            parent.Controls.AddRange(new Control[] { Busy, Input, Mic, Recent, NewChat, Send });
            parent.Disposed += delegate { busyTimer.Dispose(); };
        }

        static void Fire(Action a) { if (a != null) a(); }

        public void ApplyTexts()
        {
            Mic.Text = L.T("Detta", "Dictate");
            Recent.Text = L.T("Recenti", "Recent");
            NewChat.Text = L.T("Nuova chat", "New chat");
            tips.SetToolTip(Mic, L.T("Detta la richiesta (dettatura vocale di Windows, Win+H)", "Dictate the request (Windows voice typing, Win+H)"));
            tips.SetToolTip(Recent, L.T("Domande recenti", "Recent questions"));
            tips.SetToolTip(NewChat, L.T("Nuova conversazione: l'assistente dimentica quella di prima", "New conversation: the assistant forgets the previous one"));
            tips.SetToolTip(Input, L.T("Invio = chiedi, Maiusc+Invio = a capo, ↑/↓ = domande già fatte", "Enter = ask, Shift+Enter = new line, ↑/↓ = previous questions"));
            UpdateSend();
            UpdateBusy();
        }

        // Disposizione dal fondo: pulsanti, domanda e (mentre l'assistente lavora) la riga "Sta scrivendo…".
        // Restituisce dove finisce in alto, per il registro dell'assistente.
        public int Layout(int x, int w, int bottom)
        {
            int bh = S(38), gap = S(6);
            int cw = (w - 3 * gap) / 4;
            var bs = new[] { Mic, Recent, NewChat, Send };
            for (int i = 0; i < 4; i++)
                bs[i].SetBounds(x + i * (cw + gap), bottom - bh, i == 3 ? w - 3 * (cw + gap) : cw, bh);
            int ih = S(70);
            Input.SetBounds(x, bottom - bh - gap - ih, w, ih);
            int top = Input.Top;
            Busy.SetBounds(x, top - S(24), w, S(22));
            return Busy.Visible ? Busy.Top : top;
        }

        public bool Running
        {
            get { return running; }
        }

        // L'assistente comincia o finisce di lavorare: Chiedi diventa Ferma e compare "Sta scrivendo… N s · servizio"
        public void SetRunning(bool on, string who)
        {
            bool changed = running != on;
            running = on;
            acting = false;
            if (on) { busyStart = DateTime.Now; busyWho = who ?? ""; busyTimer.Start(); }
            else busyTimer.Stop();
            UpdateSend();
            UpdateBusy();
            if (changed) Fire(RunningChanged);
        }

        // La risposta è arrivata e l'app esegue le azioni (miglioramenti, disegno, salvataggi): "Sta lavorando…"
        public void Acting()
        {
            acting = true;
            UpdateBusy();
        }

        void UpdateSend()
        {
            Send.Text = running ? L.T("Ferma", "Stop") : L.T("Chiedi", "Ask");
        }

        void UpdateBusy()
        {
            Busy.Visible = running;
            if (!running) return;
            int secs = (int)(DateTime.Now - busyStart).TotalSeconds;
            Busy.Text = acting ? L.F("Sta lavorando… {1} s · {0}", "Working… {1} s · {0}", busyWho, secs)
                               : L.F("Sta scrivendo… {1} s · {0}", "Writing… {1} s · {0}", busyWho, secs);
        }

        // La domanda inviata entra nella cronologia
        public void Remember(string q)
        {
            QuestionHistory.Add(q);
            histPos = -1;
            histDraft = "";
        }

        // dir -1 = domanda precedente, +1 = successiva; false se non c'è niente da sfogliare (la freccia muove il cursore)
        bool Browse(int dir)
        {
            var items = QuestionHistory.Items;
            if (items.Count == 0) return false;
            int pos;
            if (histPos < 0)
            {
                if (dir > 0) return false;
                histDraft = Input.Text;
                pos = items.Count - 1;
            }
            else
            {
                pos = histPos + dir;
                if (pos < 0) return true;   // già alla più vecchia
            }
            browsing = true;
            if (pos >= items.Count) { histPos = -1; Input.Text = histDraft; }
            else { histPos = pos; Input.Text = items[pos]; }
            browsing = false;
            Input.SelectionStart = Input.TextLength;
            return true;
        }

        void ShowRecent()
        {
            var menu = new ContextMenuStrip();
            var items = QuestionHistory.Items;
            if (items.Count == 0) menu.Items.Add(new ToolStripMenuItem(L.T("Nessuna domanda fatta finora", "No questions asked yet")) { Enabled = false });
            for (int i = items.Count - 1; i >= Math.Max(0, items.Count - 25); i--)
            {
                string q = items[i];
                string label = q.Replace("\r", "").Replace("\n", " ⏎ ");
                if (label.Length > 80) label = label.Substring(0, 79) + "…";
                var mi = new ToolStripMenuItem(label.Replace("&", "&&"));
                if (q.Length > 80 || q.Contains("\n")) mi.ToolTipText = q.Length > 600 ? q.Substring(0, 600) + "…" : q;
                mi.Click += delegate
                {
                    browsing = true; Input.Text = q; browsing = false;
                    histPos = -1;
                    Input.Focus();
                    Input.SelectionStart = Input.TextLength;
                };
                menu.Items.Add(mi);
            }
            if (items.Count > 0)
            {
                menu.Items.Add(new ToolStripSeparator());
                var clear = new ToolStripMenuItem(L.T("Cancella la cronologia delle domande", "Clear the question history"));
                clear.Click += delegate { QuestionHistory.Clear(); histPos = -1; };
                menu.Items.Add(clear);
            }
            menu.Closed += delegate { owner.BeginInvoke((Action)menu.Dispose); };
            Menus.Setup(menu);
            Menus.ShowFrom(menu, Recent);
        }
    }
}
