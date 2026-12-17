#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ ÖZEL KONTROL: SÜRGÜ (tek veya çift) ═════════════════════════
    // Histogramla aynı hizada çalışır: değer v, histogramdaki v. çubuğun tam altına denk gelir.
    public class RangeSlider : Control
    {
        public const int Kenar = 14;

        private int min = 0, max = 255, low = 0, high = 255;
        private bool tek;
        private int surukle;    // 0: yok, 1: alt sürgü, 2: üst sürgü, 3: henüz belli değil
        public Color VurguRengi = Theme.Primary;
        public event EventHandler DegerDegisti;

        public RangeSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 54;
            Cursor = Cursors.Hand;
            BackColor = Color.White;
            Font = Theme.F(8.5f, FontStyle.Bold);
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int Minimum { get { return min; } set { min = value; low = Math.Max(low, min); high = Math.Max(high, min); Invalidate(); } }
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int Maximum { get { return max; } set { max = value; low = Math.Min(low, max); high = Math.Min(high, max); Invalidate(); } }
        public int Low { get { return low; } }
        public int High { get { return high; } }

        /// <summary>true ise yalnızca üst sürgü vardır (alt değer = Minimum).</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool TekSurgu
        {
            get { return tek; }
            set { tek = value; if (tek) low = min; Invalidate(); }
        }

        /// <summary>Değerleri koddan ayarlar (DegerDegisti olayı tetiklenmez).</summary>
        public void DegerAyarla(int lo, int hi)
        {
            hi = Math.Max(min, Math.Min(max, hi));
            lo = Math.Max(min, Math.Min(hi, lo));
            low = tek ? min : lo;
            high = hi;
            Invalidate();
        }

        private float PlotW { get { return Math.Max(1, Width - 2 * Kenar); } }
        private int Span { get { return max - min + 1; } }

        public float XOf(int v)
        {
            return Kenar + (v - min + 0.5f) * PlotW / Span;
        }

        public int ValueOf(int x)
        {
            int v = min + (int)Math.Floor((x - Kenar) * (double)Span / PlotW);
            return Math.Max(min, Math.Min(max, v));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float y = Height - 18f;
            float x0 = XOf(min), x1 = XOf(max);

            using (Pen zemin = new Pen(Color.FromArgb(209, 213, 219), 6f))
            {
                zemin.StartCap = LineCap.Round; zemin.EndCap = LineCap.Round;
                g.DrawLine(zemin, x0, y, x1, y);
            }

            float xa = tek ? x0 : XOf(low);
            float xb = XOf(high);
            using (Pen dolgu = new Pen(VurguRengi, 6f))
            {
                dolgu.StartCap = LineCap.Round; dolgu.EndCap = LineCap.Round;
                g.DrawLine(dolgu, xa, y, xb, y);
            }

            if (!tek) Thumb(g, xa, y, low);
            Thumb(g, xb, y, high);
        }

        private void Thumb(Graphics g, float x, float y, int deger)
        {
            using (Pen kenar = new Pen(VurguRengi, 2.5f))
            {
                g.FillEllipse(Brushes.White, x - 9, y - 9, 18, 18);
                g.DrawEllipse(kenar, x - 9, y - 9, 18, 18);
            }
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
            using (SolidBrush br = new SolidBrush(Theme.Text))
            {
                g.DrawString(deger.ToString(), Font, br, new RectangleF(x - 26, 2, 52, 18), sf);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            int v = ValueOf(e.X);
            if (tek) surukle = 2;
            else
            {
                int dl = Math.Abs(v - low), dh = Math.Abs(v - high);
                if (low == high && v == low) surukle = 3;
                else if (dl < dh) surukle = 1;
                else if (dh < dl) surukle = 2;
                else surukle = v < low ? 1 : 2;
            }
            Surukle(v);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (surukle != 0) Surukle(ValueOf(e.X));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            surukle = 0;
        }

        private void Surukle(int v)
        {
            if (surukle == 3)
            {
                if (v > low) surukle = 2;
                else if (v < low) surukle = 1;
                else return;
            }

            int ol = low, oh = high;
            if (surukle == 1) low = Math.Max(min, Math.Min(v, high));
            else high = Math.Min(max, Math.Max(v, tek ? min : low));

            if (ol != low || oh != high)
            {
                Invalidate();
                EventHandler h = DegerDegisti;
                if (h != null) h(this, EventArgs.Empty);
            }
        }
    }

    // ═════════════════════════ ÖZEL KONTROL: HİSTOGRAM ═════════════════════════
    // Fareyi üzerinde gezdirince dikey kılavuz çizgisi ve değer gösterir.
    // 0 ve 255 uçlarındaki dev yığılmalar ölçeği bozmasın diye ölçek bu iki uç hariç hesaplanır.
    public class HistogramBox : Control
    {
        private int[] veri = new int[256];
        public Color CubukRengi = Color.FromArgb(214, 204, 0);
        public Color IsaretRengi = Color.FromArgb(235, 45, 45);
        public string Ipucu;
        private int isaret1 = -1, isaret2 = -1, pivot = -1, uzerinde = -1;

        public HistogramBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Black;
            Cursor = Cursors.Cross;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int[] Veri
        {
            get { return veri; }
            set { veri = value ?? new int[256]; Invalidate(); }
        }

        /// <summary>Kırmızı dikey işaret çizgileri (-1 = yok).</summary>
        public void IsaretAyarla(int a, int b)
        {
            isaret1 = a; isaret2 = b;
            Invalidate();
        }

        /// <summary>Mavi "orta nokta" çizgisi (-1 = yok).</summary>
        public void PivotAyarla(int p)
        {
            pivot = p;
            Invalidate();
        }

        private float PlotW { get { return Math.Max(1, Width - 2 * RangeSlider.Kenar); } }

        public float XOf(int v)
        {
            return RangeSlider.Kenar + (v + 0.5f) * PlotW / 256f;
        }

        /// <summary>Fare X konumunu 0-255 renk değerine ölçekler.</summary>
        public int ValueOf(int x)
        {
            int v = (int)Math.Floor((x - RangeSlider.Kenar) * 256.0 / PlotW);
            return Math.Max(0, Math.Min(255, v));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            uzerinde = ValueOf(e.X);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            uzerinde = -1;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            const int altBant = 20;
            float plotH = Height - altBant - 6;
            if (plotH < 10) return;

            int mx = 0, tavan = 0;
            for (int i = 0; i < veri.Length && i < 256; i++)
            {
                if (veri[i] > mx) mx = veri[i];
                if (i > 0 && i < 255 && veri[i] > tavan) tavan = veri[i];
            }
            if (tavan == 0) tavan = mx;
            bool kirpildi = mx > tavan;

            if (tavan > 0)
            {
                float bw = PlotW / 256f;
                using (SolidBrush br = new SolidBrush(CubukRengi))
                {
                    for (int i = 0; i < 256 && i < veri.Length; i++)
                    {
                        if (veri[i] <= 0) continue;
                        float h = Math.Min(1f, (float)veri[i] / tavan) * plotH;
                        g.FillRectangle(br, RangeSlider.Kenar + i * bw, 4 + plotH - h, Math.Max(1f, bw), h);
                    }
                }
            }

            using (Pen p = new Pen(IsaretRengi, 2f))
            {
                if (isaret1 >= 0) g.DrawLine(p, XOf(isaret1), 0, XOf(isaret1), Height - altBant);
                if (isaret2 >= 0) g.DrawLine(p, XOf(isaret2), 0, XOf(isaret2), Height - altBant);
            }
            if (pivot >= 0)
            {
                using (Pen p = new Pen(Color.FromArgb(60, 160, 255), 2f))
                    g.DrawLine(p, XOf(pivot), 0, XOf(pivot), Height - altBant);
            }
            if (uzerinde >= 0)
            {
                using (Pen p = new Pen(Color.FromArgb(150, 255, 255, 255), 1f))
                    g.DrawLine(p, XOf(uzerinde), 0, XOf(uzerinde), Height - altBant);
            }

            using (Font f = new Font("Segoe UI", 8f))
            using (SolidBrush gri = new SolidBrush(Color.FromArgb(170, 170, 170)))
            using (SolidBrush acik = new SolidBrush(Color.White))
            using (StringFormat orta = new StringFormat { Alignment = StringAlignment.Center })
            using (StringFormat sag = new StringFormat { Alignment = StringAlignment.Far })
            {
                foreach (int t in new[] { 0, 64, 128, 192, 255 })
                    g.DrawString(t.ToString(), f, gri, new RectangleF(XOf(t) - 20, Height - altBant + 3, 40, 16), orta);

                g.DrawString("Maks. piksel = " + mx.ToString("N0") + (kirpildi ? "  (uç değer kırpıldı)" : ""), f, gri, RangeSlider.Kenar + 2, 2);

                if (!string.IsNullOrEmpty(Ipucu))
                    g.DrawString(Ipucu, f, gri, new RectangleF(0, 16, Width - RangeSlider.Kenar, 16), sag);

                if (uzerinde >= 0)
                {
                    string t = string.Format("X = {0}   adet = {1:N0}", uzerinde, uzerinde < veri.Length ? veri[uzerinde] : 0);
                    float tx = Math.Min(XOf(uzerinde) + 8, Width - 150);
                    g.DrawString(t, f, acik, tx, 34);
                }
            }
        }
    }

    // ═════════════════════════ ÇİZİM / GEOMETRİ YARDIMCILARI ═════════════════════════
    public static class Cizim
    {
        /// <summary>Resim koordinatını (Zoom modundaki) kontrol koordinatına çevirir.</summary>
        public static PointF ToCtrl(Control c, Image img, Point p)
        {
            float s = Math.Min((float)c.ClientSize.Width / img.Width, (float)c.ClientSize.Height / img.Height);
            float ox = (c.ClientSize.Width - img.Width * s) / 2f;
            float oy = (c.ClientSize.Height - img.Height * s) / 2f;
            return new PointF(ox + (p.X + 0.5f) * s, oy + (p.Y + 0.5f) * s);
        }

        /// <summary>
        /// Işın atma (ray casting): (px,py) noktasından sağa doğru yatay bir ışın çıkar,
        /// çokgenin kaç kenarını kestiği sayılır. Tek sayı → içeride, çift sayı → dışarıda.
        /// Kenar (A,B), ışının y'sini ancak A.y ve B.y noktanın iki ayrı tarafındaysa keser.
        /// Kesişim x'i benzer üçgenlerden bulunur: x = A.x + (py - A.y) * (B.x - A.x) / (B.y - A.y)
        /// </summary>
        public static int RaySayisi(double px, double py, List<Point> poly)
        {
            int n = poly.Count, kesisim = 0;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                double xi = poly[i].X, yi = poly[i].Y, xj = poly[j].X, yj = poly[j].Y;
                if ((yi > py) != (yj > py))
                {
                    double xk = (xj - xi) * (py - yi) / (yj - yi) + xi;
                    if (px < xk) kesisim++;
                }
            }
            return kesisim;
        }

        /// <summary>Beyaz alt çizgi + siyah kesikli üst çizgi: her arka planda görünür.</summary>
        public static void Kesikli(Graphics g, PointF[] pts, bool kapali)
        {
            if (pts.Length < 2) return;
            using (Pen alt = new Pen(Color.White, 3f))
            using (Pen ust = new Pen(Color.Black, 1.5f) { DashStyle = DashStyle.Dash })
            {
                g.DrawLines(alt, pts);
                g.DrawLines(ust, pts);
                if (kapali && pts.Length > 2)
                {
                    g.DrawLine(alt, pts[pts.Length - 1], pts[0]);
                    g.DrawLine(ust, pts[pts.Length - 1], pts[0]);
                }
            }
        }

        public static void NotGoster(string baslik, string metin)
        {
            using (Form f = new Form())
            {
                f.Text = baslik;
                f.Size = new Size(820, 640);
                f.StartPosition = FormStartPosition.CenterParent;
                f.BackColor = Color.White;
                RichTextBox r = new RichTextBox
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    BorderStyle = BorderStyle.None,
                    Font = Theme.F(11f),
                    BackColor = Color.White,
                    Text = metin
                };
                f.Controls.Add(r);
                f.ShowDialog();
            }
        }

        public static byte K(double v)
        {
            return (byte)Math.Max(0, Math.Min(255, (int)Math.Round(v)));
        }

        /// <summary>H: 0-360, S ve L: 0-1</summary>
        public static Color Hsl(double h, double s, double l)
        {
            double c = (1 - Math.Abs(2 * l - 1)) * s;
            double hp = (h % 360.0) / 60.0;
            double x = c * (1 - Math.Abs(hp % 2 - 1));
            double r = 0, g = 0, b = 0;
            if (hp < 1) { r = c; g = x; }
            else if (hp < 2) { r = x; g = c; }
            else if (hp < 3) { g = c; b = x; }
            else if (hp < 4) { g = x; b = c; }
            else if (hp < 5) { r = x; b = c; }
            else { r = c; b = x; }
            double m = l - c / 2;
            return Color.FromArgb(K((r + m) * 255), K((g + m) * 255), K((b + m) * 255));
        }

        public static Color Karistir(Color a, Color b, double t)
        {
            return Color.FromArgb(K(a.R + (b.R - a.R) * t), K(a.G + (b.G - a.G) * t), K(a.B + (b.B - a.B) * t));
        }
    }

    // ═════════════════════════ ÖZEL KONTROL: TON ŞERİDİ (açıktan koyuya) ═════════════════════════
    public class TonSeridi : Control
    {
        public Color Taban = Color.Red;
        public float Oran = 0.5f;          // 0 = beyaz, 0.5 = rengin kendisi, 1 = siyah
        public event EventHandler Secildi;
        private bool basili;

        public TonSeridi()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            BackColor = Color.White;
        }

        public Color RenkAt(float oran)
        {
            if (oran <= 0.5f) return Cizim.Karistir(Color.White, Taban, oran * 2.0);
            return Cizim.Karistir(Taban, Color.Black, (oran - 0.5f) * 2.0);
        }

        public void Ayarla(Color taban, float oran)
        {
            Taban = taban; Oran = oran;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(8, 8, Math.Max(10, Width - 28), Math.Max(10, Height - 16));
            using (LinearGradientBrush br = new LinearGradientBrush(r, Color.White, Color.Black, 90f))
            {
                ColorBlend cb = new ColorBlend();
                cb.Colors = new[] { Color.White, Taban, Color.Black };
                cb.Positions = new[] { 0f, 0.5f, 1f };
                br.InterpolationColors = cb;
                g.FillRectangle(br, r);
            }
            g.DrawRectangle(Pens.Gray, r);

            float y = r.Top + Oran * r.Height;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PointF[] ok = { new PointF(r.Right + 2, y), new PointF(r.Right + 12, y - 6), new PointF(r.Right + 12, y + 6) };
            g.FillPolygon(Brushes.Black, ok);
        }

        private void Sec(int y)
        {
            float oran = (y - 8f) / Math.Max(1, Height - 16f);
            Oran = Math.Max(0f, Math.Min(1f, oran));
            Invalidate();
            EventHandler h = Secildi;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); basili = true; Sec(e.Y); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (basili) Sec(e.Y); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); basili = false; }
    }

    // ═════════════════════════ HAFTA 2 ORTAK TABAN SINIFI ═════════════════════════
    public abstract class Hafta02Taban : OdevBase
    {
        protected Bitmap RenkKaynak, GriKaynak;     // yüklenen resmin renkli ve gri hali
        protected byte[] RenkBytes, GriBytes;       // B,G,R,A sırasıyla
        protected int KW, KH;

        /// <summary>Resim seçtirir (en fazla 1000 piksel), renkli ve gri halini hazırlar.</summary>
        protected bool Yukle()
        {
            Bitmap b = Kanal.Yukle(1000);
            if (b == null) return false;
            Bitmap g = ImageTools.ToGray(b);

            if (RenkKaynak != null) RenkKaynak.Dispose();
            if (GriKaynak != null) GriKaynak.Dispose();
            RenkKaynak = b;
            GriKaynak = g;

            int w2, h2;
            RenkBytes = ImageTools.GetBytes(b, out KW, out KH);
            GriBytes = ImageTools.GetBytes(g, out w2, out h2);
            return true;
        }

        protected bool Hazir()
        {
            return ResimVarMi(RenkKaynak);
        }

        /// <summary>0-255 için dönüşüm tablosu (LUT) üretir.</summary>
        protected static byte[] LutOlustur(Func<int, int> f)
        {
            byte[] l = new byte[256];
            for (int v = 0; v < 256; v++)
                l[v] = (byte)Math.Max(0, Math.Min(255, f(v)));
            return l;
        }

        protected Bitmap LutUygula(byte[] src, byte[] lr, byte[] lg, byte[] lb)
        {
            byte[] o = new byte[src.Length];
            for (int i = 0; i < src.Length; i += 4)
            {
                o[i] = lb[src[i]];
                o[i + 1] = lg[src[i + 1]];
                o[i + 2] = lr[src[i + 2]];
                o[i + 3] = 255;
            }
            return ImageTools.FromBytes(o, KW, KH);
        }

        /// <summary>kanal: 0 = R, 1 = G, 2 = B</summary>
        protected static int[] Histogram(byte[] src, int kanal)
        {
            int[] h = new int[256];
            int ofs = kanal == 0 ? 2 : (kanal == 1 ? 1 : 0);
            for (int i = ofs; i < src.Length; i += 4) h[src[i]]++;
            return h;
        }

        /// <summary>Dönüşüm sonrası histogramı, resmi yeniden taramadan hesaplar.</summary>
        protected static int[] LutHistogram(int[] h, byte[] lut)
        {
            int[] r = new int[256];
            for (int v = 0; v < 256; v++) r[lut[v]] += h[v];
            return r;
        }

        // ── Histogram yardımcıları ──
        /// <summary>0 ve 255 uçlarını yok sayarak alt/üst sınır önerir (kuyruk = örn. 0.005 → %0.5).</summary>
        protected static void OtomatikSinir(int[] h, double kuyruk, out int lo, out int hi)
        {
            long top = 0;
            for (int i = 1; i <= 254; i++) top += h[i];
            lo = 0; hi = 255;
            if (top <= 0) return;

            double esik = top * kuyruk;
            long c = 0;
            for (int i = 1; i <= 254; i++) { c += h[i]; if (c >= esik) { lo = i; break; } }
            c = 0;
            for (int i = 254; i >= 1; i--) { c += h[i]; if (c >= esik) { hi = i; break; } }
            if (hi - lo < 8) { lo = 0; hi = 255; }
        }

        protected static double Ort(int[] h)
        {
            double top = 0, n = 0;
            for (int i = 0; i < 256; i++) { top += (double)i * h[i]; n += h[i]; }
            return n > 0 ? top / n : 0;
        }

        protected static void Ist(int[] h, out double ort, out double std, out int medyan, out int mn, out int mx)
        {
            double n = 0;
            for (int i = 0; i < 256; i++) n += h[i];
            ort = Ort(h);
            double v = 0;
            for (int i = 0; i < 256; i++) v += h[i] * (i - ort) * (i - ort);
            std = n > 0 ? Math.Sqrt(v / n) : 0;
            medyan = 0; mn = 0; mx = 255;
            double c = 0; bool m = false;
            for (int i = 0; i < 256; i++) { c += h[i]; if (!m && c >= n / 2) { medyan = i; m = true; } }
            for (int i = 0; i < 256; i++) if (h[i] > 0) { mn = i; break; }
            for (int i = 255; i >= 0; i--) if (h[i] > 0) { mx = i; break; }
        }

        /// <summary>B,G,R,A bayt dizisinin parlaklık (gri) histogramı.</summary>
        protected static int[] ParlaklikHistogram(byte[] b)
        {
            int[] h = new int[256];
            for (int i = 0; i < b.Length; i += 4)
                h[(int)(0.299 * b[i + 2] + 0.587 * b[i + 1] + 0.114 * b[i])]++;
            return h;
        }

        // ── Sağ kenar kontrol paneli ──
        protected static FlowLayoutPanel SagPanel(int genislik)
        {
            return new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = genislik,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.White,
                Padding = new Padding(12, 6, 6, 6)
            };
        }

        /// <summary>Panele başlık etiketi + kontrol ekler; etiketi döndürür (metni sonradan güncellenebilir).</summary>
        protected static Label PanelEkle(FlowLayoutPanel p, string baslik, Control c)
        {
            Label l = new Label
            {
                Text = baslik,
                AutoSize = false,
                Width = p.Width - 40,
                Height = 22,
                Font = Theme.F(9.5f, FontStyle.Bold),
                ForeColor = Theme.Text,
                Margin = new Padding(0, 8, 0, 0)
            };
            p.Controls.Add(l);
            c.Width = p.Width - 40;
            c.Margin = new Padding(0, 0, 0, 2);
            p.Controls.Add(c);
            return l;
        }

        // ── Üst çubuğa ek kontroller ──
        protected TextBox AddKutu(string etiket, string metin, bool salt)
        {
            AddLabel(etiket, 34);
            TextBox t = new TextBox
            {
                Width = 62,
                Font = Theme.F(11f),
                Text = metin,
                ReadOnly = salt,
                TextAlign = HorizontalAlignment.Center,
                Margin = new Padding(0, 9, 12, 6)
            };
            Bar.Controls.Add(t);
            return t;
        }

        protected CheckBox AddCheck(string text, int width)
        {
            CheckBox c = new CheckBox
            {
                Text = text,
                Size = new Size(width, 44),
                Font = Theme.F(10f, FontStyle.Bold),
                ForeColor = Theme.Text,
                Margin = new Padding(0, 0, 10, 6)
            };
            Bar.Controls.Add(c);
            return c;
        }

        // ── Başlıklı kart: üstte başlık, ortada içerik, altta isteğe bağlı kontrol ──
        protected static Panel Kart(string baslik, Control govde, Control alt, out Label cap)
        {
            Panel p = new Panel { BackColor = Color.White, Dock = DockStyle.Fill, Margin = new Padding(4) };
            cap = new Label
            {
                Dock = DockStyle.Top,
                Height = 30,
                Text = baslik,
                Font = Theme.F(10f, FontStyle.Bold),
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleCenter
            };
            govde.Dock = DockStyle.Fill;
            p.Controls.Add(govde);                                   // Fill önce
            if (alt != null) { alt.Dock = DockStyle.Bottom; p.Controls.Add(alt); }
            p.Controls.Add(cap);                                     // Top en son
            return p;
        }

        protected static Panel Kart(string baslik, Control govde, Control alt)
        {
            Label l;
            return Kart(baslik, govde, alt, out l);
        }

        protected static TableLayoutPanel Izgara(int kolon, int satir, params float[] oranlar)
        {
            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = kolon, RowCount = satir, BackColor = Theme.Bg };
            for (int i = 0; i < kolon; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / kolon));
            for (int i = 0; i < satir; i++)
                t.RowStyles.Add(new RowStyle(SizeType.Percent, oranlar != null && i < oranlar.Length ? oranlar[i] : 100f / satir));
            return t;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (RenkKaynak != null) RenkKaynak.Dispose();
                if (GriKaynak != null) GriKaynak.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // ═════════════════════════ HAFTA 2 - ÖDEV 1 (PARLAKLIK) ═════════════════════════
    // Sürgü ile resmin parlaklığını dinamik olarak artır / azalt.
    public class Hafta02_Odev01 : Hafta02Taban
    {
        private readonly RangeSlider surgu = new RangeSlider();

        public Hafta02_Odev01()
        {
            AddButton("Resim Yükle", (s, e) => YukleGoster(), 130);
            AddButton("Sıfırla", (s, e) => { surgu.DegerAyarla(-255, 0); Guncelle(); }, 110);

            surgu.TekSurgu = true;
            surgu.Minimum = -255;
            surgu.Maximum = 255;
            surgu.DegerAyarla(-255, 0);
            surgu.DegerDegisti += (s, e) => Guncelle();

            Build(BuildTwoPane("Orijinal resim", "Parlaklığı değiştirilmiş resim"));

            surgu.Dock = DockStyle.Bottom;
            RightPanel.Controls.Add(surgu);

            LeftPanel.Controls.Add(new Label
            {
                Dock = DockStyle.Bottom,
                Height = 54,
                Text = "Parlaklığı artırmak için sürgüyü sağa, azaltmak için sola kaydırın.",
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.White
            });

            Info.Text = "Başlamak için bir renkli resim yükleyin.";
        }

        private void YukleGoster()
        {
            if (!Yukle()) return;
            ShowLeft(true);
            SetImage(LeftBox, new Bitmap(RenkKaynak));
            surgu.DegerAyarla(-255, 0);
            Guncelle();
        }

        private void Guncelle()
        {
            if (RenkKaynak == null) return;
            int d = surgu.High;
            byte[] l = LutOlustur(v => v + d);
            SetImage(RightBox, LutUygula(RenkBytes, l, l, l));
            Info.Text = string.Format("Parlaklık değişimi: {0:+0;-0;0}   (her renk kanalına eklenir, sonuç 0-255 arasında sınırlanır)", d);
        }
    }

    // ═════════════════════════ HAFTA 2 - ÖDEV 2 (EŞİKLEME) ═════════════════════════
    // Gri: iki sürgü arasındaki pikseller aynen gösterilir, dışındakiler siyah olur.
    // Renkli: R, G, B için ayrı histogram ve ayrı çift sürgü.
    public class Hafta02_Odev02 : Hafta02Taban
    {
        private static readonly string[] Adlar = { "Kırmızı (R)", "Yeşil (G)", "Mavi (B)" };
        private static readonly Color[] Renkler =
        {
            Color.FromArgb(220, 50, 50), Color.FromArgb(40, 170, 70), Color.FromArgb(60, 100, 230)
        };

        private readonly PixelBox pic = new PixelBox();
        private readonly HistogramBox histGri = new HistogramBox();
        private readonly RangeSlider surguGri = new RangeSlider();
        private readonly ListBox liste = new ListBox();
        private readonly HistogramBox[] histK = new HistogramBox[3];
        private readonly RangeSlider[] surguK = new RangeSlider[3];
        private readonly Label[] capK = new Label[3];
        private Panel griPanel, renkPanel;
        private bool griMod = true;

        public Hafta02_Odev02()
        {
            AddButton("Resim Yükle", (s, e) => YukleGoster(), 130);
            AddButton("Gri Eşikleme", (s, e) => ModDegistir(true), 150);
            AddButton("Renkli Eşikleme", (s, e) => ModDegistir(false), 170);

            // ── Gri eşikleme paneli: histogram + sürgü + renk listesi ──
            surguGri.DegerAyarla(50, 200);
            surguGri.DegerDegisti += (s, e) => Guncelle();

            liste.Width = 170;
            liste.Font = new Font("Consolas", 9f);
            liste.IntegralHeight = false;
            liste.BorderStyle = BorderStyle.FixedSingle;

            Label capGri = new Label
            {
                Dock = DockStyle.Top,
                Height = 30,
                Text = "Gri seviye histogramı (sürgüler: alt ve üst sınır)",
                Font = Theme.F(10f, FontStyle.Bold),
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleCenter
            };

            griPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            histGri.Dock = DockStyle.Fill;
            surguGri.Dock = DockStyle.Bottom;
            liste.Dock = DockStyle.Right;
            griPanel.Controls.Add(histGri);      // Fill
            griPanel.Controls.Add(surguGri);     // Bottom
            griPanel.Controls.Add(liste);        // Right
            griPanel.Controls.Add(capGri);       // Top

            // ── Renkli eşikleme paneli: 3 histogram, her birinin altında çift sürgü ──
            renkPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };
            TableLayoutPanel renkTlp = Izgara(1, 3);
            for (int k = 0; k < 3; k++)
            {
                histK[k] = new HistogramBox { CubukRengi = Renkler[k] };
                surguK[k] = new RangeSlider { VurguRengi = Renkler[k] };
                surguK[k].DegerAyarla(50, 200);
                surguK[k].DegerDegisti += (s, e) => Guncelle();
                renkTlp.Controls.Add(Kart(Adlar[k], histK[k], surguK[k], out capK[k]), 0, k);
            }
            renkPanel.Controls.Add(renkTlp);

            // ── Ana yerleşim: solda sonuç resmi, sağda histogram(lar) ──
            Panel sag = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4) };
            sag.Controls.Add(griPanel);
            sag.Controls.Add(renkPanel);

            TableLayoutPanel ana = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg };
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            ana.Controls.Add(Kart("Eşiklenmiş resim", pic, null), 0, 0);
            ana.Controls.Add(sag, 1, 0);

            Build(ana);
            Info.Text = "Başlamak için bir renkli resim yükleyin.";
        }

        private void YukleGoster()
        {
            if (!Yukle()) return;

            int[] hg = Histogram(GriBytes, 0);
            histGri.Veri = hg;
            for (int k = 0; k < 3; k++) histK[k].Veri = Histogram(RenkBytes, k);

            liste.BeginUpdate();
            liste.Items.Clear();
            for (int i = 0; i < 256; i++) liste.Items.Add(string.Format("Renk {0,3} = {1}", i, hg[i]));
            liste.EndUpdate();

            Guncelle();
        }

        private void ModDegistir(bool gri)
        {
            griMod = gri;
            griPanel.Visible = gri;
            renkPanel.Visible = !gri;
            Guncelle();
        }

        private void Guncelle()
        {
            if (RenkKaynak == null) return;

            if (griMod)
            {
                int a = surguGri.Low, b = surguGri.High;
                byte[] l = LutOlustur(v => (v >= a && v <= b) ? v : 0);
                SetImage(pic, LutUygula(GriBytes, l, l, l));
                histGri.IsaretAyarla(a, b);
                Info.Text = string.Format("Gri değeri {0} - {1} arasında olan pikseller gösterilir, dışındakiler siyah yapılır.", a, b);
            }
            else
            {
                byte[][] lut = new byte[3][];
                for (int k = 0; k < 3; k++)
                {
                    int a = surguK[k].Low, b = surguK[k].High;
                    lut[k] = LutOlustur(v => (v >= a && v <= b) ? v : 0);
                    histK[k].IsaretAyarla(a, b);
                    capK[k].Text = string.Format("{0} kanal histogramı   |   {1} - {2} arası gösterilir", Adlar[k], a, b);
                }
                SetImage(pic, LutUygula(RenkBytes, lut[0], lut[1], lut[2]));
                Info.Text = "Her kanal kendi sürgülerinin arasındaysa kendi renginde gösterilir, dışındaysa o kanal sıfırlanır (siyah).";
            }
        }
    }

    // ═════════════════════════ HAFTA 2 - ÖDEV 3 (HİSTOGRAM İLE RESİM SIKIŞTIRMA) ═════════════════════════
    // a) Tek sürgü: 0-255 aralığı 0-sürgü aralığına ölçeklenir.
    // b) Çift sürgü: aralık [alt, üst] arasına sıkıştırılır.
    // c) Fare ile tıklanan / gezilen noktanın X, Y ve R, G, B değerleri gösterilir.
    public class Hafta02_Odev03 : Hafta02Taban
    {
        private readonly PixelBox picOrj = new PixelBox();
        private readonly PixelBox picYeni = new PixelBox();
        private readonly HistogramBox histOrj = new HistogramBox();
        private readonly HistogramBox histYeni = new HistogramBox { CubukRengi = Color.FromArgb(90, 130, 255) };
        private readonly RangeSlider surgu = new RangeSlider();
        private readonly CheckBox chkCift;
        private readonly TextBox tbX, tbY, tbR, tbG, tbB;
        private int[] griHist;

        public Hafta02_Odev03()
        {
            AddButton("Resim Yükle", (s, e) => YukleGoster(), 130);
            chkCift = AddCheck("Çift sürgü (b)", 150);
            AddButton("Sıfırla", (s, e) => { surgu.DegerAyarla(0, 255); Guncelle(); }, 100);

            tbX = AddKutu("X:", "", true);
            tbY = AddKutu("Y:", "", true);
            tbR = AddKutu("R:", "", true);
            tbG = AddKutu("G:", "", true);
            tbB = AddKutu("B:", "", true);

            surgu.TekSurgu = true;
            surgu.DegerAyarla(0, 255);
            surgu.DegerDegisti += (s, e) => Guncelle();
            chkCift.CheckedChanged += (s, e) =>
            {
                surgu.TekSurgu = !chkCift.Checked;
                surgu.DegerAyarla(0, surgu.High);
                Guncelle();
            };

            picOrj.MouseMove += PikselOku;
            picOrj.MouseDown += PikselOku;
            picYeni.MouseMove += PikselOku;
            picYeni.MouseDown += PikselOku;

            TableLayoutPanel t = Izgara(2, 2, 55f, 45f);
            t.Controls.Add(Kart("Orijinal resim", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Yeni resim", picYeni, null), 1, 0);
            t.Controls.Add(Kart("Orijinal histogram", histOrj, new Panel { Height = 54, BackColor = Color.White }), 0, 1);
            t.Controls.Add(Kart("Yeni histogram (sürgü ile sıkıştır)", histYeni, surgu), 1, 1);

            Build(t);
            Info.Text = "Resim yükleyin (gri seviyeye çevrilir). Sürgüyü çekerek histogramı sıkıştırın; fareyi resim üzerinde gezdirerek X, Y, R, G, B değerlerini görün.";
        }

        private void YukleGoster()
        {
            if (!Yukle()) return;
            SetImage(picOrj, new Bitmap(GriKaynak));
            griHist = Histogram(GriBytes, 0);
            histOrj.Veri = griHist;
            surgu.DegerAyarla(0, 255);
            Guncelle();
        }

        private void Guncelle()
        {
            if (GriKaynak == null) return;

            bool cift = chkCift.Checked;
            int lo = cift ? surgu.Low : 0;
            int hi = surgu.High;

            byte[] lut = LutOlustur(v => (int)Math.Round(lo + v * (hi - lo) / 255.0));
            SetImage(picYeni, LutUygula(GriBytes, lut, lut, lut));
            histYeni.Veri = LutHistogram(griHist, lut);
            histYeni.IsaretAyarla(cift ? lo : -1, hi);

            if (cift)
                Info.Text = string.Format("Çift sürgü: renk değerleri [{0}, {1}] aralığına sıkıştırıldı   (yeni = {0} + eski × ({1} - {0}) / 255)", lo, hi);
            else
                Info.Text = string.Format("Tek sürgü: 255 değeri {0} olur, tüm değerler 0-{0} arasında ölçeklenir   (yeni = eski × {0} / 255)", hi);
        }

        // MouseMove ve MouseDown: tıklanan/gezilen noktanın koordinatı ve R, G, B değerleri
        private void PikselOku(object sender, MouseEventArgs e)
        {
            PixelBox pb = (PixelBox)sender;
            Bitmap bmp = pb.Image as Bitmap;
            int x, y;
            if (bmp == null || !pb.TryGetImagePoint(e.Location, out x, out y)) return;

            Color c = bmp.GetPixel(x, y);
            tbX.Text = x.ToString();
            tbY.Text = y.ToString();
            tbR.Text = c.R.ToString();
            tbG.Text = c.G.ToString();
            tbB.Text = c.B.ToString();
        }
    }

    // ═════════════════════════ HAFTA 2 - ÖDEV 4 (GRİ RESİMDE HİSTOGRAM İLE KONTRAST ARTTIRMA) ═════════════════════════
    // Histogram üzerinde sol tık = X1, sağ tık = X2 (kutulara elle de yazılabilir).
    // "Kontrast Uygula" ile [X1, X2] → [Y1, Y2] aralığına gerilir. Fare X konumu otomatik 0-255'e ölçeklenir.
    public class Hafta02_Odev04 : Hafta02Taban
    {
        private readonly PixelBox picOrj = new PixelBox();
        private readonly PixelBox picYeni = new PixelBox();
        private readonly HistogramBox histOrj = new HistogramBox();
        private readonly HistogramBox histYeni = new HistogramBox { CubukRengi = Color.FromArgb(90, 200, 120) };
        private readonly TextBox tbX1, tbX2, tbY1, tbY2;
        private int x1 = -1, x2 = -1;
        private int[] griHist;

        public Hafta02_Odev04()
        {
            AddButton("Resim Yükle", (s, e) => YukleGoster(), 130);
            tbX1 = AddKutu("X1:", "", false);
            tbX2 = AddKutu("X2:", "", false);
            tbY1 = AddKutu("Y1:", "0", false);
            tbY2 = AddKutu("Y2:", "255", false);
            AddButton("Otomatik Öner", (s, e) => Oner(), 150);
            AddButton("Kontrast Uygula", (s, e) => KontrastUygula(), 160);
            AddButton("Sıfırla", (s, e) => Sifirla(), 100);

            tbX1.TextChanged += (s, e) => KutuDegisti();
            tbX2.TextChanged += (s, e) => KutuDegisti();
            histOrj.Ipucu = "Sol tık: X1   |   Sağ tık: X2";
            histOrj.MouseDown += HistTikla;

            TableLayoutPanel t = Izgara(2, 2, 55f, 45f);
            t.Controls.Add(Kart("Orijinal gri resim", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Kontrast uygulanmış resim", picYeni, null), 1, 0);
            t.Controls.Add(Kart("Histogram (sol tık: X1, sağ tık: X2)", histOrj, null), 0, 1);
            t.Controls.Add(Kart("Yeni histogram", histYeni, null), 1, 1);

            Build(t);
            Info.Text = "Resim yükleyin (gri seviyeye çevrilir). Histogram üzerinde sol tuşla X1'i, sağ tuşla X2'yi seçin, sonra \"Kontrast Uygula\"ya basın.";
        }

        private void YukleGoster()
        {
            if (!Yukle()) return;
            griHist = Histogram(GriBytes, 0);
            histOrj.Veri = griHist;
            SetImage(picOrj, new Bitmap(GriKaynak));
            Sifirla();
            Oner();
        }

        private void Sifirla()
        {
            if (GriKaynak == null) return;
            tbX1.Text = ""; tbX2.Text = "";
            tbY1.Text = "0"; tbY2.Text = "255";
            SetImage(picYeni, new Bitmap(GriKaynak));
            histYeni.Veri = griHist;
            Info.Text = "Histogram üzerinde sol tuşla X1'i, sağ tuşla X2'yi seçin, sonra \"Kontrast Uygula\"ya basın.";
        }

        // 0 ve 255'teki yığılmaları yok sayarak %0,5'lik kuyrukları keser
        private void Oner()
        {
            if (GriKaynak == null) return;
            int lo, hi;
            OtomatikSinir(griHist, 0.005, out lo, out hi);
            tbX1.Text = lo.ToString();
            tbX2.Text = hi.ToString();
            Info.Text = string.Format("Önerilen sınırlar X1 = {0}, X2 = {1}. İsterseniz histogram üzerinde tıklayarak değiştirin.", lo, hi);
        }

        private void KutuDegisti()
        {
            int a, b;
            x1 = (int.TryParse(tbX1.Text, out a) && a >= 0 && a <= 255) ? a : -1;
            x2 = (int.TryParse(tbX2.Text, out b) && b >= 0 && b <= 255) ? b : -1;
            histOrj.IsaretAyarla(x1, x2);
        }

        private void HistTikla(object sender, MouseEventArgs e)
        {
            if (GriKaynak == null) return;
            int v = histOrj.ValueOf(e.X);     // piksel X konumu → 0-255 (ölçeklenmiş)

            if (e.Button == MouseButtons.Left) tbX1.Text = v.ToString();
            else if (e.Button == MouseButtons.Right) tbX2.Text = v.ToString();
            else return;

            Info.Text = string.Format("X1 = {0}, X2 = {1}", x1 < 0 ? "?" : x1.ToString(), x2 < 0 ? "?" : x2.ToString());
        }

        private void KontrastUygula()
        {
            if (!Hazir()) return;

            if (x1 < 0 || x2 < 0)
            {
                MessageBox.Show("Önce histogram üzerinde sol tuşla X1'i, sağ tuşla X2'yi belirleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (x1 >= x2)
            {
                MessageBox.Show("X1, X2'den küçük olmalıdır.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int y1 = 0, y2 = 255;
            if (!int.TryParse(tbY1.Text, out y1) || !int.TryParse(tbY2.Text, out y2) ||
                y1 < 0 || y2 > 255 || y1 >= y2)
            {
                MessageBox.Show("Y1 ve Y2, 0-255 arasında olmalı ve Y1 < Y2 olmalıdır.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int a = x1, b = x2, c = y1, d = y2;
            byte[] lut = LutOlustur(v =>
            {
                if (v <= a) return c;
                if (v >= b) return d;
                return c + (int)Math.Round((v - a) * (double)(d - c) / (b - a));
            });

            SetImage(picYeni, LutUygula(GriBytes, lut, lut, lut));
            histYeni.Veri = LutHistogram(griHist, lut);
            Info.Text = string.Format("Kontrast uygulandı: [{0}, {1}] aralığı [{2}, {3}] aralığına gerildi; {0} altı {2}, {1} üstü {3} olur.", a, b, c, d);
        }
    }

    // ═════════════════════════ HAFTA 2 - ÖDEV 5 (RENKLİ RESİMDE KONTRAST ARTTIRMA) ═════════════════════════
    // a) Her kanal için ayrı histogram + ayrı alt/üst sınır (6 değer) → kanal bazlı kontrast.
    // b) Hazır formül: F = 259(C+255) / (255(259-C)),  yeni = F(eski - 128) + 128  ile karşılaştırma.
    public class Hafta02_Odev05 : Hafta02Taban
    {
        private static readonly string[] Adlar = { "Kırmızı (R)", "Yeşil (G)", "Mavi (B)" };
        private static readonly string[] Kisa = { "R", "G", "B" };
        private static readonly Color[] Renkler =
        {
            Color.FromArgb(220, 50, 50), Color.FromArgb(40, 170, 70), Color.FromArgb(60, 100, 230)
        };

        private readonly PixelBox picOrj = new PixelBox();
        private readonly PixelBox picKendi = new PixelBox();
        private readonly PixelBox picFormul = new PixelBox();
        private readonly HistogramBox[] hist = new HistogramBox[3];
        private readonly TextBox[] tbLo = new TextBox[3];
        private readonly TextBox[] tbHi = new TextBox[3];
        private readonly NumericUpDown nudC;
        private readonly RichTextBox yorum = new RichTextBox();
        private readonly int[][] histVeri = new int[3][];
        private readonly int[] lo = { -1, -1, -1 };
        private readonly int[] hi = { -1, -1, -1 };
        private byte[][] kendiLut;
        private byte[] formulLut;

        public Hafta02_Odev05()
        {
            AddButton("Resim Yükle", (s, e) => YukleGoster(), 130);
            for (int k = 0; k < 3; k++)
            {
                tbLo[k] = AddKutu(Kisa[k] + "1:", "", false);
                tbHi[k] = AddKutu(Kisa[k] + "2:", "", false);
                tbLo[k].TextChanged += (s, e) => KutuDegisti();
                tbHi[k].TextChanged += (s, e) => KutuDegisti();
            }
            AddButton("Otomatik Öner", (s, e) => Oner(), 150);
            AddButton("Kanal Bazlı Kontrast", (s, e) => Kendi(), 190);
            AddLabel("C:", 28);
            nudC = AddNumeric(-255, 255, 100, 80);
            AddButton("Hazır Formül", (s, e) => Formul(), 130);

            yorum.ReadOnly = true;
            yorum.BorderStyle = BorderStyle.None;
            yorum.BackColor = Color.White;
            yorum.Font = Theme.F(10f);

            TableLayoutPanel t = Izgara(3, 3, 46f, 30f, 24f);
            t.Controls.Add(Kart("Orijinal resim", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Kanal bazlı kontrast (kendi çözümüm)", picKendi, null), 1, 0);
            t.Controls.Add(Kart("Hazır formül ile kontrast", picFormul, null), 2, 0);
            for (int k = 0; k < 3; k++)
            {
                int kk = k;
                hist[k] = new HistogramBox { CubukRengi = Renkler[k], Ipucu = "Sol tık: alt sınır  |  Sağ tık: üst sınır" };
                hist[k].MouseDown += (s, e) => HistTikla(kk, e);
                t.Controls.Add(Kart(Adlar[k] + " kanal histogramı", hist[k], null), k, 1);
            }
            Panel yk = Kart("Yorum", yorum, null);
            t.Controls.Add(yk, 0, 2);
            t.SetColumnSpan(yk, 3);

            Build(t);
            Info.Text = "Resim yükleyin. Her kanalın histogramında sol tık = alt sınır, sağ tık = üst sınır. Sonra \"Kanal Bazlı Kontrast\" ve \"Hazır Formül\" ile karşılaştırın.";
        }

        private void YukleGoster()
        {
            if (!Yukle()) return;
            SetImage(picOrj, new Bitmap(RenkKaynak));
            SetImage(picKendi, null);
            SetImage(picFormul, null);
            kendiLut = null; formulLut = null;
            for (int k = 0; k < 3; k++)
            {
                histVeri[k] = Histogram(RenkBytes, k);
                hist[k].Veri = histVeri[k];
            }
            Oner();
            yorum.Text = "Sınırları belirleyip \"Kanal Bazlı Kontrast\" ve \"Hazır Formül\" butonlarına basın; yorum burada oluşacak.";
        }

        private void Oner()
        {
            if (RenkKaynak == null) return;
            for (int k = 0; k < 3; k++)
            {
                int a, b;
                OtomatikSinir(histVeri[k], 0.005, out a, out b);
                tbLo[k].Text = a.ToString();
                tbHi[k].Text = b.ToString();
            }
        }

        private void KutuDegisti()
        {
            for (int k = 0; k < 3; k++)
            {
                int a, b;
                lo[k] = (int.TryParse(tbLo[k].Text, out a) && a >= 0 && a <= 255) ? a : -1;
                hi[k] = (int.TryParse(tbHi[k].Text, out b) && b >= 0 && b <= 255) ? b : -1;
                if (hist[k] != null) hist[k].IsaretAyarla(lo[k], hi[k]);
            }
        }

        private void HistTikla(int k, MouseEventArgs e)
        {
            if (RenkKaynak == null) return;
            int v = hist[k].ValueOf(e.X);
            if (e.Button == MouseButtons.Left) tbLo[k].Text = v.ToString();
            else if (e.Button == MouseButtons.Right) tbHi[k].Text = v.ToString();
        }

        private void Kendi()
        {
            if (!Hazir()) return;
            byte[][] lut = new byte[3][];
            for (int k = 0; k < 3; k++)
            {
                if (lo[k] < 0 || hi[k] < 0 || lo[k] >= hi[k])
                {
                    MessageBox.Show(Adlar[k] + " kanalı için alt sınır, üst sınırdan küçük olmalıdır (0-255).", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                int a = lo[k], b = hi[k];
                lut[k] = LutOlustur(v => (int)Math.Round((v - a) * 255.0 / (b - a)));
            }
            // LUT sırası R,G,B → LutUygula(src, lr, lg, lb)
            SetImage(picKendi, LutUygula(RenkBytes, lut[0], lut[1], lut[2]));
            kendiLut = lut;
            Yorumla();
        }

        private void Formul()
        {
            if (!Hazir()) return;
            int C = (int)nudC.Value;
            double F = 259.0 * (C + 255) / (255.0 * (259 - C));
            byte[] l = LutOlustur(v => (int)Math.Round(F * (v - 128) + 128));
            SetImage(picFormul, LutUygula(RenkBytes, l, l, l));
            formulLut = l;
            Yorumla();
        }

        private static double Oran(double a, double b) { return b > 0 ? a / b : 0; }

        private void Yorumla()
        {
            double[] m0 = new double[3], m1 = new double[3], m2 = new double[3];
            for (int k = 0; k < 3; k++)
            {
                m0[k] = Ort(histVeri[k]);
                m1[k] = kendiLut != null ? Ort(LutHistogram(histVeri[k], kendiLut[k])) : 0;
                m2[k] = formulLut != null ? Ort(LutHistogram(histVeri[k], formulLut)) : 0;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ÖLÇÜMLER (kanal ortalamaları R / G / B ve renk dengesi oranları R/G, B/G)");
            sb.AppendLine(string.Format("   Orijinal        : {0:0.0} / {1:0.0} / {2:0.0}     R/G = {3:0.00}   B/G = {4:0.00}", m0[0], m0[1], m0[2], Oran(m0[0], m0[1]), Oran(m0[2], m0[1])));
            double kayKendi = 0, kayFormul = 0;
            if (kendiLut != null)
            {
                kayKendi = Math.Abs(Oran(m1[0], m1[1]) - Oran(m0[0], m0[1])) + Math.Abs(Oran(m1[2], m1[1]) - Oran(m0[2], m0[1]));
                sb.AppendLine(string.Format("   Kendi çözümüm   : {0:0.0} / {1:0.0} / {2:0.0}     R/G = {3:0.00}   B/G = {4:0.00}   → ton kayması {5:0.00}", m1[0], m1[1], m1[2], Oran(m1[0], m1[1]), Oran(m1[2], m1[1]), kayKendi));
            }
            if (formulLut != null)
            {
                kayFormul = Math.Abs(Oran(m2[0], m2[1]) - Oran(m0[0], m0[1])) + Math.Abs(Oran(m2[2], m2[1]) - Oran(m0[2], m0[1]));
                sb.AppendLine(string.Format("   Hazır formül    : {0:0.0} / {1:0.0} / {2:0.0}     R/G = {3:0.00}   B/G = {4:0.00}   → ton kayması {5:0.00}", m2[0], m2[1], m2[2], Oran(m2[0], m2[1]), Oran(m2[2], m2[1]), kayFormul));
            }
            sb.AppendLine();
            sb.AppendLine("YORUM");
            sb.AppendLine("• Kanal bazlı germe, her kanalın kendi histogramına uyduğu için her kanalda kontrastı artırır; ancak kanallar farklı oranlarda gerildiğinden R:G:B oranı bozulur ve resimde renk kayması (ton değişimi) görülebilir. Kanalların dağılımı birbirine yakınsa sonuç iyidir, çok farklıysa renkler doğal görünmez.");
            sb.AppendLine("• Hazır formül tüm kanallara aynı F çarpanını 128 gri düzeyi etrafında uyguladığı için kanalların birbirine oranı büyük ölçüde korunur; fakat resmin gerçek histogramına uyum sağlamaz (orta nokta hep 128), çok koyu/açık resimlerde uçlar kırpılır.");
            if (kendiLut != null && formulLut != null)
                sb.AppendLine(string.Format("• Bu resimde ton kayması: kendi çözümüm {0:0.00}, hazır formül {1:0.00} → {2}", kayKendi, kayFormul,
                    kayKendi > kayFormul ? "hazır formül rengi daha iyi korudu, kanal bazlı germe daha çok ton kaydırdı." : "kanal bazlı germe rengi hazır formülden daha iyi korudu."));
            sb.AppendLine("• İyileştirme: ortak alt/üst sınır (en küçük alt, en büyük üst) kullanmak ya da yalnızca parlaklık (Y) bileşenini germek (YCbCr / HSV'nin V kanalı); böylece renk oranları korunur, kontrast artar.");
            yorum.Text = sb.ToString();
        }
    }

    // ═════════════════════════ HAFTA 2 - ÖDEV 6 (MOUSE İLE BELİRLENEN BÖLGEDE RENK DEĞİŞTİRME) ═════════════════════════
    // Sol tık = köşe ekle, sağ tık / çift tık / "Alanı Kapat" = çokgeni kapat.
    // Kapandıktan sonra sol tık = "nokta alanın içinde mi?" testi (ışın atma yöntemi).
    public class Hafta02_Odev06 : Hafta02Taban
    {
        private readonly PixelBox picOrj = new PixelBox();
        private readonly PixelBox picYeni = new PixelBox();
        private readonly List<Point> nokta = new List<Point>();
        private bool kapali, fareVar, testVar;
        private Point fare, testNokta;
        private bool[] maske;

        private readonly RangeSlider sParlak = new RangeSlider();
        private readonly RangeSlider sKontrast = new RangeSlider();
        private readonly RangeSlider sR = new RangeSlider { VurguRengi = Color.FromArgb(220, 50, 50) };
        private readonly RangeSlider sG = new RangeSlider { VurguRengi = Color.FromArgb(40, 170, 70) };
        private readonly RangeSlider sB = new RangeSlider { VurguRengi = Color.FromArgb(60, 100, 230) };
        private readonly HistogramBox histBolge = new HistogramBox();
        private readonly CheckBox chkHist;
        private int bx1 = -1, bx2 = -1;
        private int[] bolgeHist;

        public Hafta02_Odev06()
        {
            AddButton("Resim Yükle", (s, e) => YukleGoster(), 130);
            AddButton("Alanı Kapat", (s, e) => Kapat(), 130);
            AddButton("Alanı Temizle", (s, e) => Temizle(), 140);
            chkHist = AddCheck("Histogramla kontrast", 190);
            AddButton("Araştırma Notu", (s, e) => Cizim.NotGoster("Nokta çokgenin içinde mi? - Araştırma", ArastirmaMetni()), 150);

            RangeSlider[] hepsi = { sParlak, sKontrast, sR, sG, sB };
            foreach (RangeSlider r in hepsi)
            {
                r.TekSurgu = true;
                r.Minimum = -255;
                r.Maximum = 255;
                r.DegerAyarla(-255, 0);
                r.DegerDegisti += (s, e) => Uygula();
            }
            chkHist.CheckedChanged += (s, e) => Uygula();

            histBolge.Height = 130;
            histBolge.Ipucu = "Sol tık: X1  |  Sağ tık: X2";
            histBolge.MouseDown += (s, e) =>
            {
                if (bolgeHist == null) return;
                int v = histBolge.ValueOf(e.X);
                if (e.Button == MouseButtons.Left) bx1 = v;
                else if (e.Button == MouseButtons.Right) bx2 = v;
                histBolge.IsaretAyarla(bx1, bx2);
                Uygula();
            };

            FlowLayoutPanel sag = SagPanel(380);
            PanelEkle(sag, "Parlaklık (bölge içi)", sParlak);
            PanelEkle(sag, "Kontrast - hazır formül (C)", sKontrast);
            PanelEkle(sag, "Kontrast - bölge histogramı (\"Histogramla kontrast\" kutusunu işaretleyin)", histBolge);
            PanelEkle(sag, "Renk değişimi: Kırmızı (R)", sR);
            PanelEkle(sag, "Renk değişimi: Yeşil (G)", sG);
            PanelEkle(sag, "Renk değişimi: Mavi (B)", sB);

            TableLayoutPanel t = Izgara(2, 1);
            t.Controls.Add(Kart("Orijinal - alanı çizin", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Sonuç", picYeni, null), 1, 0);

            Panel govde = new Panel();
            govde.Controls.Add(t);      // Fill
            govde.Controls.Add(sag);    // Right
            Build(govde);

            picOrj.MouseDown += OrjMouseDown;
            picOrj.MouseMove += OrjMouseMove;
            picOrj.MouseLeave += (s, e) => { fareVar = false; picOrj.Invalidate(); };
            picOrj.Paint += (s, e) => Boya(e.Graphics, picOrj, true);
            picYeni.Paint += (s, e) => Boya(e.Graphics, picYeni, false);

            Info.Text = "Resim yükleyin. Sol tık: köşe ekle   |   Sağ tık / çift tık: alanı kapat.";
        }

        private void YukleGoster()
        {
            if (!Yukle()) return;
            Temizle();
            SetImage(picOrj, new Bitmap(RenkKaynak));
            SetImage(picYeni, new Bitmap(RenkKaynak));
            Info.Text = "Sol tık: köşe ekle   |   Sağ tık / çift tık / \"Alanı Kapat\": alanı kapat.";
        }

        private void Temizle()
        {
            nokta.Clear();
            kapali = false; fareVar = false; testVar = false;
            maske = null; bolgeHist = null;
            bx1 = -1; bx2 = -1;
            histBolge.Veri = null;
            histBolge.IsaretAyarla(-1, -1);
            if (RenkKaynak != null) SetImage(picYeni, new Bitmap(RenkKaynak));
            picOrj.Invalidate();
            picYeni.Invalidate();
        }

        private void OrjMouseMove(object sender, MouseEventArgs e)
        {
            if (kapali || nokta.Count == 0) return;
            int x, y;
            if (!picOrj.TryGetImagePoint(e.Location, out x, out y)) return;
            fare = new Point(x, y);
            fareVar = true;
            picOrj.Invalidate();
        }

        private void OrjMouseDown(object sender, MouseEventArgs e)
        {
            if (RenkKaynak == null) return;
            int x, y;
            if (!picOrj.TryGetImagePoint(e.Location, out x, out y)) return;

            if (!kapali)
            {
                if (e.Button == MouseButtons.Right || (e.Button == MouseButtons.Left && e.Clicks >= 2)) { Kapat(); return; }
                if (e.Button != MouseButtons.Left) return;
                nokta.Add(new Point(x, y));
                Info.Text = string.Format("{0} köşe eklendi. Kapatmak için sağ tık / çift tık.", nokta.Count);
                picOrj.Invalidate();
            }
            else if (e.Button == MouseButtons.Left)
            {
                testVar = true;
                testNokta = new Point(x, y);
                int ray = Cizim.RaySayisi(x + 0.5, y + 0.5, nokta);
                Info.Text = string.Format("Tıklanan nokta ({0}, {1}): sağa çizilen ışın kenarları {2} kez kesti → {3}", x, y, ray,
                    ray % 2 == 1 ? "tek sayı → alanın İÇİNDE" : "çift sayı → alanın DIŞINDA");
                picOrj.Invalidate();
            }
        }

        private void Kapat()
        {
            if (kapali || RenkKaynak == null) return;
            if (nokta.Count < 3)
            {
                Info.Text = "Alanı kapatmak için en az 3 köşe gerekir.";
                return;
            }
            kapali = true;
            fareVar = false;

            // Maske: her pikselin merkezi için ışın atma testi (yalnızca sınırlayıcı kutu içinde)
            int minX = int.MaxValue, minY = int.MaxValue, maxX = 0, maxY = 0;
            foreach (Point p in nokta)
            {
                minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X);
                minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y);
            }
            maske = new bool[KW * KH];
            bolgeHist = new int[256];
            for (int y = minY; y <= maxY && y < KH; y++)
                for (int x = minX; x <= maxX && x < KW; x++)
                    if (Cizim.RaySayisi(x + 0.5, y + 0.5, nokta) % 2 == 1)
                    {
                        maske[y * KW + x] = true;
                        bolgeHist[GriBytes[(y * KW + x) * 4]]++;
                    }

            histBolge.Veri = bolgeHist;
            OtomatikSinir(bolgeHist, 0.005, out bx1, out bx2);
            histBolge.IsaretAyarla(bx1, bx2);

            Info.Text = "Alan kapatıldı. Sağdaki sürgülerle bölgenin rengini değiştirin; sol resimde bir noktaya tıklayarak içeride mi dışarıda mı olduğunu test edin.";
            picOrj.Invalidate();
            Uygula();
        }

        private void Uygula()
        {
            if (RenkKaynak == null) return;
            if (!kapali || maske == null) return;

            double C = sKontrast.High;
            double F = 259.0 * (C + 255) / (255.0 * (259 - C));
            double br = sParlak.High;
            bool hk = chkHist.Checked && bx1 >= 0 && bx2 > bx1;
            int[] d = { sB.High, sG.High, sR.High };   // bayt sırası: B, G, R

            byte[][] lut = new byte[3][];
            for (int c = 0; c < 3; c++)
            {
                int dc = d[c];
                lut[c] = LutOlustur(v =>
                {
                    double x = v;
                    if (hk) x = (x - bx1) * 255.0 / (bx2 - bx1);
                    x = F * (x - 128) + 128;
                    return (int)Math.Round(x + br + dc);
                });
            }

            byte[] o = (byte[])RenkBytes.Clone();
            for (int i = 0; i < maske.Length; i++)
            {
                if (!maske[i]) continue;
                int k = i * 4;
                o[k] = lut[0][o[k]];
                o[k + 1] = lut[1][o[k + 1]];
                o[k + 2] = lut[2][o[k + 2]];
            }
            SetImage(picYeni, ImageTools.FromBytes(o, KW, KH));
            picYeni.Invalidate();
        }

        private void Boya(Graphics g, PixelBox pb, bool etkin)
        {
            if (pb.Image == null || nokta.Count == 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            List<PointF> p = new List<PointF>();
            foreach (Point q in nokta) p.Add(Cizim.ToCtrl(pb, pb.Image, q));
            if (etkin && !kapali && fareVar) p.Add(Cizim.ToCtrl(pb, pb.Image, fare));
            Cizim.Kesikli(g, p.ToArray(), kapali);

            if (!etkin) return;

            foreach (PointF q in p)
            {
                g.FillRectangle(Brushes.White, q.X - 4, q.Y - 4, 8, 8);
                g.DrawRectangle(Pens.Black, q.X - 4, q.Y - 4, 8, 8);
            }

            if (testVar)
            {
                bool icinde = Cizim.RaySayisi(testNokta.X + 0.5, testNokta.Y + 0.5, nokta) % 2 == 1;
                PointF c = Cizim.ToCtrl(pb, pb.Image, testNokta);
                PointF son = Cizim.ToCtrl(pb, pb.Image, new Point(pb.Image.Width - 1, testNokta.Y));
                using (Pen ray = new Pen(Color.FromArgb(220, icinde ? Color.LimeGreen : Color.OrangeRed), 2f))
                {
                    ray.DashStyle = DashStyle.Dot;
                    g.DrawLine(ray, c, new PointF(son.X, c.Y));
                }
                Brush br = icinde ? Brushes.LimeGreen : Brushes.OrangeRed;
                g.FillEllipse(br, c.X - 6, c.Y - 6, 12, 12);
                g.DrawEllipse(Pens.White, c.X - 6, c.Y - 6, 12, 12);
            }
        }

        private static string ArastirmaMetni()
        {
            return
"NOKTA ÇOKGENİN (KAPALI ALANIN) İÇİNDE Mİ?\n\n" +
"Problem: Köşeleri P1, P2, ..., Pn olan kapalı bir çokgen ve bir T noktası verilmiş. T çokgenin içinde mi, dışında mı?\n\n" +
"1) IŞIN ATMA (RAY CASTING) YÖNTEMİ - uygulamada kullandığım yöntem\n" +
"Fikir (Jordan eğrisi teoremi): Kapalı bir eğri düzlemi \"iç\" ve \"dış\" olmak üzere ikiye ayırır. T noktasından herhangi bir yöne sonsuza kadar bir ışın çıkarırsak, ışın çokgenin kenarlarını keser. Dışarıdan içeri girdiğinde bir kez, içeriden dışarı çıktığında bir kez keser. Işın sonsuzda mutlaka dışarıda olduğuna göre:\n" +
"   • kesişim sayısı TEK ise T içeridedir,\n" +
"   • kesişim sayısı ÇİFT ise T dışarıdadır.\n\n" +
"Nasıl hesaplanır? Işını yatay seçiyoruz (T'den sağa doğru, y = Ty doğrusu). Her kenar için (A, B):\n" +
"   a) Kenar bu yatay doğruyu kesiyor mu? A.y ve B.y, Ty'nin iki ayrı tarafında olmalı: (A.y > Ty) != (B.y > Ty).\n" +
"   b) Kesişim noktasının x'i: doğru denklemi / benzer üçgenlerden\n" +
"         xk = A.x + (Ty - A.y) * (B.x - A.x) / (B.y - A.y)\n" +
"      (kenar boyunca y, A.y'den B.y'ye giderken x de aynı oranda A.x'ten B.x'e gider).\n" +
"   c) xk > Tx ise kesişim T'nin sağındadır, yani ışın üzerindedir; sayacı bir artır.\n" +
"Sonunda sayaç tekse içeride, çiftse dışarıdadır. Karmaşıklık O(n).\n\n" +
"Köşeden geçen ışın sorunu: Işın tam bir köşeden geçerse o köşe iki kenara ait olduğu için iki kez sayılabilir. (A.y > Ty) != (B.y > Ty) koşulu \"y'si Ty'den büyük mü?\" sorusuna göre yarı açık aralık kullandığı için köşe yalnızca bir kenar tarafından sayılır, sorun çıkmaz. Yatay kenarlar zaten koşulu sağlamaz. Uygulamada piksel merkezi (x+0,5; y+0,5) kullanıldığından da tam köşeye denk gelme olasılığı azalır.\n\n" +
"2) SARMA SAYISI (WINDING NUMBER) YÖNTEMİ\n" +
"T'den çokgenin her kenarına bakan yönlü açılar toplanır. Toplam 360° (veya ±360°) ise T içeridedir, 0° ise dışarıdadır. Kendini kesen (karmaşık) çokgenlerde \"kaç kez sarıldığını\" da verir. Açı hesabı (atan2) gerektirdiğinden ışın atmadan daha yavaştır; bu nedenle pratikte genellikle ışın atma tercih edilir.\n\n" +
"3) KONVEKS ÇOKGENLER İÇİN ÇAPRAZ ÇARPIM (VEKTÖREL) YÖNTEMİ\n" +
"Her kenar için (B - A) x (T - A) çapraz çarpımının işareti bulunur. Çokgen konveks ise ve T içindeyse tüm kenarlarda işaret aynıdır (hep pozitif ya da hep negatif). Bir kenarda işaret farklıysa T dışarıdadır. Konkav (içbükey) çokgenlerde çalışmaz.\n\n" +
"4) TOPLU İŞLEM: TARAMA ÇİZGİSİ (SCANLINE)\n" +
"Tüm pikselleri tek tek test etmek yerine, her satırda kenarlarla kesişim x'leri bulunup sıralanır ve ikişer ikişer (1-2, 3-4, ...) arası doldurulur. Bu aslında ışın atmanın her satır için toplu uygulanmasıdır.\n\n" +
"Not: T tam kenarın üzerindeyse sonuç yöntemin sınır kuralına bağlıdır (içeride/dışarıda sayılabilir); uygulamalarda bu genellikle önemsizdir.";
        }
    }

    // ═════════════════════════ HAFTA 2 - ÖDEV 7 (RENKLİ RESİMDE KANAL HİSTOGRAMLARI + YORUM) ═════════════════════════
    public class Hafta02_Odev07 : Hafta02Taban
    {
        private static readonly string[] Adlar = { "Kırmızı (R)", "Yeşil (G)", "Mavi (B)", "Parlaklık (gri)" };
        private static readonly Color[] Renkler =
        {
            Color.FromArgb(220, 50, 50), Color.FromArgb(40, 170, 70), Color.FromArgb(60, 100, 230), Color.FromArgb(214, 204, 0)
        };

        private readonly PixelBox pic = new PixelBox();
        private readonly HistogramBox[] hist = new HistogramBox[4];
        private readonly RichTextBox yorum = new RichTextBox();

        public Hafta02_Odev07()
        {
            AddButton("Resim Yükle", (s, e) => YukleGoster(), 130);

            yorum.ReadOnly = true;
            yorum.BorderStyle = BorderStyle.None;
            yorum.BackColor = Color.White;
            yorum.Font = Theme.F(10f);

            TableLayoutPanel hg = Izgara(2, 2);
            for (int k = 0; k < 4; k++)
            {
                hist[k] = new HistogramBox { CubukRengi = Renkler[k] };
                hg.Controls.Add(Kart(Adlar[k] + " histogramı", hist[k], null), k % 2, k / 2);
            }

            TableLayoutPanel ana = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Theme.Bg };
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
            ana.Controls.Add(Kart("Resim", pic, null), 0, 0);
            ana.Controls.Add(hg, 1, 0);
            Panel yk = Kart("Yorum ve kullanım alanları", yorum, null);
            ana.Controls.Add(yk, 0, 1);
            ana.SetColumnSpan(yk, 2);

            Build(ana);
            Info.Text = "Başlamak için bir renkli resim yükleyin; R, G, B ve parlaklık histogramları ile otomatik yorum oluşur.";
        }

        private void YukleGoster()
        {
            if (!Yukle()) return;
            SetImage(pic, new Bitmap(RenkKaynak));

            int[][] h = new int[4][];
            for (int k = 0; k < 3; k++) h[k] = Histogram(RenkBytes, k);
            h[3] = ParlaklikHistogram(RenkBytes);
            for (int k = 0; k < 4; k++) hist[k].Veri = h[k];

            double[] ort = new double[4], std = new double[4];
            int[] med = new int[4], mn = new int[4], mx = new int[4];
            double[] kirp = new double[4];
            for (int k = 0; k < 4; k++)
            {
                Ist(h[k], out ort[k], out std[k], out med[k], out mn[k], out mx[k]);
                double n = 0;
                for (int i = 0; i < 256; i++) n += h[k][i];
                kirp[k] = n > 0 ? 100.0 * (h[k][0] + h[k][255]) / n : 0;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ÖLÇÜMLER");
            for (int k = 0; k < 4; k++)
                sb.AppendLine(string.Format("   {0,-16}: ortalama {1,6:0.0}   std. sapma {2,5:0.0}   medyan {3,3}   en küçük {4,3}   en büyük {5,3}   uçlarda (0 ve 255) %{6:0.0}",
                    Adlar[k], ort[k], std[k], med[k], mn[k], mx[k], kirp[k]));
            sb.AppendLine();
            sb.AppendLine("YORUM");

            double p = ort[3];
            sb.AppendLine("• Parlaklık: ortalama " + p.ToString("0") + (p < 85 ? " → resim KOYU (düşük pozlanmış), gölge ayrıntıları kaybolmuş olabilir." :
                                                                    p > 170 ? " → resim AÇIK (aşırı pozlanmış), parlak bölgelerde ayrıntı kaybı olabilir." :
                                                                    " → pozlama dengeli."));
            double s = std[3];
            sb.AppendLine("• Kontrast: parlaklığın standart sapması " + s.ToString("0") + (s < 40 ? " → histogram dar bir aralıkta toplanmış, kontrast DÜŞÜK (soluk görüntü); germe/eşitleme faydalı olur." :
                                                                                         s > 70 ? " → histogram geniş yayılmış, kontrast YÜKSEK." :
                                                                                         " → kontrast orta düzeyde."));

            int en = 0, az = 0;
            for (int k = 1; k < 3; k++) { if (ort[k] > ort[en]) en = k; if (ort[k] < ort[az]) az = k; }
            if (ort[en] - ort[az] < 12)
                sb.AppendLine("• Renk dengesi: üç kanalın ortalaması birbirine yakın → belirgin bir renk baskınlığı yok (nötr/dengeli).");
            else
                sb.AppendLine("• Renk dengesi: " + Adlar[en] + " kanalı baskın, " + Adlar[az] + " kanalı zayıf" +
                    (en == 0 ? " → sıcak (kırmızımsı) ton." : en == 2 ? " → soğuk (mavimsi) ton." : " → yeşilimsi ton.") +
                    " Bu bir beyaz dengesi hatası ya da sahnenin gerçek rengi olabilir.");

            bool kirpik = false;
            for (int k = 0; k < 3; k++) if (kirp[k] > 2.0) { sb.AppendLine("• " + Adlar[k] + " kanalında uçlarda yığılma var (%" + kirp[k].ToString("0.0") + ") → bu kanalda kırpılma (doygunluk) olmuş, o bilgi geri getirilemez."); kirpik = true; }
            if (!kirpik) sb.AppendLine("• Kanalların uçlarında belirgin bir kırpılma yok.");

            sb.AppendLine();
            sb.AppendLine("BU BİLGİLER NELERDE KULLANILIR?");
            sb.AppendLine("• Otomatik pozlama, parlaklık ve kontrast düzeltme (histogram germe / eşitleme, Ödev 4-5).");
            sb.AppendLine("• Beyaz dengesi ve renk düzeltme: kanal ortalamalarının eşitlenmesi (gri dünya varsayımı).");
            sb.AppendLine("• Eşikleme ve nesne ayırma (segmentasyon): histogramdaki vadi/tepe yapısından eşik seçimi (Otsu gibi), belirli renkteki nesneleri bulma.");
            sb.AppendLine("• Görüntü benzerliği ve arama: renk histogramı, resimleri karşılaştırmak ve veri tabanında benzerini bulmak için özellik olarak kullanılır.");
            sb.AppendLine("• Kalite kontrol / üretim: ürün renginin ve aydınlatmanın standart histogramla karşılaştırılması.");
            sb.AppendLine("• Uzaktan algılama ve tıbbi görüntüleme: bantlar/kanallar ayrı analiz edilir (bitki örtüsü, doku ayrımı).");
            sb.AppendLine("• Kamera ve fotoğraf yazılımları: çekim sırasında histogram göstererek pozlama hatasını (kırpılma) uyarmak.");
            yorum.Text = sb.ToString();
        }
    }

    // ═════════════════════════ HAFTA 2 - ÖDEV 8 (SİYAH-BEYAZ RESMİ 10 NOKTADAN RENKLENDİRME) ═════════════════════════
    // Kullanıcı resim üzerinde en fazla 10 nokta seçip her birine renk verir.
    // Algoritma: parlaklık (Y) aynen korunur; renk bileşenleri (Cb, Cr) bütün piksellere tohum noktalarından yayılır.
    // Bir pikselin renk ağırlığı: parlaklığı tohumunkine ne kadar yakınsa ve tohuma ne kadar yakınsa o kadar büyüktür:
    //     w_i = exp( -(d_i)^2 / (2 s_mesafe^2)  -  (Y - Y_i)^2 / (2 s_parlaklik^2) )
    public class Hafta02_Odev08 : Hafta02Taban
    {
        private class Tohum
        {
            public int X, Y;
            public Color Renk;
            public double Y0;
        }

        private const int MaxTohum = 10;
        private readonly List<Tohum> tohumlar = new List<Tohum>();
        private readonly PixelBox picGri = new PixelBox();
        private readonly PixelBox picRenk = new PixelBox();
        private readonly RangeSlider sParlak = new RangeSlider();
        private readonly RangeSlider sMesafe = new RangeSlider();
        private readonly RangeSlider sDoygun = new RangeSlider();
        private readonly FlowLayoutPanel liste = new FlowLayoutPanel();

        public Hafta02_Odev08()
        {
            AddButton("Resim Yükle", (s, e) => YukleGoster(), 130);
            AddButton("Renklendir", (s, e) => Renklendir(), 130);
            AddButton("Son Noktayı Sil", (s, e) => SonuSil(), 160);
            AddButton("Noktaları Temizle", (s, e) => Temizle(), 170);

            Ayarla(sParlak, 5, 100, 25);
            Ayarla(sMesafe, 2, 100, 30);
            Ayarla(sDoygun, 0, 200, 100);

            liste.FlowDirection = FlowDirection.TopDown;
            liste.WrapContents = false;
            liste.AutoScroll = true;
            liste.Height = 270;
            liste.BackColor = Color.White;

            FlowLayoutPanel sag = SagPanel(340);
            PanelEkle(sag, "Parlaklık benzerliği (küçük = daha seçici)", sParlak);
            PanelEkle(sag, "Mesafe etkisi (% , büyük = daha geniş yayılır)", sMesafe);
            PanelEkle(sag, "Renk yoğunluğu (%)", sDoygun);
            PanelEkle(sag, "Seçilen noktalar (en fazla 10)", liste);

            TableLayoutPanel t = Izgara(2, 1);
            t.Controls.Add(Kart("Siyah-beyaz resim: renk vermek için bir noktaya tıklayın", picGri, null), 0, 0);
            t.Controls.Add(Kart("Renklendirilmiş resim", picRenk, null), 1, 0);

            Panel govde = new Panel();
            govde.Controls.Add(t);
            govde.Controls.Add(sag);
            Build(govde);

            picGri.MouseDown += GriTikla;
            picGri.Paint += (s, e) => TohumlariBoya(e.Graphics);
            Info.Text = "Resim yükleyin (gri seviyeye çevrilir). Resimde bir noktaya tıklayıp renk seçin; 10 noktaya kadar ekleyip \"Renklendir\"e basın.";
        }

        private static void Ayarla(RangeSlider r, int min, int max, int v)
        {
            r.TekSurgu = true;
            r.Minimum = min;
            r.Maximum = max;
            r.DegerAyarla(min, v);
        }

        private void YukleGoster()
        {
            if (!Yukle()) return;
            Temizle();
            SetImage(picGri, new Bitmap(GriKaynak));
            Info.Text = "Resimde bir noktaya tıklayıp renk seçin (gökyüzü, ten, giysi, çimen...).";
        }

        private void Temizle()
        {
            tohumlar.Clear();
            ListeGuncelle();
            SetImage(picRenk, null);
            picGri.Invalidate();
        }

        private void SonuSil()
        {
            if (tohumlar.Count == 0) return;
            tohumlar.RemoveAt(tohumlar.Count - 1);
            ListeGuncelle();
            picGri.Invalidate();
        }

        private double Ortalama(int x, int y)
        {
            double top = 0; int n = 0;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int xx = x + dx, yy = y + dy;
                    if (xx < 0 || yy < 0 || xx >= KW || yy >= KH) continue;
                    top += GriBytes[(yy * KW + xx) * 4];
                    n++;
                }
            return n > 0 ? top / n : 0;
        }

        private void GriTikla(object sender, MouseEventArgs e)
        {
            if (GriKaynak == null || e.Button != MouseButtons.Left) return;
            if (tohumlar.Count >= MaxTohum)
            {
                Info.Text = "En fazla 10 nokta seçebilirsiniz. Yeni nokta için önce birini silin.";
                return;
            }
            int x, y;
            if (!picGri.TryGetImagePoint(e.Location, out x, out y)) return;

            using (ColorDialog cd = new ColorDialog())
            {
                cd.FullOpen = true;
                if (cd.ShowDialog() != DialogResult.OK) return;
                tohumlar.Add(new Tohum { X = x, Y = y, Renk = cd.Color, Y0 = Ortalama(x, y) });
            }
            ListeGuncelle();
            picGri.Invalidate();
        }

        private void ListeGuncelle()
        {
            liste.Controls.Clear();
            for (int i = 0; i < tohumlar.Count; i++)
            {
                Tohum t = tohumlar[i];
                double lum = 0.299 * t.Renk.R + 0.587 * t.Renk.G + 0.114 * t.Renk.B;
                liste.Controls.Add(new Label
                {
                    AutoSize = false,
                    Width = Math.Max(120, liste.Width - 30),
                    Height = 26,
                    Text = string.Format(" {0}) ({1}, {2})   R{3} G{4} B{5}", i + 1, t.X, t.Y, t.Renk.R, t.Renk.G, t.Renk.B),
                    BackColor = t.Renk,
                    ForeColor = lum > 140 ? Color.Black : Color.White,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Margin = new Padding(0, 0, 0, 3)
                });
            }
            Info.Text = string.Format("{0} / {1} nokta seçildi.", tohumlar.Count, MaxTohum);
        }

        private void TohumlariBoya(Graphics g)
        {
            if (picGri.Image == null) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Font f = new Font("Segoe UI", 8f, FontStyle.Bold))
            {
                for (int i = 0; i < tohumlar.Count; i++)
                {
                    PointF c = Cizim.ToCtrl(picGri, picGri.Image, new Point(tohumlar[i].X, tohumlar[i].Y));
                    using (SolidBrush br = new SolidBrush(tohumlar[i].Renk))
                        g.FillEllipse(br, c.X - 10, c.Y - 10, 20, 20);
                    using (Pen p = new Pen(Color.White, 2f))
                        g.DrawEllipse(p, c.X - 10, c.Y - 10, 20, 20);
                    g.DrawString((i + 1).ToString(), f, Brushes.Black, c.X - 4, c.Y - 7);
                }
            }
        }

        private void Renklendir()
        {
            if (!Hazir()) return;
            if (tohumlar.Count == 0)
            {
                MessageBox.Show("Önce resim üzerinde en az bir nokta seçip renk verin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Cursor.Current = Cursors.WaitCursor;

            int n = tohumlar.Count;
            double sy = sParlak.High;
            double ss = Math.Sqrt((double)KW * KW + (double)KH * KH) * sMesafe.High / 100.0;
            double dg = sDoygun.High / 100.0;
            double inv2sy = 1.0 / (2 * sy * sy), inv2ss = 1.0 / (2 * ss * ss);

            double[] tx = new double[n], ty = new double[n], ty0 = new double[n], cb = new double[n], cr = new double[n];
            for (int i = 0; i < n; i++)
            {
                Color c = tohumlar[i].Renk;
                tx[i] = tohumlar[i].X; ty[i] = tohumlar[i].Y; ty0[i] = tohumlar[i].Y0;
                cb[i] = 128 + (-0.168736 * c.R - 0.331264 * c.G + 0.5 * c.B);
                cr[i] = 128 + (0.5 * c.R - 0.418688 * c.G - 0.081312 * c.B);
            }

            byte[] o = new byte[GriBytes.Length];
            double[] us = new double[n];
            for (int y = 0; y < KH; y++)
            {
                for (int x = 0; x < KW; x++)
                {
                    int idx = (y * KW + x) * 4;
                    double Y = GriBytes[idx];

                    double umax = double.MinValue;
                    for (int i = 0; i < n; i++)
                    {
                        double dx = x - tx[i], dy = y - ty[i], dY = Y - ty0[i];
                        us[i] = -(dx * dx + dy * dy) * inv2ss - dY * dY * inv2sy;
                        if (us[i] > umax) umax = us[i];
                    }
                    double sw = 0, scb = 0, scr = 0;
                    for (int i = 0; i < n; i++)
                    {
                        double w = Math.Exp(us[i] - umax);
                        sw += w; scb += w * cb[i]; scr += w * cr[i];
                    }
                    double Cb = 128 + (scb / sw - 128) * dg;
                    double Cr = 128 + (scr / sw - 128) * dg;

                    o[idx] = Cizim.K(Y + 1.772 * (Cb - 128));
                    o[idx + 1] = Cizim.K(Y - 0.344136 * (Cb - 128) - 0.714136 * (Cr - 128));
                    o[idx + 2] = Cizim.K(Y + 1.402 * (Cr - 128));
                    o[idx + 3] = 255;
                }
            }
            SetImage(picRenk, ImageTools.FromBytes(o, KW, KH));
            Cursor.Current = Cursors.Default;
            Info.Text = string.Format("{0} noktadan renklendirildi. Gri seviye (parlaklık) korunur, renk bilgisi tohumlardan yayılır.", n);
        }
    }

    // ═════════════════════════ HAFTA 2 - ÖDEV 9 (GECE GÖRÜŞ ALGORİTMASI) ═════════════════════════
    // Sıra: gürültü azaltma → kontrast sınırları (germe) → orta nokta eğrisi (P→Q) → gama → bölgesel ışık → (isteğe bağlı) yeşil gece görüş tonu.
    public class Hafta02_Odev09 : Hafta02Taban
    {
        private readonly PixelBox picOrj = new PixelBox();
        private readonly PixelBox picYeni = new PixelBox();
        private readonly HistogramBox histOrj = new HistogramBox();
        private readonly HistogramBox histYeni = new HistogramBox { CubukRengi = Color.FromArgb(90, 200, 120) };
        private readonly RangeSlider sAralik = new RangeSlider();
        private readonly RangeSlider sP = new RangeSlider();
        private readonly RangeSlider sQ = new RangeSlider();
        private readonly RangeSlider sGama = new RangeSlider();
        private readonly RangeSlider sBlur = new RangeSlider();
        private readonly RangeSlider sYaricap = new RangeSlider();
        private readonly RangeSlider sGuc = new RangeSlider();
        private readonly CheckBox chkYesil;
        private readonly Label lblAralik, lblP, lblQ, lblGama, lblBlur, lblYaricap, lblGuc;
        private readonly List<Point> merkezler = new List<Point>();
        private int[] orijHist;

        public Hafta02_Odev09()
        {
            AddButton("Resim Yükle", (s, e) => YukleGoster(), 130);
            AddButton("Otomatik Ayarla", (s, e) => Otomatik(), 160);
            AddButton("Sıfırla", (s, e) => Sifirla(), 100);
            AddButton("Bölgeleri Temizle", (s, e) => { merkezler.Clear(); picOrj.Invalidate(); Isle(); }, 170);
            chkYesil = AddCheck("Gece görüş (yeşil)", 190);
            chkYesil.CheckedChanged += (s, e) => Isle();

            Tek(sP, 1, 254, 128);
            Tek(sQ, 1, 254, 128);
            Tek(sGama, 10, 300, 100);
            Tek(sBlur, 0, 3, 0);
            Tek(sYaricap, 10, 500, 120);
            Tek(sGuc, 0, 300, 100);
            sAralik.DegerAyarla(0, 255);
            foreach (RangeSlider r in new[] { sAralik, sP, sQ, sGama, sBlur, sYaricap, sGuc })
                r.DegerDegisti += (s, e) => Isle();

            FlowLayoutPanel sag = SagPanel(350);
            lblAralik = PanelEkle(sag, "Kontrast sınırları", sAralik);
            lblP = PanelEkle(sag, "Orta nokta P", sP);
            lblQ = PanelEkle(sag, "Hedef Q (P → Q: gölgeleri aç)", sQ);
            lblGama = PanelEkle(sag, "Gama", sGama);
            lblBlur = PanelEkle(sag, "Gürültü azaltma", sBlur);
            lblYaricap = PanelEkle(sag, "Bölgesel ışık: yarıçap", sYaricap);
            lblGuc = PanelEkle(sag, "Bölgesel ışık: güç", sGuc);

            histOrj.Ipucu = "Kırmızı: kontrast sınırları  |  Mavi: orta nokta P";
            histYeni.Ipucu = "Mavi: hedef Q";

            TableLayoutPanel t = Izgara(2, 2, 56f, 44f);
            t.Controls.Add(Kart("Orijinal gece görüntüsü (bölgesel ışık için tıklayın)", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Gece görüş sonucu", picYeni, null), 1, 0);
            t.Controls.Add(Kart("Orijinal histogram", histOrj, null), 0, 1);
            t.Controls.Add(Kart("Yeni histogram", histYeni, null), 1, 1);

            Panel govde = new Panel();
            govde.Controls.Add(t);
            govde.Controls.Add(sag);
            Build(govde);

            picOrj.MouseDown += (s, e) =>
            {
                int x, y;
                if (RenkKaynak == null || e.Button != MouseButtons.Left || !picOrj.TryGetImagePoint(e.Location, out x, out y)) return;
                merkezler.Add(new Point(x, y));
                picOrj.Invalidate();
                Isle();
            };
            picOrj.Paint += (s, e) => MerkezleriBoya(e.Graphics);

            Info.Text = "Resim yükleyin, \"Otomatik Ayarla\"ya basın, sonra sürgülerle ince ayar yapın. Resim üzerine tıklayarak bölgesel ışık artırın.";
        }

        private static void Tek(RangeSlider r, int min, int max, int v)
        {
            r.TekSurgu = true;
            r.Minimum = min;
            r.Maximum = max;
            r.DegerAyarla(min, v);
        }

        private void YukleGoster()
        {
            if (!Yukle()) return;
            merkezler.Clear();
            SetImage(picOrj, new Bitmap(RenkKaynak));
            orijHist = ParlaklikHistogram(RenkBytes);
            histOrj.Veri = orijHist;
            Otomatik();
        }

        private void Sifirla()
        {
            sAralik.DegerAyarla(0, 255);
            sP.DegerAyarla(1, 128);
            sQ.DegerAyarla(1, 128);
            sGama.DegerAyarla(10, 100);
            sBlur.DegerAyarla(0, 0);
            sGuc.DegerAyarla(0, 100);
            merkezler.Clear();
            picOrj.Invalidate();
            Isle();
        }

        // Histogramdan alt/üst sınırı bulur, ortalamayı yaklaşık 0,45'e getirecek gamayı hesaplar
        private void Otomatik()
        {
            if (RenkKaynak == null) return;
            int lo, hi;
            OtomatikSinir(orijHist, 0.005, out lo, out hi);
            double ort = Ort(orijHist);
            double n = (ort - lo) / Math.Max(1, hi - lo);
            n = Math.Max(0.02, Math.Min(0.98, n));
            double gama = Math.Max(0.2, Math.Min(1.5, Math.Log(0.45) / Math.Log(n)));

            sAralik.DegerAyarla(lo, hi);
            sP.DegerAyarla(1, 128);
            sQ.DegerAyarla(1, 128);
            sGama.DegerAyarla(10, (int)Math.Round(gama * 100));
            sBlur.DegerAyarla(0, 1);
            Isle();
        }

        private static byte[] Bulaniklastir(byte[] src, int w, int h, int r)
        {
            byte[] tmp = new byte[src.Length];
            byte[] o = new byte[src.Length];
            int k = 2 * r + 1;

            for (int y = 0; y < h; y++)
                for (int c = 0; c < 3; c++)
                {
                    int sum = 0;
                    for (int x = -r; x <= r; x++) sum += src[(y * w + Math.Max(0, Math.Min(w - 1, x))) * 4 + c];
                    for (int x = 0; x < w; x++)
                    {
                        tmp[(y * w + x) * 4 + c] = (byte)(sum / k);
                        int eski = Math.Max(0, x - r), yeni = Math.Min(w - 1, x + r + 1);
                        sum += src[(y * w + yeni) * 4 + c] - src[(y * w + eski) * 4 + c];
                    }
                }
            for (int x = 0; x < w; x++)
                for (int c = 0; c < 3; c++)
                {
                    int sum = 0;
                    for (int y = -r; y <= r; y++) sum += tmp[(Math.Max(0, Math.Min(h - 1, y)) * w + x) * 4 + c];
                    for (int y = 0; y < h; y++)
                    {
                        o[(y * w + x) * 4 + c] = (byte)(sum / k);
                        int eski = Math.Max(0, y - r), yeni = Math.Min(h - 1, y + r + 1);
                        sum += tmp[(yeni * w + x) * 4 + c] - tmp[(eski * w + x) * 4 + c];
                    }
                }
            for (int i = 3; i < o.Length; i += 4) o[i] = 255;
            return o;
        }

        private void Isle()
        {
            if (RenkKaynak == null) return;

            int lo = sAralik.Low, hi = Math.Max(sAralik.High, lo + 1);
            int P = sP.High, Q = sQ.High, br = sBlur.High;
            double gama = sGama.High / 100.0;
            int yr = sYaricap.High;
            double guc = sGuc.High / 100.0;

            lblAralik.Text = string.Format("Kontrast sınırları: {0} - {1}  (bu aralık 0-255'e gerilir)", lo, hi);
            lblP.Text = string.Format("Orta nokta P = {0}", P);
            lblQ.Text = string.Format("Hedef Q = {0}   ({1})", Q, Q > P ? "gölgeler açılır, parlaklar sıkışır" : Q < P ? "gölgeler koyulaşır" : "etkisiz");
            lblGama.Text = string.Format("Gama = {0:0.00}   (1'den küçük = aydınlatır)", gama);
            lblBlur.Text = br == 0 ? "Gürültü azaltma: kapalı" : string.Format("Gürültü azaltma yarıçapı = {0}", br);
            lblYaricap.Text = string.Format("Bölgesel ışık yarıçapı = {0} px   ({1} bölge)", yr, merkezler.Count);
            lblGuc.Text = string.Format("Bölgesel ışık gücü = %{0}", sGuc.High);

            byte[] kaynak = br > 0 ? Bulaniklastir(RenkBytes, KW, KH, br) : RenkBytes;

            byte[] lut = LutOlustur(v =>
            {
                double x = (v - lo) * 255.0 / (hi - lo);
                x = Math.Max(0, Math.Min(255, x));
                x = x <= P ? x * Q / P : Q + (x - P) * (255.0 - Q) / (255.0 - P);
                x = 255.0 * Math.Pow(x / 255.0, gama);
                return (int)Math.Round(x);
            });

            bool bolge = merkezler.Count > 0 && guc > 0;
            bool yesil = chkYesil.Checked;
            double s2 = 2.0 * yr * yr;
            Point[] mc = merkezler.ToArray();
            byte[] o = new byte[kaynak.Length];

            for (int y = 0; y < KH; y++)
            {
                for (int x = 0; x < KW; x++)
                {
                    double f = 1;
                    if (bolge)
                    {
                        double m = 0;
                        for (int q = 0; q < mc.Length; q++)
                        {
                            double dx = x - mc[q].X, dy = y - mc[q].Y, d2 = dx * dx + dy * dy;
                            if (d2 > 4.5 * s2) continue;
                            double wg = Math.Exp(-d2 / s2);
                            if (wg > m) m = wg;
                        }
                        f = 1 + guc * m;
                    }

                    int i = (y * KW + x) * 4;
                    int b0 = lut[kaynak[i]], g0 = lut[kaynak[i + 1]], r0 = lut[kaynak[i + 2]];
                    if (f > 1)
                    {
                        b0 = Math.Min(255, (int)(b0 * f));
                        g0 = Math.Min(255, (int)(g0 * f));
                        r0 = Math.Min(255, (int)(r0 * f));
                    }
                    if (yesil)
                    {
                        int lum = (int)(0.299 * r0 + 0.587 * g0 + 0.114 * b0);
                        r0 = (int)(lum * 0.2); g0 = lum; b0 = (int)(lum * 0.25);
                    }
                    o[i] = (byte)b0; o[i + 1] = (byte)g0; o[i + 2] = (byte)r0; o[i + 3] = 255;
                }
            }

            SetImage(picYeni, ImageTools.FromBytes(o, KW, KH));
            histYeni.Veri = ParlaklikHistogram(o);
            histOrj.IsaretAyarla(lo, hi);
            histOrj.PivotAyarla((int)Math.Round(lo + P * (hi - lo) / 255.0));
            histYeni.PivotAyarla(Q);
            Info.Text = string.Format("Aralık {0}-{1}, P {2} → Q {3}, gama {4:0.00}, gürültü azaltma {5}, bölgesel ışık {6} bölge.", lo, hi, P, Q, gama, br, merkezler.Count);
        }

        private void MerkezleriBoya(Graphics g)
        {
            if (picOrj.Image == null || merkezler.Count == 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PointF o0 = Cizim.ToCtrl(picOrj, picOrj.Image, new Point(0, 0));
            PointF o1 = Cizim.ToCtrl(picOrj, picOrj.Image, new Point(1, 0));
            float olcek = o1.X - o0.X;
            float r = sYaricap.High * olcek;

            using (Pen p = new Pen(Color.FromArgb(230, 255, 220, 0), 2f) { DashStyle = DashStyle.Dash })
            {
                foreach (Point m in merkezler)
                {
                    PointF c = Cizim.ToCtrl(picOrj, picOrj.Image, m);
                    g.DrawEllipse(p, c.X - r, c.Y - r, 2 * r, 2 * r);
                    g.FillEllipse(Brushes.Yellow, c.X - 4, c.Y - 4, 8, 8);
                }
            }
        }
    }

    // ═════════════════════════ HAFTA 2 - ÖDEV 10 (KİŞİYE ÖZEL RENK PALETİ) ═════════════════════════
    // Mantık: bir renk = (R, G, B) → 256 x 256 x 256 = 16.777.216 renk.
    //  1) "16.777.216 Renk Haritası": 4096 x 4096 piksel = 16.777.216 piksel. 16 x 16 kare: kare numarası = B (0-255),
    //     karenin içinde yatay = R, dikey = G. Böylece her renk haritada tam bir kez bulunur.
    //  2) "Renk Düzlemi": yatay = ton (H), dikey = doygunluk (S) - seçmesi daha kolay.
    //  3) Ortadaki renk seçilince yandaki şerit o rengin açıktan koyuya tonlarını gösterir.
    public class Hafta02_Odev10 : Hafta02Taban
    {
        private readonly PictureBox picAlan = new PictureBox();
        private readonly TonSeridi serit = new TonSeridi();
        private readonly Panel onizleme = new Panel();
        private readonly Label lblRgb = new Label();
        private readonly FlowLayoutPanel palet = new FlowLayoutPanel();
        private readonly TextBox tbR, tbG, tbB;
        private readonly ToolTip tip = new ToolTip();
        private bool hslMod = true, guncelleniyor;
        private Color son = Color.FromArgb(65, 177, 121);

        public Hafta02_Odev10()
        {
            AddButton("Renk Düzlemi (H-S)", (s, e) => HslGoster(), 190);
            AddButton("16.777.216 Renk Haritası", (s, e) => TumRenkGoster(), 230);
            tbR = AddKutu("R:", "", false);
            tbG = AddKutu("G:", "", false);
            tbB = AddKutu("B:", "", false);
            tbR.TextChanged += (s, e) => KutuDegisti();
            tbG.TextChanged += (s, e) => KutuDegisti();
            tbB.TextChanged += (s, e) => KutuDegisti();
            AddButton("Rengi Kaydet", (s, e) => Kaydet(), 150);
            AddButton("Paleti Temizle", (s, e) => palet.Controls.Clear(), 150);

            picAlan.Dock = DockStyle.Fill;
            picAlan.SizeMode = PictureBoxSizeMode.StretchImage;
            picAlan.Cursor = Cursors.Cross;
            picAlan.MouseDown += AlanTikla;
            picAlan.MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) AlanTikla(s, e); };

            serit.Dock = DockStyle.Right;
            serit.Width = 80;
            serit.Secildi += (s, e) => SonAyarla(serit.RenkAt(serit.Oran));

            onizleme.Dock = DockStyle.Right;
            onizleme.Width = 180;
            lblRgb.Dock = DockStyle.Bottom;
            lblRgb.Height = 64;
            lblRgb.BackColor = Color.White;
            lblRgb.ForeColor = Theme.Text;
            lblRgb.Font = Theme.F(11f, FontStyle.Bold);
            lblRgb.TextAlign = ContentAlignment.MiddleCenter;
            onizleme.Controls.Add(lblRgb);

            palet.Dock = DockStyle.Fill;
            palet.AutoScroll = true;
            palet.BackColor = Color.White;
            Label paletBaslik = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Text = "  Özel paletim (kaydedilen renkler) - tıkla: seç, sağ tık: sil",
                Font = Theme.F(9.5f, FontStyle.Bold),
                ForeColor = Theme.Text,
                BackColor = Color.White
            };
            Panel paletKart = new Panel { Dock = DockStyle.Bottom, Height = 96, BackColor = Color.White };
            paletKart.Controls.Add(palet);        // Fill
            paletKart.Controls.Add(paletBaslik);  // Top

            Panel govde = new Panel();
            govde.Controls.Add(picAlan);      // Fill
            govde.Controls.Add(serit);        // Right
            govde.Controls.Add(onizleme);     // Right (en sağda)
            govde.Controls.Add(paletKart);    // Bottom
            Build(govde);

            HslGoster();
            BazAyarla(son);
        }

        private void HslGoster()
        {
            hslMod = true;
            const int W = 360, H = 256;
            byte[] px = new byte[W * H * 4];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color c = Cizim.Hsl(x, 1.0 - y / (H - 1.0), 0.5);
                    int i = (y * W + x) * 4;
                    px[i] = c.B; px[i + 1] = c.G; px[i + 2] = c.R; px[i + 3] = 255;
                }
            GoruntuAyarla(ImageTools.FromBytes(px, W, H));
            Info.Text = "Renk düzlemi: yatay = ton (0-360°), dikey = doygunluk. Bir renge tıklayın, yandaki şeritten açıktan koyuya tonunu seçin.";
        }

        private void TumRenkGoster()
        {
            hslMod = false;
            const int N = 1024;
            byte[] px = new byte[N * N * 4];
            for (int dy = 0; dy < N; dy++)
                for (int dx = 0; dx < N; dx++)
                {
                    Color c = HaritaRengi(dx, dy);
                    int i = (dy * N + dx) * 4;
                    px[i] = c.B; px[i + 1] = c.G; px[i + 2] = c.R; px[i + 3] = 255;
                }
            GoruntuAyarla(ImageTools.FromBytes(px, N, N));
            Info.Text = "4096 x 4096 = 16.777.216 piksel: 16 x 16 kare (kare no = B), karede yatay = R, dikey = G. Ekranda her 4. piksel gösterilir; istediğiniz tam rengi R, G, B kutularına yazarak da seçebilirsiniz.";
        }

        // Görüntülenen (dx, dy) noktasının, 4096 x 4096 haritadaki (her 4. piksel) rengi
        private static Color HaritaRengi(int dx, int dy)
        {
            int sx = dx * 4, sy = dy * 4;
            int b = (sy / 256) * 16 + (sx / 256);
            return Color.FromArgb(sx % 256, sy % 256, b);
        }

        private void GoruntuAyarla(Image yeni)
        {
            Image eski = picAlan.Image;
            picAlan.Image = yeni;
            if (eski != null) eski.Dispose();
        }

        private void AlanTikla(object sender, MouseEventArgs e)
        {
            if (picAlan.Image == null) return;
            int w = picAlan.ClientSize.Width, h = picAlan.ClientSize.Height;
            if (e.X < 0 || e.Y < 0 || e.X >= w || e.Y >= h) return;

            Color c;
            if (hslMod)
                c = Cizim.Hsl(e.X * 360.0 / w, Math.Max(0, Math.Min(1, 1.0 - e.Y / (double)(h - 1))), 0.5);
            else
                c = HaritaRengi(e.X * 1024 / w, e.Y * 1024 / h);
            BazAyarla(c);
        }

        // Ortadan seçilen renk → şerit o rengin tonlarını gösterir; şeritte seçim yapılmadıysa son renk = taban renk
        private void BazAyarla(Color c)
        {
            serit.Ayarla(c, 0.5f);
            SonAyarla(c);
        }

        private void SonAyarla(Color c)
        {
            son = c;
            guncelleniyor = true;
            tbR.Text = c.R.ToString();
            tbG.Text = c.G.ToString();
            tbB.Text = c.B.ToString();
            guncelleniyor = false;
            Onizle(c);
        }

        private void Onizle(Color c)
        {
            onizleme.BackColor = c;
            lblRgb.Text = string.Format("R: {0}   G: {1}   B: {2}\n#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        private void KutuDegisti()
        {
            if (guncelleniyor) return;
            int r, g, b;
            if (!int.TryParse(tbR.Text, out r) || !int.TryParse(tbG.Text, out g) || !int.TryParse(tbB.Text, out b)) return;
            if (r < 0 || r > 255 || g < 0 || g > 255 || b < 0 || b > 255) return;
            Color c = Color.FromArgb(r, g, b);
            son = c;
            serit.Ayarla(c, 0.5f);
            Onizle(c);
        }

        private void Kaydet()
        {
            Color c = son;
            Panel p = new Panel
            {
                Width = 48,
                Height = 48,
                Margin = new Padding(4),
                BackColor = c,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            tip.SetToolTip(p, string.Format("R={0}  G={1}  B={2}   #{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B));
            p.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right) { palet.Controls.Remove(p); p.Dispose(); }
                else BazAyarla(c);
            };
            palet.Controls.Add(p);
            Info.Text = string.Format("Kaydedildi: R={0}  G={1}  B={2}   (paletinizde {3} renk var)", c.R, c.G, c.B, palet.Controls.Count);
        }
    }

    // ═════════════════════════ HAFTA 2 - ARAŞTIRMA 1 (24 BİT RESİM 8 BİT OLARAK NASIL SAKLANIR?) ═════════════════════════
    // Gri resmi 24 bit (R=G=B) ve 8 bit (paletli) saklayıp bellek farkını ölçer; renkli resmi de 8 bit (3-3-2) yapar.
    public class Hafta02_Arastirma01 : Hafta02Taban
    {
        private readonly PixelBox pic24 = new PixelBox();
        private readonly PixelBox pic8 = new PixelBox();
        private readonly PixelBox picPalet = new PixelBox();
        private readonly RichTextBox rapor = new RichTextBox();
        private Label cap24, cap8;

        public Hafta02_Arastirma01()
        {
            AddButton("Resim Yükle", (s, e) => { if (Yukle()) Goster(true); }, 130);
            AddButton("Gri Resim: 24 bit ve 8 bit", (s, e) => Goster(true), 240);
            AddButton("Renkli Resim: 24 bit → 8 bit (3-3-2)", (s, e) => Goster(false), 320);

            rapor.ReadOnly = true;
            rapor.BorderStyle = BorderStyle.None;
            rapor.BackColor = Color.White;
            rapor.Font = new Font("Consolas", 9.5f);

            TableLayoutPanel t = Izgara(3, 2, 56f, 44f);
            t.Controls.Add(Kart("24 bit", pic24, null, out cap24), 0, 0);
            t.Controls.Add(Kart("8 bit", pic8, null, out cap8), 1, 0);
            t.Controls.Add(Kart("Palet (256 renk tablosu)", picPalet, null), 2, 0);
            Panel rk = Kart("Araştırma ve bellek ölçümü", rapor, null);
            t.Controls.Add(rk, 0, 1);
            t.SetColumnSpan(rk, 3);

            Build(t);
            rapor.Text = "Bir resim yükleyin, sonra \"Gri Resim\" veya \"Renkli Resim\" butonuna basın.";
            Info.Text = "Resim yükleyin (en fazla 1000 piksel). Gri ve renkli resmin 24 bit / 8 bit saklanma farkı ölçülür.";
        }

        private static Bitmap Bmp24(byte[] bgra, int w, int h)
        {
            Bitmap b = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            byte[] satir = new byte[Math.Abs(d.Stride)];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int s = (y * w + x) * 4;
                    satir[x * 3] = bgra[s];
                    satir[x * 3 + 1] = bgra[s + 1];
                    satir[x * 3 + 2] = bgra[s + 2];
                }
                Marshal.Copy(satir, 0, IntPtr.Add(d.Scan0, y * d.Stride), satir.Length);
            }
            b.UnlockBits(d);
            return b;
        }

        private static Bitmap Bmp8(byte[] idx, int w, int h, Color[] pal)
        {
            Bitmap b = new Bitmap(w, h, PixelFormat.Format8bppIndexed);
            ColorPalette cp = b.Palette;
            for (int i = 0; i < 256; i++) cp.Entries[i] = pal[i];
            b.Palette = cp;

            BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format8bppIndexed);
            byte[] satir = new byte[Math.Abs(d.Stride)];
            for (int y = 0; y < h; y++)
            {
                Array.Copy(idx, y * w, satir, 0, w);
                Marshal.Copy(satir, 0, IntPtr.Add(d.Scan0, y * d.Stride), satir.Length);
            }
            b.UnlockBits(d);
            return b;
        }

        private static Bitmap PaletResmi(Color[] pal)
        {
            Bitmap b = new Bitmap(256, 256);
            using (Graphics g = Graphics.FromImage(b))
            {
                for (int i = 0; i < 256; i++)
                    using (SolidBrush br = new SolidBrush(pal[i]))
                        g.FillRectangle(br, (i % 16) * 16, (i / 16) * 16, 16, 16);
            }
            return b;
        }

        private static int Stride(Bitmap b)
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, b.PixelFormat);
            int s = Math.Abs(d.Stride);
            b.UnlockBits(d);
            return s;
        }

        private static long BmpBoyutu(Bitmap b)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                b.Save(ms, ImageFormat.Bmp);
                return ms.Length;
            }
        }

        private void Goster(bool gri)
        {
            if (!Hazir()) return;
            int n = KW * KH;
            Color[] pal = new Color[256];
            byte[] idx = new byte[n];
            Bitmap b24;
            double hata = 0;

            if (gri)
            {
                b24 = Bmp24(GriBytes, KW, KH);                       // R = G = B → aynı değer üç kez saklanır
                for (int i = 0; i < 256; i++) pal[i] = Color.FromArgb(i, i, i);
                for (int i = 0; i < n; i++) idx[i] = GriBytes[i * 4];
                cap24.Text = "Gri resim - 24 bit (piksel başına 3 bayt, R = G = B)";
                cap8.Text = "Gri resim - 8 bit (piksel başına 1 bayt, palet = gri ton)";
            }
            else
            {
                b24 = Bmp24(RenkBytes, KW, KH);
                // 3-3-2 paketleme: bayt = RRRGGGBB (kırmızı 3 bit, yeşil 3 bit, mavi 2 bit)
                for (int i = 0; i < 256; i++)
                    pal[i] = Color.FromArgb((i >> 5) * 255 / 7, ((i >> 2) & 7) * 255 / 7, (i & 3) * 255 / 3);
                long toplam = 0;
                for (int i = 0; i < n; i++)
                {
                    int k = i * 4;
                    int ix = ((RenkBytes[k + 2] >> 5) << 5) | ((RenkBytes[k + 1] >> 5) << 2) | (RenkBytes[k] >> 6);
                    idx[i] = (byte)ix;
                    toplam += Math.Abs(RenkBytes[k + 2] - pal[ix].R) + Math.Abs(RenkBytes[k + 1] - pal[ix].G) + Math.Abs(RenkBytes[k] - pal[ix].B);
                }
                hata = toplam / (3.0 * n);
                cap24.Text = "Renkli resim - 24 bit (piksel başına 3 bayt)";
                cap8.Text = "Renkli resim - 8 bit (3-3-2, piksel başına 1 bayt)";
            }

            Bitmap b8 = Bmp8(idx, KW, KH, pal);
            SetImage(pic24, b24);
            SetImage(pic8, b8);
            SetImage(picPalet, PaletResmi(pal));
            Rapor(b24, b8, gri, hata);
        }

        private static string Sat(string a, string b, string c)
        {
            return string.Format("   {0,-40}{1,26}{2,26}", a, b, c);
        }

        private void Rapor(Bitmap b24, Bitmap b8, bool gri, double hata)
        {
            long n = (long)b24.Width * b24.Height;
            long s24 = (long)Stride(b24) * b24.Height, s8 = (long)Stride(b8) * b8.Height;
            long f24 = BmpBoyutu(b24), f8 = BmpBoyutu(b8);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ARAŞTIRMA: 24 BİT RESİM 8 BİT OLARAK NASIL SAKLANIR?");
            sb.AppendLine();
            sb.AppendLine("1) 24 bit (gerçek renk): Her pikselin rengi 3 ayrı bayttır: R, G ve B (her biri 0-255). Piksel başına 24 bit = 3 bayt,");
            sb.AppendLine("   256 x 256 x 256 = 16.777.216 farklı renk saklanabilir.");
            sb.AppendLine();
            sb.AppendLine("2) 8 bit (tek renk formatı): Piksel başına yalnızca 1 bayt (256 değer) vardır. Renk iki yolla saklanır:");
            sb.AppendLine("   a) PALETLİ (İNDEKSLİ) RENK: Resimle birlikte 256 satırlık bir renk tablosu (palet) saklanır. Her palet satırı 24 bit bir renktir.");
            sb.AppendLine("      Pikselin 1 baytlık değeri rengin kendisi değil, paletteki satır numarasıdır (indeks). Gösterirken piksel değeri ile palet");
            sb.AppendLine("      aranır: renk = palet[piksel]. Resim ancak 256 rengi aşmıyorsa kayıpsızdır; fazla renkli resimlerde renkler 256 renge");
            sb.AppendLine("      indirgenir (renk nicemleme: median-cut, octree vb. ile resme uygun palet seçilir). BMP, GIF ve PNG-8 böyle saklar.");
            sb.AppendLine("   b) SABİT PAKETLEME (3-3-2): Bayt içine R için 3, G için 3, B için 2 bit konur (RRRGGGBB). Palet sabittir ve saklanmaz;");
            sb.AppendLine("      ama her kanal çok az seviyeye indiği için kayıp büyüktür (R ve G 8, B 4 seviye). Aşağıdaki \"Renkli Resim\" bunu kullanır.");
            sb.AppendLine();
            sb.AppendLine("3) Gri ton resim: 256 gri seviye zaten 1 bayta sığar. 8 bit saklarsak (palet = 0..255 gri ton) bilgi kaybı olmaz. 24 bit saklarsak");
            sb.AppendLine("   aynı değer R, G ve B olarak üç kez yazılır (R = G = B); görüntü aynıdır ama bellek yaklaşık 3 kat artar.");
            sb.AppendLine();
            sb.AppendLine(string.Format("ÖLÇÜM ({0} x {1} = {2:N0} piksel, {3} resim)", b24.Width, b24.Height, n, gri ? "gri" : "renkli"));
            sb.AppendLine(Sat("", "24 bit (RGB)", "8 bit (indeksli)"));
            sb.AppendLine(Sat("Piksel başına bayt", "3", "1"));
            sb.AppendLine(Sat("Teorik piksel verisi (G x Y x bayt)", (n * 3).ToString("N0") + " bayt", n.ToString("N0") + " bayt"));
            sb.AppendLine(Sat("Gerçek bellek (satırlar 4 bayta hizalı)", s24.ToString("N0") + " bayt", s8.ToString("N0") + " bayt"));
            sb.AppendLine(Sat("Palet (renk tablosu)", "yok", "256 x 4 = 1.024 bayt"));
            sb.AppendLine(Sat("BMP dosya boyutu (başlık+palet+piksel)", f24.ToString("N0") + " bayt", f8.ToString("N0") + " bayt"));
            sb.AppendLine(Sat("Dosya boyutu (KB)", (f24 / 1024.0).ToString("N1") + " KB", (f8 / 1024.0).ToString("N1") + " KB"));
            sb.AppendLine();
            sb.AppendLine(string.Format("SONUÇ: 8 bit saklama, 24 bit saklamaya göre {0:N0} bayt (%{1:0.0}) daha az yer kaplar; oran {2:0.00} kat.",
                f24 - f8, 100.0 * (f24 - f8) / f24, f24 / (double)f8));
            if (gri)
                sb.AppendLine("Gri resimde iki saklama biçimi görüntü olarak birebir aynıdır (kayıpsız); fark yalnızca bellektedir.");
            else
                sb.AppendLine(string.Format("Renkli resimde 8 bit (3-3-2) saklama yer kazandırır ama kayıplıdır: piksel başına ortalama renk hatası {0:0.0} (0-255 ölçeğinde); düz renk geçişlerinde bantlaşma görülür.", hata));
            rapor.Text = sb.ToString();
            Info.Text = string.Format("24 bit: {0:N0} bayt   |   8 bit: {1:N0} bayt   |   oran {2:0.00}x", s24, s8, s24 / (double)s8);
        }
    }

    // ═════════════════════════ HAFTA 2 - ARAŞTIRMA 2 (GRİ RESİM RENKLİ RESME NASIL DÖNÜŞTÜRÜLÜR?) ═════════════════════════
    // Üç yöntem karşılaştırılır: sepya (tek ton), yalancı renk (renk tablosu), referans resimden renk aktarımı.
    // (Ödev 8'deki tohum noktası yöntemi dördüncü yaklaşımdır.)
    public class Hafta02_Arastirma02 : Hafta02Taban
    {
        private class Ornek
        {
            public float Y, S, Cb, Cr;
        }

        private readonly PixelBox picGri = new PixelBox();
        private readonly PixelBox picSonuc = new PixelBox();
        private readonly PixelBox picRef = new PixelBox();
        private readonly RichTextBox rapor = new RichTextBox();
        private readonly NumericUpDown nudYumusat;
        private Label capSonuc;
        private byte[] refBytes;
        private int refW, refH;

        public Hafta02_Arastirma02()
        {
            AddButton("Gri Resim Yükle", (s, e) => GriYukle(), 160);
            AddButton("Referans Resim Yükle", (s, e) => RefYukle(), 190);
            AddButton("Sepya", (s, e) => Sepya(), 100);
            AddButton("Yalancı Renk", (s, e) => YalanciRenk(), 140);
            AddLabel("Yumuşatma:", 90);
            nudYumusat = AddNumeric(0, 10, 3, 70);
            AddButton("Referanstan Renklendir", (s, e) => ReferansRenk(), 210);

            rapor.ReadOnly = true;
            rapor.BorderStyle = BorderStyle.None;
            rapor.BackColor = Color.White;
            rapor.Font = Theme.F(10f);
            rapor.Text = ArastirmaMetni();

            TableLayoutPanel t = Izgara(3, 2, 50f, 50f);
            t.Controls.Add(Kart("Siyah-beyaz (hedef) resim", picGri, null), 0, 0);
            t.Controls.Add(Kart("Sonuç", picSonuc, null, out capSonuc), 1, 0);
            t.Controls.Add(Kart("Referans renkli resim", picRef, null), 2, 0);
            Panel rk = Kart("Araştırma", rapor, null);
            t.Controls.Add(rk, 0, 1);
            t.SetColumnSpan(rk, 3);

            Build(t);
            Info.Text = "Gri resim yükleyin (renkli de olur, griye çevrilir). Referans olarak benzer sahneden renkli bir resim yükleyip \"Referanstan Renklendir\"e basın.";
        }

        private void GriYukle()
        {
            if (!Yukle()) return;
            SetImage(picGri, new Bitmap(GriKaynak));
            SetImage(picSonuc, null);
        }

        private void RefYukle()
        {
            Bitmap b = Kanal.Yukle(1000);
            if (b == null) return;
            refBytes = ImageTools.GetBytes(b, out refW, out refH);
            SetImage(picRef, b);
        }

        private void Sepya()
        {
            if (!Hazir()) return;
            byte[] lr = LutOlustur(v => (int)(v + 25.0 * v / 255.0));
            byte[] lg = LutOlustur(v => (int)(v * 0.84));
            byte[] lb = LutOlustur(v => (int)(v * 0.62));
            SetImage(picSonuc, LutUygula(GriBytes, lr, lg, lb));
            capSonuc.Text = "Sepya: tek bir ton, doğal renk değil";
            Info.Text = "Sepya: parlaklığa göre tek renk tonu verilir; gerçek renk bilgisi yoktur.";
        }

        private void YalanciRenk()
        {
            if (!Hazir()) return;
            // Parlaklık → renk tablosu (mavi - camgöbeği - yeşil - sarı - kırmızı)
            Color[] durak =
            {
                Color.FromArgb(0, 0, 160), Color.FromArgb(0, 200, 255), Color.FromArgb(60, 220, 60),
                Color.FromArgb(255, 230, 0), Color.FromArgb(220, 0, 0)
            };
            Color[] tablo = new Color[256];
            for (int v = 0; v < 256; v++)
            {
                double p = v / 255.0 * (durak.Length - 1);
                int i = Math.Min(durak.Length - 2, (int)p);
                tablo[v] = Cizim.Karistir(durak[i], durak[i + 1], p - i);
            }
            byte[] lr = LutOlustur(v => tablo[v].R);
            byte[] lg = LutOlustur(v => tablo[v].G);
            byte[] lb = LutOlustur(v => tablo[v].B);
            SetImage(picSonuc, LutUygula(GriBytes, lr, lg, lb));
            capSonuc.Text = "Yalancı renk (renk tablosu)";
            Info.Text = "Yalancı renk: her gri seviyeye sabit bir renk atanır. Analiz için kullanışlıdır ama gerçek renkleri vermez.";
        }

        private static float YerelStd(byte[] y, int w, int h, int cx, int cy)
        {
            int top = 0, top2 = 0, n = 0;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int xx = cx + dx, yy = cy + dy;
                    if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                    int v = y[yy * w + xx];
                    top += v; top2 += v * v; n++;
                }
            double ort = (double)top / n;
            return (float)Math.Sqrt(Math.Max(0, (double)top2 / n - ort * ort));
        }

        private static int AltSinir(Ornek[] a, float y)
        {
            int lo = 0, hi = a.Length;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (a[mid].Y < y) lo = mid + 1; else hi = mid;
            }
            return lo;
        }

        private static float[] KutuBulanik(float[] p, int w, int h, int r)
        {
            if (r <= 0) return p;
            float[] t = new float[p.Length], o = new float[p.Length];
            int k = 2 * r + 1;
            for (int y = 0; y < h; y++)
            {
                double sum = 0;
                for (int x = -r; x <= r; x++) sum += p[y * w + Math.Max(0, Math.Min(w - 1, x))];
                for (int x = 0; x < w; x++)
                {
                    t[y * w + x] = (float)(sum / k);
                    sum += p[y * w + Math.Min(w - 1, x + r + 1)] - p[y * w + Math.Max(0, x - r)];
                }
            }
            for (int x = 0; x < w; x++)
            {
                double sum = 0;
                for (int y = -r; y <= r; y++) sum += t[Math.Max(0, Math.Min(h - 1, y)) * w + x];
                for (int y = 0; y < h; y++)
                {
                    o[y * w + x] = (float)(sum / k);
                    sum += t[Math.Min(h - 1, y + r + 1) * w + x] - t[Math.Max(0, y - r) * w + x];
                }
            }
            return o;
        }

        // Welsh ve ark. (2002) fikri: hedef pikselin parlaklığı + yerel dokusu (standart sapma) referanstaki en benzer pikselle
        // eşlenir ve o pikselin RENK bileşenleri (Cb, Cr) kopyalanır. Parlaklık (Y) hedefin kendisinden korunur.
        private void ReferansRenk()
        {
            if (!Hazir()) return;
            if (refBytes == null)
            {
                MessageBox.Show("Önce referans olarak renkli bir resim yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Cursor.Current = Cursors.WaitCursor;

            // Referansın parlaklık düzlemi
            byte[] yRef = new byte[refW * refH];
            for (int i = 0; i < yRef.Length; i++)
                yRef[i] = Cizim.K(0.299 * refBytes[i * 4 + 2] + 0.587 * refBytes[i * 4 + 1] + 0.114 * refBytes[i * 4]);

            // Referanstan ızgara şeklinde örnekler (yaklaşık 4000 adet)
            int adim = Math.Max(2, (int)Math.Sqrt((double)refW * refH / 4000.0));
            List<Ornek> liste = new List<Ornek>();
            for (int y = 2; y < refH - 2; y += adim)
                for (int x = 2; x < refW - 2; x += adim)
                {
                    int i = (y * refW + x) * 4;
                    double R = refBytes[i + 2], G = refBytes[i + 1], B = refBytes[i];
                    Ornek o = new Ornek();
                    o.Y = yRef[y * refW + x];
                    o.S = YerelStd(yRef, refW, refH, x, y);
                    o.Cb = (float)(128 + (-0.168736 * R - 0.331264 * G + 0.5 * B));
                    o.Cr = (float)(128 + (0.5 * R - 0.418688 * G - 0.081312 * B));
                    liste.Add(o);
                }
            Ornek[] ornek = liste.ToArray();
            Array.Sort(ornek, (a, b) => a.Y.CompareTo(b.Y));

            // Hedefin parlaklık düzlemi
            int n = KW * KH;
            byte[] yH = new byte[n];
            for (int i = 0; i < n; i++) yH[i] = GriBytes[i * 4];

            // Her hedef piksel için parlaklığı ve dokusu en yakın referans örneğini bul
            float[] cb = new float[n], cr = new float[n];
            const int K = 24;
            for (int y = 0; y < KH; y++)
                for (int x = 0; x < KW; x++)
                {
                    int p = y * KW + x;
                    float yv = yH[p];
                    float s = YerelStd(yH, KW, KH, x, y);
                    int pos = AltSinir(ornek, yv);
                    float en = float.MaxValue;
                    int bi = Math.Min(pos, ornek.Length - 1);
                    for (int j = Math.Max(0, pos - K); j < Math.Min(ornek.Length, pos + K); j++)
                    {
                        float c = Math.Abs(ornek[j].Y - yv) + 0.8f * Math.Abs(ornek[j].S - s);
                        if (c < en) { en = c; bi = j; }
                    }
                    cb[p] = ornek[bi].Cb;
                    cr[p] = ornek[bi].Cr;
                }

            // Komşu pikseller benzer renk almalı: renk düzlemlerini yumuşat
            int r2 = (int)nudYumusat.Value;
            cb = KutuBulanik(cb, KW, KH, r2);
            cr = KutuBulanik(cr, KW, KH, r2);

            byte[] o2 = new byte[GriBytes.Length];
            for (int i = 0; i < n; i++)
            {
                double Y = yH[i], Cb = cb[i], Cr = cr[i];
                int k = i * 4;
                o2[k] = Cizim.K(Y + 1.772 * (Cb - 128));
                o2[k + 1] = Cizim.K(Y - 0.344136 * (Cb - 128) - 0.714136 * (Cr - 128));
                o2[k + 2] = Cizim.K(Y + 1.402 * (Cr - 128));
                o2[k + 3] = 255;
            }
            SetImage(picSonuc, ImageTools.FromBytes(o2, KW, KH));
            capSonuc.Text = "Referanstan renk aktarımı";
            Cursor.Current = Cursors.Default;
            Info.Text = string.Format("{0:N0} referans örneğinden renk aktarıldı (yumuşatma {1}). Referans ne kadar benzer sahneyse sonuç o kadar iyidir.", ornek.Length, r2);
        }

        private static string ArastirmaMetni()
        {
            return
"ARAŞTIRMA: GRİ RESİM RENKLİ RESME NASIL DÖNÜŞTÜRÜLÜR?\n\n" +
"Temel sorun: Renkli → gri dönüşümü (0,299R + 0,587G + 0,114B) üç sayıyı tek sayıya indirir ve geri alınamaz. Aynı gri değere çok sayıda farklı renk karşılık gelir; yani problem \"belirsizdir\" (ill-posed). Bu yüzden renk hesaplanamaz, TAHMİN edilir. Yöntemlerin çoğu parlaklığı (Y veya Lab'daki L) aynen korur, yalnızca renk bilgisini (Cb, Cr veya Lab'daki a, b) tahmin eder.\n\n" +
"1) Tek ton / yalancı renk (pseudo-color): Her gri seviyeye sabit bir renk atanır (sepya, renk tablosu). Çok basittir ama aynı parlaklıktaki gökyüzü ile çimen aynı rengi alır; gerçek renkleri vermez. Termal ve tıbbi görüntülerde analiz için kullanılır. (Bu sayfadaki \"Sepya\" ve \"Yalancı Renk\" butonları)\n\n" +
"2) Kullanıcı ipuçlu (tohum / fırça darbesi) yayma: Kullanıcı birkaç noktaya renk verir; renk, parlaklığı benzer komşu piksellere yayılır (Levin ve ark., \"Colorization using Optimization\", 2004). Ödev 8'de yazdığımız algoritma bu fikrin basit biçimidir. Zhang ve ark.'nın sonraki çalışması (Interactive Deep Colorization, 2017) bu fikri derin öğrenme ile birleştirir: algoritma önce kendisi renklendirir, kullanıcı ipucu verdikçe düzeltir.\n\n" +
"3) Referans resimden renk aktarımı (Welsh ve ark., 2002): Renkli bir referans resim seçilir. Hedefteki her piksel için referansta parlaklığı ve yerel dokusu (standart sapma) en benzer piksel bulunur, o pikselin renk bileşenleri kopyalanır; sonra renk düzlemi yumuşatılır. Referans benzer sahne ise iyi sonuç verir, farklı sahne ise yanlış renkler üretir. (\"Referanstan Renklendir\" butonu)\n\n" +
"4) Derin öğrenme ile otomatik renklendirme: Slayttaki bağlantıdaki uygulama (Algorithmia demosu), Zhang, Isola ve Efros'un \"Colorful Image Colorization\" (ECCV 2016) algoritmasını çalıştırıyordu. Evrişimli sinir ağı, bir milyondan fazla renkli fotoğraftan \"çimen yeşil, gökyüzü mavi, ten rengi şöyle\" gibi örüntüleri öğrenir ve gri resmin L kanalından a, b renk kanallarını tahmin eder. Yazarlar amacın gerçek rengi birebir bulmak değil, insanı kandırabilecek MAKUL bir renklendirme üretmek olduğunu belirtir. Aynı alandaki diğer çalışma: Iizuka ve ark., \"Let there be Color!\" (SIGGRAPH 2016). Zhang yöntemi her piksel için tek bir ortalama renk tahmin etmek yerine renklerin olasılık dağılımını (313 renk sınıfı) tahmin eder; çünkü ortalama renk, soluk gri-kahverengi tonlara yol açar.\n\n" +
"UYGULAMANIN BAŞARISI HAKKINDA GÖZLEM: Derin öğrenme yöntemi, eğitimde sık gördüğü nesnelerde (bitki, gökyüzü, insan, hayvan) çok inandırıcıdır; ama rengi belirsiz nesnelerde (kıyafet, araba, kaya, su) tahmini yanlış olabilir, çoğu zaman sepya benzeri soluk tonlar üretir. Renk taşması (renk, nesne kenarından komşu nesneye sızması) ve düşük doygunluk tipik hatalardır.\n\n" +
"DAHA İYİ BİR ALGORİTMA İÇİN FİKİRLER:\n" +
"• Anlamsal bölütleme: önce nesneleri bul (gökyüzü, çimen, yüz, giysi), her sınıf için o sınıfa özgü renk dağılımını kullan.\n" +
"• Kenar duyarlı yayılım: renk, güçlü kenarlarda durmalı (bilateral veya yönlendirmeli filtre); böylece renk taşması azalır.\n" +
"• Algısal renk uzayı: Lab gibi, uzaklıkların insan algısına uyduğu bir uzayda çalışmak.\n" +
"• Belirsizliği yönetmek: model emin değilse doygunluğu düşük tutmak ya da birden fazla olası renklendirme sunmak.\n" +
"• Karma yöntem: az sayıda kullanıcı ipucu + öğrenilmiş genel bilgi; yanlış renkleri kullanıcı birkaç tıklamayla düzeltir.\n" +
"• Otomatik referans seçimi: renk histogramı veya öznitelik benzerliğiyle veri tabanından en benzer renkli sahneyi bulup renk aktarımı yapmak.\n" +
"• Video için: kareler arasında zamansal tutarlılık sağlamak (aynı nesne her karede aynı renk).\n" +
"• Başarıyı ölçmek: gerçek renkli resim varsa PSNR/SSIM; yoksa insan değerlendirmesi (\"renklendirme Turing testi\").\n\n" +
"DENEY: Gri hedef olarak bir resim, referans olarak (1) aynı resmin renkli hali, (2) benzer bir sahne, (3) tamamen farklı bir sahne yükleyin ve sonuçları karşılaştırın. Referans benzerliği arttıkça sonuç düzelir; farklı referansta yanlış renkler ortaya çıkar. Bu, yöntemin sınırını gösterir.";
        }
    }
}
