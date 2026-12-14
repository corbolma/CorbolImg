// Scena del pad Crea: una tela e una lista di elementi (rettangoli, ellissi, tracciati, testo...) descritti in JSON
// dall'assistente. CorbolImg la disegna con GDI+ e la esporta anche in SVG. Claude non produce pixel: "disegna"
// scrivendo la scena, come nella Griglia IA pilota Real-ESRGAN.
// Coordinate in pixel della tela, origine in alto a sinistra. Ogni elemento ha un "id" per poterlo cambiare dopo.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Corbol;

namespace CorbolImg
{
    class Scene
    {
        public const int MinSide = 16, MaxSide = 6000, MaxItems = 3000;

        public int Width = 1920, Height = 1080;
        public object Background = "#ffffff";
        public string Title = "";
        public List<Dictionary<string, object>> Items = new List<Dictionary<string, object>>();

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object> { { "width", Width }, { "height", Height }, { "background", Background } };
            if (!string.IsNullOrEmpty(Title)) d["title"] = Title;
            d["items"] = Items;
            return d;
        }

        public string ToJson() { return AiJson.Json.Serialize(ToDict()); }

        public static Scene FromJson(string json)
        {
            var o = AiJson.Parse(json) as IDictionary<string, object>;
            if (o == null) return null;
            var s = new Scene();
            s.Width = Clamp(SceneVal.Int(o, "width", 1920));
            s.Height = Clamp(SceneVal.Int(o, "height", 1080));
            object bg;
            if (o.TryGetValue("background", out bg)) s.Background = bg;
            s.Title = AiJson.Str(o, "title") ?? "";
            var items = AiJson.Get(o, "items") as IList;
            if (items != null)
                foreach (var it in items)
                {
                    var d = it as Dictionary<string, object>;
                    if (d != null) s.Items.Add(d);
                }
            return s;
        }

        public static int Clamp(int side) { return Math.Max(MinSide, Math.Min(MaxSide, side)); }

        public Dictionary<string, object> ById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return Items.FirstOrDefault(i => string.Equals(AiJson.Str(i, "id"), id, StringComparison.OrdinalIgnoreCase));
        }

        public string NewId(string type)
        {
            string b = string.IsNullOrEmpty(type) ? "item" : type;
            for (int n = 1; ; n++)
            {
                string id = b + n.ToString(CultureInfo.InvariantCulture);
                if (ById(id) == null) return id;
            }
        }

        // Elementi indicati da un'azione: "id", "ids" (lista) o "group"
        public List<Dictionary<string, object>> Select(object action)
        {
            var r = new List<Dictionary<string, object>>();
            string id = AiJson.Str(action, "id");
            var it = ById(id);
            if (it != null) r.Add(it);
            var ids = AiJson.Get(action, "ids") as IList;
            if (ids != null)
                foreach (var x in ids)
                {
                    var i2 = ById(Convert.ToString(x, CultureInfo.InvariantCulture));
                    if (i2 != null && !r.Contains(i2)) r.Add(i2);
                }
            string group = AiJson.Str(action, "group");
            if (!string.IsNullOrEmpty(group))
                foreach (var i3 in Items)
                    if (string.Equals(AiJson.Str(i3, "group"), group, StringComparison.OrdinalIgnoreCase) && !r.Contains(i3)) r.Add(i3);
            return r;
        }
    }

    // Lettura dei valori JSON, con tolleranza (numeri come testo, colori CSS)
    static class SceneVal
    {
        public static double? Num(object v)
        {
            if (v == null) return null;
            if (v is int) return (int)v;
            if (v is long) return (long)v;
            if (v is decimal) return (double)(decimal)v;
            if (v is double) return (double)v;
            if (v is float) return (float)v;
            if (v is bool) return (bool)v ? 1 : 0;
            var s = v as string;
            double d;
            if (s != null && double.TryParse(s.Trim().Replace("px", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            return null;
        }

        public static float F(object o, string key, float def)
        {
            var v = Num(AiJson.Get(o, key));
            return v.HasValue && !double.IsNaN(v.Value) && !double.IsInfinity(v.Value) ? (float)v.Value : def;
        }

        public static int Int(object o, string key, int def)
        {
            var v = Num(AiJson.Get(o, key));
            return v.HasValue ? (int)Math.Round(v.Value) : def;
        }

        public static bool Bool(object o, string key)
        {
            var v = AiJson.Get(o, key);
            if (v is bool) return (bool)v;
            var s = v as string;
            return s != null && (s == "true" || s == "bold" || s == "italic" || s == "yes");
        }

        public static bool IsNone(object v)
        {
            if (v == null) return true;
            var s = v as string;
            if (s == null) return v is bool && !(bool)v;
            s = s.Trim().ToLowerInvariant();
            return s.Length == 0 || s == "none" || s == "transparent";
        }

        public static bool TryColor(object v, out Color c)
        {
            c = Color.Black;
            var s = v as string;
            if (s == null) return false;
            s = s.Trim().ToLowerInvariant();
            if (s == "none" || s == "transparent") { c = Color.Transparent; return true; }
            try
            {
                if (s.StartsWith("#"))
                {
                    string h = s.Substring(1);
                    if (h.Length == 3 || h.Length == 4) h = string.Concat(h.Select(ch => new string(ch, 2)));
                    if (h.Length != 6 && h.Length != 8) return false;
                    int r = Convert.ToInt32(h.Substring(0, 2), 16), g = Convert.ToInt32(h.Substring(2, 2), 16), b = Convert.ToInt32(h.Substring(4, 2), 16);
                    int a = h.Length == 8 ? Convert.ToInt32(h.Substring(6, 2), 16) : 255;
                    c = Color.FromArgb(a, r, g, b);
                    return true;
                }
                if (s.StartsWith("rgb") || s.StartsWith("hsl"))
                {
                    int p = s.IndexOf('('), q = s.LastIndexOf(')');
                    if (p < 0 || q < p) return false;
                    var parts = s.Substring(p + 1, q - p - 1).Replace("/", " ").Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 3) return false;
                    Func<string, double, double> num = (t, full) =>
                    {
                        bool pct = t.EndsWith("%");
                        double x = double.Parse(t.TrimEnd('%').Replace("deg", ""), NumberStyles.Float, CultureInfo.InvariantCulture);
                        return pct ? x / 100 * full : x;
                    };
                    double alpha = parts.Length > 3 ? num(parts[3], 1) : 1;
                    if (alpha > 1) alpha /= 255;
                    int A = (int)Math.Round(Math.Max(0, Math.Min(1, alpha)) * 255);
                    if (s.StartsWith("rgb"))
                    {
                        c = Color.FromArgb(A, B255(num(parts[0], 255)), B255(num(parts[1], 255)), B255(num(parts[2], 255)));
                        return true;
                    }
                    double hh = ((num(parts[0], 360) % 360) + 360) % 360 / 360, ss = num(parts[1], 1), ll = num(parts[2], 1);
                    if (!parts[1].EndsWith("%") && ss > 1) ss /= 100;
                    if (!parts[2].EndsWith("%") && ll > 1) ll /= 100;
                    double q2 = ll < 0.5 ? ll * (1 + ss) : ll + ss - ll * ss, p2 = 2 * ll - q2;
                    Func<double, double> hue = t =>
                    {
                        if (t < 0) t += 1; if (t > 1) t -= 1;
                        if (t < 1.0 / 6) return p2 + (q2 - p2) * 6 * t;
                        if (t < 0.5) return q2;
                        if (t < 2.0 / 3) return p2 + (q2 - p2) * (2.0 / 3 - t) * 6;
                        return p2;
                    };
                    c = Color.FromArgb(A, B255(hue(hh + 1.0 / 3) * 255), B255(hue(hh) * 255), B255(hue(hh - 1.0 / 3) * 255));
                    return true;
                }
                var k = Color.FromName(s.Replace("grey", "gray").Replace(" ", ""));
                if (k.IsKnownColor) { c = Color.FromArgb(k.A, k.R, k.G, k.B); return true; }
            }
            catch { }
            return false;
        }

        static int B255(double v) { return (int)Math.Round(Math.Max(0, Math.Min(255, v))); }

        public static Color Fade(Color c, float opacity)
        {
            return Color.FromArgb((int)Math.Round(c.A * Math.Max(0f, Math.Min(1f, opacity))), c.R, c.G, c.B);
        }

        // Punti: [[x,y],...], [x,y,x,y...] o "x,y x,y"
        public static List<PointF> Points(object v)
        {
            var r = new List<PointF>();
            var nums = new List<float>();
            var s = v as string;
            if (s != null)
            {
                foreach (var t in s.Split(new[] { ' ', ',', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    double d;
                    if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) nums.Add((float)d);
                }
            }
            var l = v as IList;
            if (l != null)
                foreach (var e in l)
                {
                    var pair = e as IList;
                    if (pair != null && pair.Count >= 2)
                    {
                        var x = Num(pair[0]); var y = Num(pair[1]);
                        if (x.HasValue && y.HasValue) r.Add(new PointF((float)x.Value, (float)y.Value));
                    }
                    else if (e is IDictionary<string, object>)
                        r.Add(new PointF(F(e, "x", 0), F(e, "y", 0)));
                    else
                    {
                        var n = Num(e);
                        if (n.HasValue) nums.Add((float)n.Value);
                    }
                }
            for (int i = 0; i + 1 < nums.Count; i += 2) r.Add(new PointF(nums[i], nums[i + 1]));
            return r;
        }
    }

    static class SceneRenderer
    {
        public static readonly string[] Types = { "rect", "ellipse", "circle", "line", "polyline", "polygon", "path", "star", "text", "image" };

        // Disegna la scena alle sue dimensioni; "problems" riceve gli elementi che non si possono disegnare
        public static Bitmap Render(Scene s, List<string> problems)
        {
            var bmp = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                Setup(g);
                g.Clear(Color.Transparent);
                var all = new RectangleF(0, 0, s.Width, s.Height);
                if (!SceneVal.IsNone(s.Background))
                {
                    string err = Paint(g, s.Background, 1f, all, all, b => g.FillRectangle(b, all));
                    if (err != null && problems != null) problems.Add("background: " + err);
                }
                foreach (var it in s.Items)
                {
                    string err;
                    try { err = DrawItem(g, it, s); }
                    catch (Exception ex) { err = ex.Message; }
                    if (err != null && problems != null) problems.Add((AiJson.Str(it, "id") ?? "?") + ": " + err);
                }
            }
            return bmp;
        }

        static void Setup(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            // niente HighQuality: fonderebbe con la correzione gamma e le trasparenze verrebbero più chiare che in SVG e nei browser
            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        }

        public static string TypeOf(object it)
        {
            string t = (AiJson.Str(it, "type") ?? "").Trim().ToLowerInvariant();
            if (t == "rectangle") t = "rect";
            if (t == "polygon" || t == "polyline" || Types.Contains(t)) return t;
            return t;
        }

        // ---------- geometria ----------

        // Tracciato dell'elemento, nelle sue coordinate (prima di rotazione, scala e spostamento)
        public static GraphicsPath BuildPath(object it, out bool open, out string err)
        {
            open = false;
            err = null;
            var fm = (AiJson.Str(it, "fill_rule") ?? "") == "evenodd" ? FillMode.Alternate : FillMode.Winding;
            var p = new GraphicsPath(fm);
            Func<string, float, float> f = (k, d) => SceneVal.F(it, k, d);
            switch (TypeOf(it))
            {
                case "rect":
                case "image":
                    {
                        float x = f("x", 0), y = f("y", 0), w = f("width", f("w", 0)), h = f("height", f("h", 0)), r = f("r", f("rx", 0));
                        if (TypeOf(it) == "image" && (w <= 0 || h <= 0))
                        {
                            // senza misure: quelle dell'immagine
                            string ierr;
                            var bmp = SceneImages.Get(it, out ierr);
                            if (bmp == null) { err = ierr; break; }
                            if (w <= 0) w = bmp.Width;
                            if (h <= 0) h = bmp.Height;
                        }
                        if (w < 0) { x += w; w = -w; }
                        if (h < 0) { y += h; h = -h; }
                        if (w <= 0 || h <= 0) { err = "width and height must be > 0"; break; }
                        r = Math.Min(r, Math.Min(w, h) / 2);
                        if (r <= 0.01f) p.AddRectangle(new RectangleF(x, y, w, h));
                        else
                        {
                            float d = r * 2;
                            p.AddArc(x, y, d, d, 180, 90);
                            p.AddArc(x + w - d, y, d, d, 270, 90);
                            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
                            p.AddArc(x, y + h - d, d, d, 90, 90);
                            p.CloseFigure();
                        }
                        break;
                    }
                case "ellipse":
                case "circle":
                    {
                        float cx = f("cx", f("x", 0)), cy = f("cy", f("y", 0)), r = f("r", 0), rx = f("rx", r), ry = f("ry", r);
                        if (rx <= 0 || ry <= 0) { err = "radius must be > 0"; break; }
                        p.AddEllipse(cx - rx, cy - ry, rx * 2, ry * 2);
                        break;
                    }
                case "line":
                    p.AddLine(f("x1", 0), f("y1", 0), f("x2", 0), f("y2", 0));
                    open = true;
                    break;
                case "polyline":
                case "polygon":
                    {
                        var pts = SceneVal.Points(AiJson.Get(it, "points"));
                        if (pts.Count < 2) { err = "points needs at least 2 points"; break; }
                        p.AddLines(pts.ToArray());
                        if (TypeOf(it) == "polygon") p.CloseFigure(); else open = true;
                        break;
                    }
                case "path":
                    {
                        string d = AiJson.Str(it, "d");
                        if (string.IsNullOrWhiteSpace(d)) { err = "path needs \"d\""; break; }
                        try { SvgPath.Add(p, d); } catch (Exception ex) { err = "bad path data: " + ex.Message; }
                        open = p.PointCount > 0 && !AllClosed(p);
                        break;
                    }
                case "star":
                    {
                        float cx = f("cx", 0), cy = f("cy", 0), r = f("r", 0), r2 = f("r2", r * 0.45f);
                        int n = Math.Max(3, Math.Min(64, SceneVal.Int(it, "points", 5)));
                        if (r <= 0) { err = "radius must be > 0"; break; }
                        var pts = new PointF[n * 2];
                        for (int i = 0; i < n * 2; i++)
                        {
                            double a = -Math.PI / 2 + i * Math.PI / n, rr = i % 2 == 0 ? r : r2;
                            pts[i] = new PointF(cx + (float)(rr * Math.Cos(a)), cy + (float)(rr * Math.Sin(a)));
                        }
                        p.AddPolygon(pts);
                        break;
                    }
                case "text":
                    err = AddText(p, it);
                    break;
                default:
                    err = "unknown type \"" + AiJson.Str(it, "type") + "\" (use " + string.Join(", ", Types) + ")";
                    break;
            }
            if (err == null && p.PointCount == 0) err = "nothing to draw";
            if (err != null) { p.Dispose(); return null; }
            return p;
        }

        static bool AllClosed(GraphicsPath p)
        {
            var t = p.PathTypes;
            bool closed = true;
            for (int i = 0; i < t.Length; i++)
            {
                bool last = i == t.Length - 1 || (t[i + 1] & 7) == 0;
                if (last && (t[i] & 0x80) == 0) closed = false;
            }
            return closed;
        }

        // Testo: x,y = punto di partenza sulla linea di base (come in SVG); align start/middle/end; width = a capo automatico
        static string AddText(GraphicsPath p, object it)
        {
            string text = AiJson.Str(it, "text");
            if (string.IsNullOrEmpty(text)) return "text needs \"text\"";
            float size = Math.Max(1f, SceneVal.F(it, "size", SceneVal.F(it, "font_size", 48)));
            var style = FontStyle.Regular;
            string weight = (AiJson.Str(it, "weight") ?? AiJson.Str(it, "font_weight") ?? "").ToLowerInvariant();
            if (SceneVal.Bool(it, "bold") || weight == "bold" || weight == "black" || weight == "semibold" || (SceneVal.Num(weight) ?? 0) >= 600) style |= FontStyle.Bold;
            if (SceneVal.Bool(it, "italic") || (AiJson.Str(it, "style") ?? "") == "italic") style |= FontStyle.Italic;
            if (SceneVal.Bool(it, "underline")) style |= FontStyle.Underline;
            FontFamily ff = null;
            string name = AiJson.Str(it, "font") ?? AiJson.Str(it, "font_family") ?? "Segoe UI";
            foreach (var n in name.Split(',').Select(x => x.Trim().Trim('\'', '"')).Concat(new[] { "Segoe UI" }))
            {
                string nn = n.ToLowerInvariant() == "sans-serif" ? "Segoe UI" : n.ToLowerInvariant() == "serif" ? "Georgia" : n.ToLowerInvariant() == "monospace" ? "Consolas" : n;
                try { ff = new FontFamily(nn); if (!ff.IsStyleAvailable(style)) { if (ff.IsStyleAvailable(FontStyle.Regular)) style = FontStyle.Regular; else { ff.Dispose(); ff = null; continue; } } break; }
                catch { ff = null; }
            }
            if (ff == null) return "no usable font";
            using (ff)
            using (var sf = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                float x = SceneVal.F(it, "x", 0), y = SceneVal.F(it, "y", 0), w = SceneVal.F(it, "width", 0);
                string align = (AiJson.Str(it, "align") ?? AiJson.Str(it, "anchor") ?? AiJson.Str(it, "text_anchor") ?? "start").ToLowerInvariant();
                bool wrap = w > 0;
                if (!wrap) { sf.FormatFlags |= StringFormatFlags.NoWrap; w = 100000; }
                float left;
                if (align == "middle" || align == "center") { sf.Alignment = StringAlignment.Center; left = x - w / 2; }
                else if (align == "end" || align == "right") { sf.Alignment = StringAlignment.Far; left = x - w; }
                else { sf.Alignment = StringAlignment.Near; left = x; }
                sf.Trimming = StringTrimming.None;
                float ascent = size * ff.GetCellAscent(style) / ff.GetEmHeight(style);
                p.AddString(text.Replace("\\n", "\n"), ff, (int)style, size, new RectangleF(left, y - ascent, w, 100000), sf);
            }
            return null;
        }

        // Rotazione, scala e spostamento dell'elemento: rotate (gradi, attorno al centro o a "origin"), scale, translate [dx,dy]
        public static Matrix Transform(object it, RectangleF bounds)
        {
            float rot = SceneVal.F(it, "rotate", 0);
            float sx = 1, sy = 1;
            var sc = AiJson.Get(it, "scale");
            var scl = sc as IList;
            if (scl != null && scl.Count >= 2) { sx = (float)(SceneVal.Num(scl[0]) ?? 1); sy = (float)(SceneVal.Num(scl[1]) ?? 1); }
            else if (SceneVal.Num(sc).HasValue) sx = sy = (float)SceneVal.Num(sc).Value;
            string flip = (AiJson.Str(it, "flip") ?? "").ToLowerInvariant();
            if (flip.Contains("h")) sx = -sx;
            if (flip.Contains("v")) sy = -sy;
            float tx = 0, ty = 0;
            var tr = SceneVal.Points(AiJson.Get(it, "translate"));
            if (tr.Count > 0) { tx = tr[0].X; ty = tr[0].Y; }
            if (rot == 0 && sx == 1 && sy == 1 && tx == 0 && ty == 0) return null;
            var o = SceneVal.Points(AiJson.Get(it, "origin"));
            var c = o.Count > 0 ? o[0] : new PointF(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
            var m = new Matrix();
            m.Translate(-c.X, -c.Y, MatrixOrder.Append);
            m.Scale(sx, sy, MatrixOrder.Append);
            m.Rotate(rot, MatrixOrder.Append);
            m.Translate(c.X + tx, c.Y + ty, MatrixOrder.Append);
            return m;
        }

        // ---------- colori e sfumature ----------

        class Stop { public float At; public Color C; }

        static List<Stop> Stops(object spec, float opacity, out string err)
        {
            err = null;
            var r = new List<Stop>();
            var l = AiJson.Get(spec, "stops") as IList ?? AiJson.Get(spec, "colors") as IList;
            if (l == null || l.Count == 0) { err = "gradient needs \"stops\""; return null; }
            for (int i = 0; i < l.Count; i++)
            {
                object e = l[i], col = e;
                float at = l.Count == 1 ? 0 : (float)i / (l.Count - 1);
                var pair = e as IList;
                if (pair != null && pair.Count >= 2) { at = (float)(SceneVal.Num(pair[0]) ?? at); col = pair[1]; }
                else if (e is IDictionary<string, object>) { at = SceneVal.F(e, "offset", SceneVal.F(e, "at", at)); col = AiJson.Get(e, "color"); }
                if (at > 1) at /= 100;
                Color c;
                if (!SceneVal.TryColor(col, out c)) { err = "bad color in stops: " + Convert.ToString(col, CultureInfo.InvariantCulture); return null; }
                r.Add(new Stop { At = Math.Max(0, Math.Min(1, at)), C = SceneVal.Fade(c, opacity) });
            }
            return r.OrderBy(s => s.At).ToList();
        }

        static ColorBlend Blend(List<Stop> stops, Func<float, float> map)
        {
            var cols = new List<Color>();
            var pos = new List<float>();
            cols.Add(stops[0].C); pos.Add(0);
            foreach (var s in stops) { cols.Add(s.C); pos.Add(Math.Max(pos[pos.Count - 1], map(s.At))); }
            cols.Add(stops[stops.Count - 1].C); pos.Add(1);
            for (int i = 0; i < pos.Count; i++) pos[i] = Math.Min(1, pos[i]);
            return new ColorBlend { Colors = cols.ToArray(), Positions = pos.ToArray() };
        }

        // Colore o sfumatura ("linear" / "radial"): chiama paint con il pennello; null = tutto bene, altrimenti l'errore
        public static string Paint(Graphics g, object spec, float opacity, RectangleF bounds, RectangleF canvas, Action<Brush> paint)
        {
            Color c;
            if (spec is string)
            {
                if (!SceneVal.TryColor(spec, out c)) return "bad color \"" + spec + "\"";
                using (var b = new SolidBrush(SceneVal.Fade(c, opacity))) paint(b);
                return null;
            }
            if (!(spec is IDictionary<string, object>)) return "fill/stroke must be a color or a gradient";
            string type = (AiJson.Str(spec, "type") ?? "linear").ToLowerInvariant();
            string err;
            var stops = Stops(spec, opacity, out err);
            if (stops == null) return err;
            if (stops.Count == 1)
            {
                using (var b = new SolidBrush(stops[0].C)) paint(b);
                return null;
            }
            if (type.StartsWith("radial"))
            {
                float r = SceneVal.F(spec, "r", Math.Max(bounds.Width, bounds.Height) / 2);
                float cx = SceneVal.F(spec, "cx", bounds.X + bounds.Width / 2), cy = SceneVal.F(spec, "cy", bounds.Y + bounds.Height / 2);
                float rx = SceneVal.F(spec, "rx", r), ry = SceneVal.F(spec, "ry", r);
                if (rx <= 0 || ry <= 0) return "radial gradient radius must be > 0";
                // fuori dal cerchio della sfumatura resta il colore finale
                using (var outer = new SolidBrush(stops[stops.Count - 1].C)) paint(outer);
                using (var ep = new GraphicsPath())
                {
                    ep.AddEllipse(cx - rx, cy - ry, rx * 2, ry * 2);
                    using (var b = new PathGradientBrush(ep))
                    {
                        b.CenterPoint = new PointF(cx, cy);
                        // nel PathGradientBrush 0 è il bordo e 1 il centro
                        var rev = stops.Select(s => new Stop { At = 1 - s.At, C = s.C }).OrderBy(s => s.At).ToList();
                        b.InterpolationColors = Blend(rev, t => t);
                        b.WrapMode = WrapMode.Clamp;
                        paint(b);
                    }
                }
                return null;
            }
            // lineare: da (x1,y1) a (x2,y2), o "angle" in gradi sul riquadro dell'elemento (0 = da sinistra a destra, 90 = dall'alto in basso)
            PointF a, z;
            if (AiJson.Get(spec, "x1") != null || AiJson.Get(spec, "x2") != null || AiJson.Get(spec, "y1") != null || AiJson.Get(spec, "y2") != null)
            {
                a = new PointF(SceneVal.F(spec, "x1", bounds.Left), SceneVal.F(spec, "y1", bounds.Top));
                z = new PointF(SceneVal.F(spec, "x2", bounds.Left), SceneVal.F(spec, "y2", bounds.Bottom));
            }
            else
            {
                double ang = SceneVal.F(spec, "angle", 90) * Math.PI / 180;
                float hx = (float)Math.Cos(ang), hy = (float)Math.Sin(ang);
                float half = (Math.Abs(hx) * bounds.Width + Math.Abs(hy) * bounds.Height) / 2;
                var mid = new PointF(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
                a = new PointF(mid.X - hx * half, mid.Y - hy * half);
                z = new PointF(mid.X + hx * half, mid.Y + hy * half);
            }
            float dx = z.X - a.X, dy = z.Y - a.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f)
            {
                using (var b = new SolidBrush(stops[stops.Count - 1].C)) paint(b);
                return null;
            }
            // Il pennello GDI+ si ripete oltre gli estremi: si allungano gli estremi oltre la tela, così fuori resta il colore finale
            float ux = dx / len, uy = dy / len;
            float ext = (float)(Math.Sqrt(canvas.Width * canvas.Width + canvas.Height * canvas.Height) + Math.Sqrt(bounds.Width * bounds.Width + bounds.Height * bounds.Height)
                         + Math.Abs(a.X) + Math.Abs(a.Y) + 10);
            var A = new PointF(a.X - ux * ext, a.Y - uy * ext);
            var Z = new PointF(z.X + ux * ext, z.Y + uy * ext);
            float total = len + 2 * ext;
            using (var b = new LinearGradientBrush(A, Z, stops[0].C, stops[stops.Count - 1].C))
            {
                b.InterpolationColors = Blend(stops, t => (ext + t * len) / total);
                paint(b);
            }
            return null;
        }

        static Pen MakePen(Brush b, float width, object it)
        {
            var pen = new Pen(b, Math.Max(0.1f, width));
            string cap = (AiJson.Str(it, "linecap") ?? "round").ToLowerInvariant();
            var lc = cap == "butt" ? LineCap.Flat : cap == "square" ? LineCap.Square : LineCap.Round;
            pen.StartCap = pen.EndCap = lc;
            pen.DashCap = lc == LineCap.Round ? DashCap.Round : DashCap.Flat;
            string join = (AiJson.Str(it, "linejoin") ?? "round").ToLowerInvariant();
            pen.LineJoin = join == "miter" ? LineJoin.Miter : join == "bevel" ? LineJoin.Bevel : LineJoin.Round;
            var dash = AiJson.Get(it, "dash");
            float[] pat = null;
            var dl = dash as IList;
            if (dl != null && dl.Count >= 2) pat = dl.Cast<object>().Select(x => (float)Math.Max(0.1, SceneVal.Num(x) ?? 1)).ToArray();
            else if ((dash as string) == "dashed") pat = new[] { width * 3, width * 2 };
            else if ((dash as string) == "dotted") pat = new[] { 0.1f, width * 2 };
            if (pat != null)
            {
                // in GDI+ il tratteggio è in multipli dello spessore
                pen.DashPattern = pat.Select(x => Math.Max(0.01f, x / Math.Max(0.1f, width))).ToArray();
            }
            return pen;
        }

        // ---------- disegno di un elemento ----------

        static string DrawItem(Graphics g, Dictionary<string, object> it, Scene s)
        {
            if (SceneVal.Bool(it, "hidden")) return null;
            bool open;
            string err;
            var path = BuildPath(it, out open, out err);
            if (path == null) return err;
            using (path)
            {
                var b = path.GetBounds();
                var canvas = new RectangleF(0, 0, s.Width, s.Height);
                float op = SceneVal.F(it, "opacity", 1);
                if (op > 1) op /= 100;
                object fill = AiJson.Get(it, "fill"), stroke = AiJson.Get(it, "stroke");
                bool isText = TypeOf(it) == "text";
                string problem = null;
                Bitmap photo = null;
                if (TypeOf(it) == "image")
                {
                    // foto da file: si disegna lei al posto del riempimento (che fa solo da sagoma per l'ombra)
                    photo = SceneImages.Get(it, out problem);
                    if (photo == null) return problem;
                    fill = "#000000";
                }
                else if (fill == null && stroke == null) { if (open) stroke = "#000000"; else fill = "#000000"; }
                if (SceneVal.IsNone(fill) || (TypeOf(it) == "line")) fill = null;
                if (SceneVal.IsNone(stroke)) stroke = null;
                float sw = SceneVal.F(it, "stroke_width", SceneVal.F(it, "width_stroke", isText ? 1 : 2));
                Action<Graphics> shape = tg =>
                {
                    if (photo != null)
                    {
                        var st = tg.Save();
                        tg.SetClip(path, CombineMode.Intersect);
                        tg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        using (var ia = new ImageAttributes())
                        {
                            ia.SetWrapMode(WrapMode.TileFlipXY);
                            if (op < 1) ia.SetColorMatrix(new ColorMatrix { Matrix33 = Math.Max(0, op) });
                            tg.DrawImage(photo, new[] { new PointF(b.Left, b.Top), new PointF(b.Right, b.Top), new PointF(b.Left, b.Bottom) },
                                         new RectangleF(0, 0, photo.Width, photo.Height), GraphicsUnit.Pixel, ia);
                        }
                        tg.Restore(st);
                    }
                    else if (fill != null) problem = problem ?? Paint(tg, fill, op, b, canvas, br => tg.FillPath(br, path));
                    if (stroke != null) problem = problem ?? Paint(tg, stroke, op, b, canvas, br => { using (var pen = MakePen(br, sw, it)) tg.DrawPath(pen, path); });
                };
                using (var m = Transform(it, b))
                {
                    var sh = AiJson.Get(it, "shadow");
                    if (sh != null && !SceneVal.IsNone(sh))
                    {
                        Color sc;
                        if (!SceneVal.TryColor(AiJson.Get(sh, "color") ?? "#00000066", out sc)) sc = Color.FromArgb(102, 0, 0, 0);
                        sc = SceneVal.Fade(sc, op);
                        float sdx = SceneVal.F(sh, "dx", 6), sdy = SceneVal.F(sh, "dy", 6), sblur = SceneVal.F(sh, "blur", 12);
                        Layer(g, s, m, sblur, sdx, sdy, tg =>
                        {
                            using (var br = new SolidBrush(sc))
                            {
                                if (fill != null) tg.FillPath(br, path);
                                if (stroke != null) using (var pen = MakePen(br, sw, it)) tg.DrawPath(pen, path);
                            }
                        });
                    }
                    Layer(g, s, m, SceneVal.F(it, "blur", 0), 0, 0, shape);
                }
                return problem;
            }
        }

        // Disegna direttamente o, con la sfocatura, su un livello ridotto che si sfoca e si riporta sulla tela
        static void Layer(Graphics g, Scene s, Matrix m, float blur, float dx, float dy, Action<Graphics> paint)
        {
            if (blur < 0.75f)
            {
                var st = g.Save();
                g.TranslateTransform(dx, dy);
                if (m != null) g.MultiplyTransform(m);
                paint(g);
                g.Restore(st);
                return;
            }
            blur = Math.Min(blur, 400);
            float k = Math.Max(1f, blur / 4f);                     // riduzione del livello
            int radius = Math.Max(1, (int)Math.Round(blur / k / 2)); // raggio del box blur sul livello ridotto
            int pad = radius * 3 + 2;
            int w = (int)Math.Ceiling(s.Width / k) + pad * 2, h = (int)Math.Ceiling(s.Height / k) + pad * 2;
            using (var tmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            {
                using (var tg = Graphics.FromImage(tmp))
                {
                    Setup(tg);
                    tg.TranslateTransform(pad, pad);
                    tg.ScaleTransform(1 / k, 1 / k);
                    tg.TranslateTransform(dx, dy);
                    if (m != null) tg.MultiplyTransform(m);
                    paint(tg);
                }
                BoxBlur(tmp, radius, 3);
                var st = g.Save();
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                using (var ia = new ImageAttributes())
                {
                    ia.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(tmp, new Rectangle((int)Math.Round(-pad * k), (int)Math.Round(-pad * k), (int)Math.Round(w * k), (int)Math.Round(h * k)),
                                0, 0, w, h, GraphicsUnit.Pixel, ia);
                }
                g.Restore(st);
            }
        }

        // Sfocatura a scatola ripetuta (approssima una gaussiana), su pixel premoltiplicati
        static void BoxBlur(Bitmap bmp, int r, int passes)
        {
            int w = bmp.Width, h = bmp.Height;
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
            try
            {
                var px = new int[w * h];
                Marshal.Copy(data.Scan0, px, 0, px.Length);
                var tmp = new int[px.Length];
                for (int p = 0; p < passes; p++)
                {
                    BlurLine(px, tmp, w, h, r, 1, w);   // righe
                    BlurLine(tmp, px, h, w, r, w, 1);   // colonne
                }
                Marshal.Copy(px, 0, data.Scan0, px.Length);
            }
            finally { bmp.UnlockBits(data); }
        }

        // len pixel per linea, lines linee; step = distanza tra pixel della linea, lineStep = tra linee
        static void BlurLine(int[] src, int[] dst, int len, int lines, int r, int step, int lineStep)
        {
            int div = r * 2 + 1;
            for (int l = 0; l < lines; l++)
            {
                int start = l * lineStep;
                int sa = 0, sr = 0, sg = 0, sb = 0;
                for (int i = -r; i <= r; i++)
                {
                    int v = src[start + Math.Max(0, Math.Min(len - 1, i)) * step];
                    sa += (v >> 24) & 255; sr += (v >> 16) & 255; sg += (v >> 8) & 255; sb += v & 255;
                }
                for (int i = 0; i < len; i++)
                {
                    dst[start + i * step] = ((sa / div) << 24) | ((sr / div) << 16) | ((sg / div) << 8) | (sb / div);
                    int vo = src[start + Math.Max(0, i - r) * step], vi = src[start + Math.Min(len - 1, i + r + 1) * step];
                    sa += ((vi >> 24) & 255) - ((vo >> 24) & 255);
                    sr += ((vi >> 16) & 255) - ((vo >> 16) & 255);
                    sg += ((vi >> 8) & 255) - ((vo >> 8) & 255);
                    sb += (vi & 255) - (vo & 255);
                }
            }
        }

        // ---------- SVG ----------

        public static string ToSvg(Scene s)
        {
            var defs = new StringBuilder();
            var body = new StringBuilder();
            int n = 0;
            var all = new RectangleF(0, 0, s.Width, s.Height);
            if (!SceneVal.IsNone(s.Background))
                body.Append("<rect width=\"").Append(s.Width).Append("\" height=\"").Append(s.Height).Append("\"").Append(SvgPaint("fill", s.Background, all, defs, ref n)).Append("/>\n");
            foreach (var it in s.Items)
            {
                if (SceneVal.Bool(it, "hidden")) continue;
                bool open;
                string err;
                var path = BuildPath(it, out open, out err);
                if (path == null) continue;
                using (path)
                {
                    var b = path.GetBounds();
                    object fill = AiJson.Get(it, "fill"), stroke = AiJson.Get(it, "stroke");
                    if (TypeOf(it) == "image")
                    {
                        // foto: <image> incorporata in PNG (con i ritocchi), ritagliata dagli angoli arrotondati, più l'eventuale contorno
                        string ierr;
                        var bmp = SceneImages.Get(it, out ierr);
                        if (bmp == null) continue;
                        body.Append("<g");
                        string gid = AiJson.Str(it, "id");
                        if (!string.IsNullOrEmpty(gid)) body.Append(" id=\"").Append(Esc(gid)).Append("\"");
                        body.Append(CommonAttrs(it, b, defs, ref n)).Append(">");
                        string clip = "";
                        if (SceneVal.F(it, "r", SceneVal.F(it, "rx", 0)) > 0.01f)
                        {
                            string cid = "c" + (++n);
                            defs.Append("<clipPath id=\"").Append(cid).Append("\"><path d=\"").Append(PathData(path)).Append("\"/></clipPath>\n");
                            clip = " clip-path=\"url(#" + cid + ")\"";
                        }
                        body.Append("<image x=\"").Append(N(b.X)).Append("\" y=\"").Append(N(b.Y)).Append("\" width=\"").Append(N(b.Width)).Append("\" height=\"").Append(N(b.Height))
                            .Append("\" preserveAspectRatio=\"none\"").Append(clip).Append(" href=\"data:image/png;base64,").Append(Png64(bmp)).Append("\"/>");
                        if (!SceneVal.IsNone(stroke))
                            body.Append("<path d=\"").Append(PathData(path)).Append("\" fill=\"none\"").Append(StrokeAttrs(it, stroke, b, defs, ref n)).Append("/>");
                        body.Append("</g>\n");
                        continue;
                    }
                    bool isText = TypeOf(it) == "text";
                    if (fill == null && stroke == null) { if (open) stroke = "#000000"; else fill = "#000000"; }
                    if (SceneVal.IsNone(fill) || TypeOf(it) == "line") fill = null;
                    if (SceneVal.IsNone(stroke)) stroke = null;
                    body.Append("<path");
                    string id = AiJson.Str(it, "id");
                    if (!string.IsNullOrEmpty(id)) body.Append(" id=\"").Append(Esc(id)).Append("\"");
                    body.Append(" d=\"").Append(PathData(path)).Append("\"");
                    if (path.FillMode == FillMode.Alternate) body.Append(" fill-rule=\"evenodd\"");
                    body.Append(fill != null ? SvgPaint("fill", fill, b, defs, ref n) : " fill=\"none\"");
                    if (stroke != null) body.Append(StrokeAttrs(it, stroke, b, defs, ref n));
                    body.Append(CommonAttrs(it, b, defs, ref n));
                    body.Append("/>\n");
                }
            }
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
            sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"").Append(s.Width).Append("\" height=\"").Append(s.Height)
              .Append("\" viewBox=\"0 0 ").Append(s.Width).Append(" ").Append(s.Height).Append("\">\n");
            if (!string.IsNullOrEmpty(s.Title)) sb.Append("<title>").Append(Esc(s.Title)).Append("</title>\n");
            if (defs.Length > 0) sb.Append("<defs>\n").Append(defs).Append("</defs>\n");
            sb.Append(body).Append("</svg>\n");
            return sb.ToString();
        }

        static string StrokeAttrs(object it, object stroke, RectangleF b, StringBuilder defs, ref int n)
        {
            var sb = new StringBuilder();
            bool isText = TypeOf(it) == "text";
            float sw = SceneVal.F(it, "stroke_width", SceneVal.F(it, "width_stroke", isText ? 1 : 2));
            sb.Append(SvgPaint("stroke", stroke, b, defs, ref n)).Append(" stroke-width=\"").Append(N(sw)).Append("\"");
            string cap = (AiJson.Str(it, "linecap") ?? "round").ToLowerInvariant(), join = (AiJson.Str(it, "linejoin") ?? "round").ToLowerInvariant();
            sb.Append(" stroke-linecap=\"").Append(cap == "butt" || cap == "square" ? cap : "round").Append("\"");
            sb.Append(" stroke-linejoin=\"").Append(join == "miter" || join == "bevel" ? join : "round").Append("\"");
            var dl = AiJson.Get(it, "dash") as IList;
            if (dl != null && dl.Count >= 2) sb.Append(" stroke-dasharray=\"").Append(string.Join(" ", dl.Cast<object>().Select(x => N((float)(SceneVal.Num(x) ?? 1))))).Append("\"");
            else if ((AiJson.Get(it, "dash") as string) == "dashed") sb.Append(" stroke-dasharray=\"").Append(N(sw * 3)).Append(" ").Append(N(sw * 2)).Append("\"");
            else if ((AiJson.Get(it, "dash") as string) == "dotted") sb.Append(" stroke-dasharray=\"0.1 ").Append(N(sw * 2)).Append("\"");
            return sb.ToString();
        }

        // Trasparenza, sfocatura/ombra (filtro) e trasformazione dell'elemento
        static string CommonAttrs(object it, RectangleF b, StringBuilder defs, ref int n)
        {
            var sb = new StringBuilder();
            float op = SceneVal.F(it, "opacity", 1);
            if (op > 1) op /= 100;
            if (op < 1) sb.Append(" opacity=\"").Append(N(op)).Append("\"");
            float blur = SceneVal.F(it, "blur", 0);
            var sh = AiJson.Get(it, "shadow");
            if (blur >= 0.75f || (sh != null && !SceneVal.IsNone(sh)))
            {
                string fid = "f" + (++n);
                defs.Append("<filter id=\"").Append(fid).Append("\" x=\"-50%\" y=\"-50%\" width=\"200%\" height=\"200%\">");
                if (sh != null && !SceneVal.IsNone(sh))
                {
                    Color sc;
                    if (!SceneVal.TryColor(AiJson.Get(sh, "color") ?? "#00000066", out sc)) sc = Color.FromArgb(102, 0, 0, 0);
                    defs.Append("<feDropShadow dx=\"").Append(N(SceneVal.F(sh, "dx", 6))).Append("\" dy=\"").Append(N(SceneVal.F(sh, "dy", 6)))
                        .Append("\" stdDeviation=\"").Append(N(SceneVal.F(sh, "blur", 12) / 2)).Append("\" flood-color=\"").Append(Hex(sc))
                        .Append("\" flood-opacity=\"").Append(N(sc.A / 255f)).Append("\"/>");
                }
                if (blur >= 0.75f) defs.Append("<feGaussianBlur stdDeviation=\"").Append(N(blur / 2)).Append("\"/>");
                defs.Append("</filter>\n");
                sb.Append(" filter=\"url(#").Append(fid).Append(")\"");
            }
            using (var m = Transform(it, b))
                if (m != null)
                {
                    var e = m.Elements;
                    sb.Append(" transform=\"matrix(").Append(string.Join(" ", e.Select(N))).Append(")\"");
                }
            return sb.ToString();
        }

        static string Png64(Bitmap bmp)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                return Convert.ToBase64String(ms.ToArray());
            }
        }

        static string SvgPaint(string attr, object spec, RectangleF bounds, StringBuilder defs, ref int n)
        {
            Color c;
            if (spec is string)
            {
                if (!SceneVal.TryColor(spec, out c)) c = Color.Black;
                string r = " " + attr + "=\"" + Hex(c) + "\"";
                if (c.A < 255) r += " " + attr + "-opacity=\"" + N(c.A / 255f) + "\"";
                return r;
            }
            string err;
            var stops = Stops(spec, 1, out err);
            if (stops == null) return " " + attr + "=\"#000000\"";
            string id = "g" + (++n);
            string type = (AiJson.Str(spec, "type") ?? "linear").ToLowerInvariant();
            if (type.StartsWith("radial"))
            {
                float r = SceneVal.F(spec, "r", Math.Max(bounds.Width, bounds.Height) / 2);
                float rx = SceneVal.F(spec, "rx", r), ry = SceneVal.F(spec, "ry", r);
                float cx = SceneVal.F(spec, "cx", bounds.X + bounds.Width / 2), cy = SceneVal.F(spec, "cy", bounds.Y + bounds.Height / 2);
                defs.Append("<radialGradient id=\"").Append(id).Append("\" gradientUnits=\"userSpaceOnUse\" cx=\"").Append(N(cx)).Append("\" cy=\"").Append(N(cy))
                    .Append("\" r=\"").Append(N(rx)).Append("\"");
                if (Math.Abs(rx - ry) > 0.01f && rx > 0)
                    defs.Append(" gradientTransform=\"translate(").Append(N(cx)).Append(" ").Append(N(cy)).Append(") scale(1 ").Append(N(ry / rx)).Append(") translate(")
                        .Append(N(-cx)).Append(" ").Append(N(-cy)).Append(")\"");
                defs.Append(">");
            }
            else
            {
                PointF a, z;
                if (AiJson.Get(spec, "x1") != null || AiJson.Get(spec, "x2") != null || AiJson.Get(spec, "y1") != null || AiJson.Get(spec, "y2") != null)
                {
                    a = new PointF(SceneVal.F(spec, "x1", bounds.Left), SceneVal.F(spec, "y1", bounds.Top));
                    z = new PointF(SceneVal.F(spec, "x2", bounds.Left), SceneVal.F(spec, "y2", bounds.Bottom));
                }
                else
                {
                    double ang = SceneVal.F(spec, "angle", 90) * Math.PI / 180;
                    float hx = (float)Math.Cos(ang), hy = (float)Math.Sin(ang);
                    float half = (Math.Abs(hx) * bounds.Width + Math.Abs(hy) * bounds.Height) / 2;
                    var mid = new PointF(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
                    a = new PointF(mid.X - hx * half, mid.Y - hy * half);
                    z = new PointF(mid.X + hx * half, mid.Y + hy * half);
                }
                defs.Append("<linearGradient id=\"").Append(id).Append("\" gradientUnits=\"userSpaceOnUse\" x1=\"").Append(N(a.X)).Append("\" y1=\"").Append(N(a.Y))
                    .Append("\" x2=\"").Append(N(z.X)).Append("\" y2=\"").Append(N(z.Y)).Append("\">");
            }
            foreach (var st in stops)
            {
                defs.Append("<stop offset=\"").Append(N(st.At)).Append("\" stop-color=\"").Append(Hex(st.C)).Append("\"");
                if (st.C.A < 255) defs.Append(" stop-opacity=\"").Append(N(st.C.A / 255f)).Append("\"");
                defs.Append("/>");
            }
            defs.Append(type.StartsWith("radial") ? "</radialGradient>\n" : "</linearGradient>\n");
            return " " + attr + "=\"url(#" + id + ")\"";
        }

        static string PathData(GraphicsPath p)
        {
            var sb = new StringBuilder();
            var pts = p.PathPoints;
            var t = p.PathTypes;
            for (int i = 0; i < pts.Length; i++)
            {
                int kind = t[i] & 7;
                if (kind == 0) sb.Append('M').Append(N(pts[i].X)).Append(' ').Append(N(pts[i].Y));
                else if (kind == 1) sb.Append('L').Append(N(pts[i].X)).Append(' ').Append(N(pts[i].Y));
                else if (kind == 3 && i + 2 < pts.Length)
                {
                    sb.Append('C').Append(N(pts[i].X)).Append(' ').Append(N(pts[i].Y)).Append(' ')
                      .Append(N(pts[i + 1].X)).Append(' ').Append(N(pts[i + 1].Y)).Append(' ')
                      .Append(N(pts[i + 2].X)).Append(' ').Append(N(pts[i + 2].Y));
                    i += 2;
                }
                if ((t[i] & 0x80) != 0) sb.Append('Z');
            }
            return sb.ToString();
        }

        static string N(float v) { return Math.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture); }
        static string Hex(Color c) { return "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2"); }
        static string Esc(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;"); }
    }

    // Foto degli elementi "image": si leggono dal file una volta (con le rotazioni non salvate del visualizzatore,
    // "quarter_turns") e si tengono in memoria, insieme alla versione con i ritocchi ("edits", gli stessi della Griglia IA).
    // Solo i file aperti dall'utente: chi aggiunge un elemento "image" (il pad Crea) controlla "src".
    static class SceneImages
    {
        class Entry { public string Key; public Bitmap Bmp; }
        static readonly List<Entry> cache = new List<Entry>();   // le più recenti in fondo
        const int Keep = 4;

        static Bitmap Find(string key)
        {
            var e = cache.FirstOrDefault(x => x.Key == key);
            if (e == null) return null;
            cache.Remove(e);
            cache.Add(e);
            return e.Bmp;
        }

        static void Store(string key, Bitmap bmp)
        {
            cache.Add(new Entry { Key = key, Bmp = bmp });
            while (cache.Count > Keep) { cache[0].Bmp.Dispose(); cache.RemoveAt(0); }
        }

        public static Bitmap Original(string src, int turns, out string err)
        {
            err = null;
            if (string.IsNullOrEmpty(src)) { err = "image needs \"src\""; return null; }
            string key = "O|" + src + "|" + turns;
            var b = Find(key);
            if (b != null) return b;
            try
            {
                b = Imaging.ToGdi(Imaging.Load(src));
                ViewerForm.ApplyTurns(b, turns);
            }
            catch (Exception ex) { err = "cannot read the image file (" + ex.Message + ")"; return null; }
            Store(key, b);
            return b;
        }

        // Foto con i ritocchi; err non nullo anche quando la foto c'è ma un ritocco non è valido (quello si salta)
        public static Bitmap Get(object it, out string err)
        {
            string src = AiJson.Str(it, "src");
            int turns = SceneVal.Int(it, "quarter_turns", 0);
            var orig = Original(src, turns, out err);
            if (orig == null) return null;
            var list = AiJson.Get(it, "edits") as IList;
            if (list == null || list.Count == 0) return orig;
            string key = "E|" + src + "|" + turns + "|" + AiJson.Json.Serialize(list);
            var done = Find(key);
            var ops = new List<EditOp>();
            var bad = new List<string>();
            for (int i = 0; i < list.Count; i++)
            {
                string perr;
                var op = ImageEdits.Parse(list[i], out perr);
                if (op != null) ops.Add(op); else bad.Add("edit " + (i + 1) + ": " + perr);
            }
            if (bad.Count > 0) err = string.Join("; ", bad);
            if (done != null) return done;
            if (ops.Count == 0) return orig;
            var res = ImageEdits.ApplyAll(orig, ops);
            Store(key, res);
            return res;
        }

        public static Size NaturalSize(string src, int turns, out string err)
        {
            var b = Original(src, turns, out err);
            return b == null ? Size.Empty : b.Size;
        }
    }

    // Dati di un tracciato SVG ("M10 10 L50 20 C... Z") in un GraphicsPath: M L H V C S Q T A Z, assoluti e relativi
    static class SvgPath
    {
        public static void Add(GraphicsPath p, string d)
        {
            int i = 0;
            char cmd = ' ';
            PointF cur = PointF.Empty, start = PointF.Empty, lastC = PointF.Empty;
            char prev = ' ';
            bool figure = false;
            Func<bool> more = () =>
            {
                while (i < d.Length && (char.IsWhiteSpace(d[i]) || d[i] == ',')) i++;
                return i < d.Length && (char.IsDigit(d[i]) || d[i] == '-' || d[i] == '+' || d[i] == '.');
            };
            Func<float> num = () =>
            {
                if (!more()) throw new FormatException("number expected at " + i);
                int s = i;
                if (d[i] == '-' || d[i] == '+') i++;
                bool dot = false;
                while (i < d.Length && (char.IsDigit(d[i]) || (d[i] == '.' && !dot))) { if (d[i] == '.') dot = true; i++; }
                if (i < d.Length && (d[i] == 'e' || d[i] == 'E') && i + 1 < d.Length && (char.IsDigit(d[i + 1]) || d[i + 1] == '-' || d[i + 1] == '+'))
                {
                    i += 2;
                    while (i < d.Length && char.IsDigit(d[i])) i++;
                }
                return float.Parse(d.Substring(s, i - s), NumberStyles.Float, CultureInfo.InvariantCulture);
            };
            Func<bool> flag = () =>
            {
                while (i < d.Length && (char.IsWhiteSpace(d[i]) || d[i] == ',')) i++;
                if (i >= d.Length || (d[i] != '0' && d[i] != '1')) throw new FormatException("arc flag expected at " + i);
                return d[i++] == '1';
            };
            Action<PointF> lineTo = q =>
            {
                if (!figure) { figure = true; }
                p.AddLine(cur, q);
                cur = q;
            };
            int guard = 0;
            while (true)
            {
                while (i < d.Length && (char.IsWhiteSpace(d[i]) || d[i] == ',')) i++;
                if (i >= d.Length) break;
                if (++guard > 200000) throw new FormatException("path too long");
                char c = d[i];
                if (char.IsLetter(c)) { cmd = c; i++; }
                else if (cmd == ' ') throw new FormatException("command expected at " + i);
                else if (cmd == 'M') cmd = 'L';
                else if (cmd == 'm') cmd = 'l';
                else if (cmd == 'Z' || cmd == 'z') throw new FormatException("unexpected number after Z");
                bool rel = char.IsLower(cmd);
                float ox = rel ? cur.X : 0, oy = rel ? cur.Y : 0;
                char C = char.ToUpperInvariant(cmd);
                switch (C)
                {
                    case 'M':
                        {
                            float x = num() + ox, y = num() + oy;
                            p.StartFigure();
                            figure = false;
                            cur = start = new PointF(x, y);
                            break;
                        }
                    case 'L': { float x = num() + ox, y = num() + oy; lineTo(new PointF(x, y)); break; }
                    case 'H': { float x = num() + ox; lineTo(new PointF(x, cur.Y)); break; }
                    case 'V': { float y = num() + oy; lineTo(new PointF(cur.X, y)); break; }
                    case 'C':
                        {
                            var c1 = new PointF(num() + ox, num() + oy); var c2 = new PointF(num() + ox, num() + oy); var e = new PointF(num() + ox, num() + oy);
                            p.AddBezier(cur, c1, c2, e); lastC = c2; cur = e;
                            break;
                        }
                    case 'S':
                        {
                            var c1 = "CS".IndexOf(char.ToUpperInvariant(prev)) >= 0 ? new PointF(2 * cur.X - lastC.X, 2 * cur.Y - lastC.Y) : cur;
                            var c2 = new PointF(num() + ox, num() + oy); var e = new PointF(num() + ox, num() + oy);
                            p.AddBezier(cur, c1, c2, e); lastC = c2; cur = e;
                            break;
                        }
                    case 'Q':
                    case 'T':
                        {
                            PointF q;
                            if (C == 'Q') q = new PointF(num() + ox, num() + oy);
                            else q = "QT".IndexOf(char.ToUpperInvariant(prev)) >= 0 ? new PointF(2 * cur.X - lastC.X, 2 * cur.Y - lastC.Y) : cur;
                            var e = new PointF(num() + ox, num() + oy);
                            var c1 = new PointF(cur.X + 2f / 3 * (q.X - cur.X), cur.Y + 2f / 3 * (q.Y - cur.Y));
                            var c2 = new PointF(e.X + 2f / 3 * (q.X - e.X), e.Y + 2f / 3 * (q.Y - e.Y));
                            p.AddBezier(cur, c1, c2, e); lastC = q; cur = e;
                            break;
                        }
                    case 'A':
                        {
                            float rx = num(), ry = num(), rot = num();
                            bool large = flag(), sweep = flag();
                            var e = new PointF(num() + ox, num() + oy);
                            Arc(p, cur, rx, ry, rot, large, sweep, e);
                            cur = e;
                            break;
                        }
                    case 'Z':
                        p.CloseFigure();
                        cur = start;
                        figure = false;
                        break;
                    default:
                        throw new FormatException("unknown command " + cmd);
                }
                prev = cmd;
            }
        }

        // Arco ellittico SVG in curve di Bézier (specifica SVG, appendice F.6.5)
        static void Arc(GraphicsPath p, PointF a, float rxf, float ryf, float phiDeg, bool large, bool sweep, PointF b)
        {
            double rx = Math.Abs(rxf), ry = Math.Abs(ryf);
            if (rx < 1e-6 || ry < 1e-6 || (a.X == b.X && a.Y == b.Y)) { p.AddLine(a, b); return; }
            double phi = phiDeg * Math.PI / 180, cos = Math.Cos(phi), sin = Math.Sin(phi);
            double dx = (a.X - b.X) / 2.0, dy = (a.Y - b.Y) / 2.0;
            double x1 = cos * dx + sin * dy, y1 = -sin * dx + cos * dy;
            double lam = x1 * x1 / (rx * rx) + y1 * y1 / (ry * ry);
            if (lam > 1) { double s = Math.Sqrt(lam); rx *= s; ry *= s; }
            double num = rx * rx * ry * ry - rx * rx * y1 * y1 - ry * ry * x1 * x1, den = rx * rx * y1 * y1 + ry * ry * x1 * x1;
            double co = (large == sweep ? -1 : 1) * Math.Sqrt(Math.Max(0, den > 0 ? num / den : 0));
            double cxp = co * rx * y1 / ry, cyp = -co * ry * x1 / rx;
            double cx = cos * cxp - sin * cyp + (a.X + b.X) / 2.0, cy = sin * cxp + cos * cyp + (a.Y + b.Y) / 2.0;
            Func<double, double, double, double, double> ang = (ux, uy, vx, vy) => Math.Atan2(ux * vy - uy * vx, ux * vx + uy * vy);
            double t1 = ang(1, 0, (x1 - cxp) / rx, (y1 - cyp) / ry);
            double dt = ang((x1 - cxp) / rx, (y1 - cyp) / ry, (-x1 - cxp) / rx, (-y1 - cyp) / ry);
            if (!sweep && dt > 0) dt -= 2 * Math.PI;
            else if (sweep && dt < 0) dt += 2 * Math.PI;
            int segs = Math.Max(1, (int)Math.Ceiling(Math.Abs(dt) / (Math.PI / 2) - 1e-9));
            double delta = dt / segs, k = 4.0 / 3 * Math.Tan(delta / 4);
            Func<double, double, PointF> map = (u, v) => new PointF((float)(cx + rx * u * cos - ry * v * sin), (float)(cy + rx * u * sin + ry * v * cos));
            for (int i = 0; i < segs; i++)
            {
                double a1 = t1 + i * delta, a2 = a1 + delta;
                double c1x = Math.Cos(a1), c1y = Math.Sin(a1), c2x = Math.Cos(a2), c2y = Math.Sin(a2);
                p.AddBezier(i == 0 ? a : map(c1x, c1y), map(c1x - k * c1y, c1y + k * c1x), map(c2x + k * c2y, c2y - k * c2x), i == segs - 1 ? b : map(c2x, c2y));
            }
        }
    }
}
