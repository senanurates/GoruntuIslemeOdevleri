#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ ÖZEL KONTROL: SAHNE ═════════════════════════
    // Resmi bir dönüşüm matrisiyle (M) çizer: taşıma, eğme gibi işlemler matrise eklenir.
    // Resim her seferinde ORİJİNAL piksellerinden çizildiği için dışarı taşan pikseller kaybolmaz.
    public class Sahne : Control
    {
        public Bitmap Img;
        public Matrix M = new Matrix();
        public Color Zemin = Color.FromArgb(214, 217, 222);

        public Sahne()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Zemin;
        }

        public void Ortala()
        {
            M = new Matrix();
            if (Img != null) M.Translate((Width - Img.Width) / 2f, (Height - Img.Height) / 2f);
            Invalidate();
        }

        /// <summary>Resmin 4 köşesi (sol üst, sağ üst, sağ alt, sol alt), dönüşümden sonraki konumlarıyla.</summary>
        public PointF[] Koseler()
        {
            if (Img == null) return new PointF[0];
            PointF[] p =
            {
                new PointF(0, 0), new PointF(Img.Width, 0),
                new PointF(Img.Width, Img.Height), new PointF(0, Img.Height)
            };
            M.TransformPoints(p);
            return p;
        }

        public bool Icinde(PointF q)
        {
            if (Img == null) return false;
            Matrix inv = M.Clone();
            if (!inv.IsInvertible) return false;
            inv.Invert();
            PointF[] p = { q };
            inv.TransformPoints(p);
            return p[0].X >= 0 && p[0].Y >= 0 && p[0].X < Img.Width && p[0].Y < Img.Height;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Zemin);
            if (Img != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.Transform = M;
                g.DrawImage(Img, new Rectangle(0, 0, Img.Width, Img.Height));
                g.ResetTransform();
            }
            base.OnPaint(e);    // Paint olayını tetikler (üst çizimler için)
        }
    }

    // ═════════════════════════ GEOMETRİ YARDIMCILARI ═════════════════════════
    public static class Geo
    {
        /// <summary>(x0,y0) noktasından geçen, x ekseniyle th (radyan) açı yapan eksene göre (x1,y1) noktasının yansıması.</summary>
        public static void Aynala(double x1, double y1, double x0, double y0, double th, out double x2, out double y2)
        {
            double d = Delta(x1, y1, x0, y0, th);
            x2 = x1 + 2 * d * (-Math.Sin(th));
            y2 = y1 + 2 * d * Math.Cos(th);
        }

        /// <summary>Δ = (x1 - x0) sinθ - (y1 - y0) cosθ  (noktanın eksene işaretli uzaklığı)</summary>
        public static double Delta(double x1, double y1, double x0, double y0, double th)
        {
            return (x1 - x0) * Math.Sin(th) - (y1 - y0) * Math.Cos(th);
        }

        /// <summary>
        /// Resmi (ox,oy) konumundan başlayan bir tuvale koyup eksene göre aynalar.
        /// Aynalama kendi tersi olduğundan her HEDEF piksel için formülle KAYNAK piksel bulunur; böylece delik oluşmaz.
        /// </summary>
        public static Bitmap AynalaSahne(Bitmap src, int ox, int oy, int cw, int ch, double x0, double y0, double th)
        {
            cw = Math.Max(1, cw); ch = Math.Max(1, ch);
            int sw, sh;
            byte[] s = ImageTools.GetBytes(src, out sw, out sh);
            byte[] o = new byte[cw * ch * 4];
            double sn = Math.Sin(th), cs = Math.Cos(th);

            for (int y = 0; y < ch; y++)
            {
                for (int x = 0; x < cw; x++)
                {
                    double d = (x - x0) * sn - (y - y0) * cs;
                    int xs = (int)Math.Round(x + 2 * d * (-sn)) - ox;
                    int ys = (int)Math.Round(y + 2 * d * cs) - oy;
                    int i = (y * cw + x) * 4;
                    if (xs >= 0 && ys >= 0 && xs < sw && ys < sh)
                    {
                        int k = (ys * sw + xs) * 4;
                        o[i] = s[k]; o[i + 1] = s[k + 1]; o[i + 2] = s[k + 2];
                    }
                    else
                    {
                        o[i] = 245; o[i + 1] = 245; o[i + 2] = 245;
                    }
                    o[i + 3] = 255;
                }
            }

            Bitmap r = ImageTools.FromBytes(o, cw, ch);
            using (Graphics g = Graphics.FromImage(r))
            using (Pen p = new Pen(Color.Red, 2f) { DashStyle = DashStyle.Dash })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                SonsuzCizgi(g, p, x0, y0, th, cw, ch);
            }
            return r;
        }

        public static void SonsuzCizgi(Graphics g, Pen pen, double x0, double y0, double th, int w, int h)
        {
            double L = w + h + 50;
            g.DrawLine(pen, (float)(x0 - L * Math.Cos(th)), (float)(y0 - L * Math.Sin(th)),
                            (float)(x0 + L * Math.Cos(th)), (float)(y0 + L * Math.Sin(th)));
        }

        public static void Kare(Graphics g, PointF p, Color c)
        {
            g.FillRectangle(Brushes.White, p.X - 6, p.Y - 6, 12, 12);
            using (Pen pn = new Pen(c, 2.5f)) g.DrawRectangle(pn, p.X - 6, p.Y - 6, 12, 12);
        }

        /// <summary>q noktasının AB doğru parçasına uzaklığı.</summary>
        public static double SegUzaklik(PointF q, PointF a, PointF b)
        {
            double vx = b.X - a.X, vy = b.Y - a.Y;
            double l2 = vx * vx + vy * vy;
            double t = l2 < 1e-9 ? 0 : ((q.X - a.X) * vx + (q.Y - a.Y) * vy) / l2;
            t = Math.Max(0, Math.Min(1, t));
            double dx = q.X - (a.X + t * vx), dy = q.Y - (a.Y + t * vy);
            return Math.Sqrt(dx * dx + dy * dy);
        }

        public static string TuretmeMetni()
        {
            return
"AYNALAMA FORMÜLÜNÜN ÇIKARILIŞI\n\n" +
"Verilen: Eksen (x0, y0) noktasından geçer ve x ekseniyle θ açısı yapar. Aynalanacak nokta P1 = (x1, y1). İstenen: yansıması P2 = (x2, y2).\n\n" +
"1) Eksenin doğrultu birim vektörü d = (cosθ, sinθ). Ona dik birim vektör n = (sinθ, -cosθ)  [d·n = sinθcosθ - cosθsinθ = 0, |n| = 1].\n\n" +
"2) P0 = (x0, y0) noktasından P1'e giden v = (x1 - x0, y1 - y0) vektörünü eksene paralel ve dik iki bileşene ayırırız:\n" +
"      v = (v·d) d + Δ n\n" +
"   Dik bileşenin uzunluğu işaretli olarak\n" +
"      Δ = v·n = (x1 - x0) sinθ - (y1 - y0) cosθ      (slayttaki Δ)\n" +
"   |Δ|, P1'in eksene olan dik uzaklığıdır.\n\n" +
"3) Aynalamada eksene paralel bileşen aynen kalır, eksene dik bileşen işaret değiştirir:\n" +
"      v' = (v·d) d - Δ n\n\n" +
"4) P2 = P0 + v' = P0 + v - 2Δ n = P1 - 2Δ n. Bileşenlere ayırırsak:\n" +
"      x2 = x1 + 2Δ(-sinθ)\n" +
"      y2 = y1 + 2Δ(cosθ)\n\n" +
"5) Açılım (matris biçimi, 2θ'li):\n" +
"      x2 = x0 + cos2θ (x1 - x0) + sin2θ (y1 - y0)\n" +
"      y2 = y0 + sin2θ (x1 - x0) - cos2θ (y1 - y0)\n" +
"   Kontrol: θ = 0° için x2 = x1, y2 = 2y0 - y1 (yatay eksene göre ayna). θ = 90° için x2 = 2x0 - x1, y2 = y1 (dikey eksene göre ayna). İkisi de beklenen sonuç.\n\n" +
"6) Notlar: Ekranda y aşağı doğru arttığı için θ açısı ekranda saat yönünde görünür. Uygulamada her hedef piksel için formülle kaynak piksel bulunur (aynalama kendi tersidir), bu yüzden boşluk kalmaz. (x0, y0) resmin merkezi değilse yansıyan görüntü sahne sınırlarının dışına taşabilir.";
        }

        public static string Dogrulama(double x0, double y0, double th, List<PointF> pts)
        {
            double sn = Math.Sin(th), cs = Math.Cos(th), enb = 0;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("DOĞRULAMA: eksen noktası (x0, y0) = ({0:0}, {1:0}),  θ = {2:0.##}°", x0, y0, th * 180 / Math.PI));
            sb.AppendLine("Her P1 için P2 hesaplanır ve dört özellik denenir:");
            sb.AppendLine("  (1) |Δ(P1)| = |Δ(P2)|     iki nokta eksene eşit uzaklıkta");
            sb.AppendLine("  (2) orta noktanın Δ değeri 0   orta nokta eksenin üzerinde");
            sb.AppendLine("  (3) (P2 - P1)·d = 0       doğru parçası eksene dik");
            sb.AppendLine("  (4) P2'yi tekrar aynalayınca P1 geri gelir");
            sb.AppendLine();
            foreach (PointF p in pts)
            {
                double x2, y2, x3, y3;
                Aynala(p.X, p.Y, x0, y0, th, out x2, out y2);
                Aynala(x2, y2, x0, y0, th, out x3, out y3);
                double d1 = Delta(p.X, p.Y, x0, y0, th), d2 = Delta(x2, y2, x0, y0, th);
                double dm = Delta((p.X + x2) / 2, (p.Y + y2) / 2, x0, y0, th);
                double dik = (x2 - p.X) * cs + (y2 - p.Y) * sn;
                double geri = Math.Sqrt((x3 - p.X) * (x3 - p.X) + (y3 - p.Y) * (y3 - p.Y));
                enb = Math.Max(enb, Math.Max(Math.Abs(Math.Abs(d1) - Math.Abs(d2)), Math.Max(Math.Abs(dm), Math.Max(Math.Abs(dik), geri))));
                sb.AppendLine(string.Format("P1=({0,4:0},{1,4:0}) -> P2=({2,7:0.0},{3,7:0.0})  |Δ1|={4,6:0.00} |Δ2|={5,6:0.00}  Δorta={6:0.0000}  dik={7:0.0000}  geri={8:0.0000}",
                    p.X, p.Y, x2, y2, Math.Abs(d1), Math.Abs(d2), dm, dik, geri));
            }
            sb.AppendLine();
            sb.AppendLine(string.Format("En büyük sapma: {0:0.000000000}  → sapma yuvarlama düzeyinde, formül DOĞRU çalışıyor.", enb));
            return sb.ToString();
        }
    }

    // ═════════════════════════ HAFTA 3 ORTAK TABAN SINIFI ═════════════════════════
    public abstract class Hafta03Taban : Hafta02Taban
    {
        protected Bitmap Resim;

        /// <summary>Resim seçtirir (en uzun kenar max pikselle sınırlı), sahnenin ortasına koyar.</summary>
        protected bool SahneResmiYukle(Sahne s, int max)
        {
            Bitmap b = Kanal.Yukle(max);
            if (b == null) return false;
            s.Img = null;
            if (Resim != null) Resim.Dispose();
            Resim = b;
            s.Img = b;
            s.Ortala();
            return true;
        }

        protected static RichTextBox MetinKutusu()
        {
            return new RichTextBox
            {
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                Font = new Font("Consolas", 9.5f)
            };
        }

        /// <summary>Solda sahne, sağda üstte sonuç resmi, altta açıklama kutusu.</summary>
        protected static Control SolSag(Sahne sahne, string solBaslik, PixelBox sonuc, string sagBaslik, RichTextBox metin)
        {
            TableLayoutPanel sag = Izgara(1, 2, 52f, 48f);
            sag.Controls.Add(Kart(sagBaslik, sonuc, null), 0, 0);
            sag.Controls.Add(Kart("Açıklama ve formüller", metin, null), 0, 1);
            TableLayoutPanel t = Izgara(2, 1);
            t.Controls.Add(Kart(solBaslik, sahne, null), 0, 0);
            t.Controls.Add(sag, 1, 0);
            return t;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && Resim != null) Resim.Dispose();
            base.Dispose(disposing);
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 1 (RESMİ TAŞIMA + AYNALAMA FORMÜLÜ) ═════════════════════════
    // a) iki tıkla taşı   b) basılı tutarak taşı   c) (x0,y0) ve θ ile aynalama formülü: çıkarılış + doğrulama
    public class Hafta03_Odev01 : Hafta03Taban
    {
        private enum Mod { Tikla, Surukle, Aynala }
        private Mod mod = Mod.Tikla;

        private readonly Sahne sahne = new Sahne();
        private readonly PixelBox sonuc = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudTeta, nudX0, nudY0;

        private bool birinciVar, ikinciVar, tasi, fareVar;
        private PointF p1, p2;
        private Point son, fare;
        private double x0, y0;

        public Hafta03_Odev01()
        {
            AddButton("Resim Yükle", (s, e) => ResimSec(), 130);
            AddButton("a) Tıkla-Taşı", (s, e) => ModSec(Mod.Tikla), 150);
            AddButton("b) Basılı Tut-Taşı", (s, e) => ModSec(Mod.Surukle), 190);
            AddButton("c) Aynalama", (s, e) => ModSec(Mod.Aynala), 140);
            AddLabel("θ (derece):", 85);
            nudTeta = AddNumeric(-180, 180, 30, 80);
            AddLabel("x0:", 30);
            nudX0 = AddNumeric(-5000, 5000, 0, 80);
            AddLabel("y0:", 30);
            nudY0 = AddNumeric(-5000, 5000, 0, 80);
            AddButton("Merkezi Resme Al", (s, e) => MerkezAl(), 170);
            AddButton("Formülü Doğrula", (s, e) => Dogrula(), 160);

            nudTeta.ValueChanged += (s, e) => AynalaGuncelle();
            nudX0.ValueChanged += (s, e) => AynalaGuncelle();
            nudY0.ValueChanged += (s, e) => AynalaGuncelle();

            sahne.MouseDown += SahneDown;
            sahne.MouseMove += SahneMove;
            sahne.MouseUp += (s, e) => { tasi = false; };
            sahne.MouseLeave += (s, e) => { fareVar = false; sahne.Invalidate(); };
            sahne.Paint += (s, e) => Boya(e.Graphics);

            Build(SolSag(sahne, "Sahne (resim üzerinde işlem yapın)", sonuc, "Aynalama sonucu (c)", metin));
            ModSec(Mod.Tikla);
        }

        private void ResimSec()
        {
            if (!SahneResmiYukle(sahne, 400)) return;
            birinciVar = ikinciVar = false;
            MerkezAl();
            SetImage(sonuc, null);
            AynalaGuncelle();
        }

        private void MerkezAl()
        {
            if (sahne.Img == null) return;
            x0 = Math.Round(sahne.M.OffsetX + sahne.Img.Width / 2.0);
            y0 = Math.Round(sahne.M.OffsetY + sahne.Img.Height / 2.0);
            nudX0.Value = Math.Max(nudX0.Minimum, Math.Min(nudX0.Maximum, (decimal)x0));
            nudY0.Value = Math.Max(nudY0.Minimum, Math.Min(nudY0.Maximum, (decimal)y0));
            AynalaGuncelle();
        }

        private void ModSec(Mod m)
        {
            mod = m;
            tasi = false;
            sahne.Cursor = m == Mod.Surukle ? Cursors.Hand : Cursors.Default;
            if (m == Mod.Tikla)
            {
                metin.Text = "a) TIKLAYARAK TAŞIMA\n\n1. Resim üzerinde bir noktaya tıklayın (kırmızı kare çıkar).\n2. Sahnede ikinci bir noktaya tıklayın: resim, birinci noktadaki piksel ikinci noktaya gelecek şekilde taşınır (yeşil kare).\n\nTaşıma miktarı: dx = x_ikinci - x_birinci, dy = y_ikinci - y_birinci. Her piksel (x, y) -> (x + dx, y + dy).\n\nÜçüncü tıklama yeni bir birinci nokta başlatır.";
                SetImage(sonuc, null);
                Info.Text = "a) Resim üzerinde bir noktaya tıklayın, sonra yeni yerini gösteren ikinci noktaya tıklayın.";
            }
            else if (m == Mod.Surukle)
            {
                metin.Text = "b) BASILI TUTARAK TAŞIMA\n\nResmin üzerinde fare tuşuna basılı tutun ve sürükleyin. Fare her hareket ettiğinde (MouseMove) fare konumu alınır ve resim, önceki konumdan şimdiki konuma olan fark kadar (dx, dy) kaydırılır; böylece resim fareyi sürekli takip eder. MouseDown'da sürükleme başlar, MouseUp'ta biter.";
                SetImage(sonuc, null);
                Info.Text = "b) Resmin üzerine basılı tutup sürükleyin.";
            }
            else
            {
                metin.Text = Geo.TuretmeMetni();
                Info.Text = "c) Sahnede tıklayarak (x0, y0) noktasını seçin, θ açısını değiştirin; fareyi gezdirince bir noktanın yansıması çizilir.";
                AynalaGuncelle();
            }
            sahne.Invalidate();
        }

        private void SahneDown(object sender, MouseEventArgs e)
        {
            if (sahne.Img == null || e.Button != MouseButtons.Left) return;

            if (mod == Mod.Tikla)
            {
                if (!birinciVar || ikinciVar)
                {
                    if (!sahne.Icinde(e.Location)) { Info.Text = "Önce resmin üzerinde bir noktaya tıklayın."; return; }
                    p1 = e.Location; birinciVar = true; ikinciVar = false;
                    Info.Text = string.Format("1. nokta ({0}, {1}). Şimdi resmin gideceği yere tıklayın.", e.X, e.Y);
                }
                else
                {
                    p2 = e.Location; ikinciVar = true;
                    float dx = p2.X - p1.X, dy = p2.Y - p1.Y;
                    sahne.M.Translate(dx, dy, MatrixOrder.Append);
                    Info.Text = string.Format("Resim taşındı: dx = {0:+0;-0;0}, dy = {1:+0;-0;0}.   Yeni bir taşıma için tekrar tıklayın.", dx, dy);
                }
            }
            else if (mod == Mod.Surukle)
            {
                if (sahne.Icinde(e.Location)) { tasi = true; son = e.Location; sahne.Cursor = Cursors.SizeAll; }
            }
            else
            {
                nudX0.Value = Math.Max(nudX0.Minimum, Math.Min(nudX0.Maximum, e.X));
                nudY0.Value = Math.Max(nudY0.Minimum, Math.Min(nudY0.Maximum, e.Y));
            }
            sahne.Invalidate();
        }

        private void SahneMove(object sender, MouseEventArgs e)
        {
            fare = e.Location; fareVar = true;
            if (mod == Mod.Surukle)
            {
                if (tasi)
                {
                    float dx = e.X - son.X, dy = e.Y - son.Y;
                    sahne.M.Translate(dx, dy, MatrixOrder.Append);
                    son = e.Location;
                    Info.Text = string.Format("Resmin sol üst köşesi: ({0:0}, {1:0})", sahne.M.OffsetX, sahne.M.OffsetY);
                }
                else sahne.Cursor = sahne.Icinde(e.Location) ? Cursors.Hand : Cursors.Default;
            }
            if (tasi || mod == Mod.Aynala) sahne.Invalidate();
        }

        private double Teta { get { return (double)nudTeta.Value * Math.PI / 180.0; } }

        private void AynalaGuncelle()
        {
            if (mod != Mod.Aynala || sahne.Img == null) return;
            x0 = (double)nudX0.Value; y0 = (double)nudY0.Value;
            SetImage(sonuc, Geo.AynalaSahne(sahne.Img, (int)Math.Round(sahne.M.OffsetX), (int)Math.Round(sahne.M.OffsetY),
                sahne.ClientSize.Width, sahne.ClientSize.Height, x0, y0, Teta));
            sahne.Invalidate();
        }

        private void Dogrula()
        {
            if (sahne.Img == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            ModSec(Mod.Aynala);
            List<PointF> pts = new List<PointF>(sahne.Koseler());
            pts.Add(new PointF((float)(sahne.M.OffsetX + sahne.Img.Width / 2.0), (float)(sahne.M.OffsetY + sahne.Img.Height / 2.0)));
            pts.Add(new PointF(120, 80)); pts.Add(new PointF(300, 250));
            metin.Text = Geo.TuretmeMetni() + "\n\n──────────────────────────\n" + Geo.Dogrulama(x0, y0, Teta, pts);
            metin.SelectionStart = metin.TextLength;
            metin.ScrollToCaret();
        }

        private void Boya(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (mod == Mod.Tikla)
            {
                if (birinciVar) Geo.Kare(g, p1, Color.Red);
                if (ikinciVar)
                {
                    using (Pen pn = new Pen(Color.FromArgb(200, 0, 150, 0), 2f) { DashStyle = DashStyle.Dash }) g.DrawLine(pn, p1, p2);
                    Geo.Kare(g, p2, Color.Green);
                }
            }
            else if (mod == Mod.Aynala && sahne.Img != null)
            {
                using (Pen pn = new Pen(Color.Red, 2f) { DashStyle = DashStyle.Dash })
                    Geo.SonsuzCizgi(g, pn, x0, y0, Teta, sahne.Width, sahne.Height);
                g.FillEllipse(Brushes.Red, (float)x0 - 5, (float)y0 - 5, 10, 10);

                if (fareVar)
                {
                    double x2, y2;
                    Geo.Aynala(fare.X, fare.Y, x0, y0, Teta, out x2, out y2);
                    using (Pen pn = new Pen(Color.FromArgb(220, 0, 80, 220), 1.5f) { DashStyle = DashStyle.Dot })
                        g.DrawLine(pn, fare.X, fare.Y, (float)x2, (float)y2);
                    g.FillEllipse(Brushes.Blue, fare.X - 5, fare.Y - 5, 10, 10);
                    g.FillEllipse(Brushes.LimeGreen, (float)x2 - 5, (float)y2 - 5, 10, 10);
                }
            }
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 2 (KAYDIRMA / EĞME - KENARLARDAN TUTUP ÇEKME) ═════════════════════════
    // Üst/alt kenar yatay, sol/sağ kenar dikey sürüklenir; karşı kenar sabit kalır. Sonuç aynı sahnede kalır ve tekrar eğilebilir.
    public class Hafta03_Odev02 : Hafta03Taban
    {
        private readonly Sahne sahne = new Sahne();
        private readonly RichTextBox metin = MetinKutusu();
        private int ustKenar = -1, surulenKenar = -1;     // 0: üst, 1: sağ, 2: alt, 3: sol
        private Matrix m0;
        private PointF baslangic;
        private float refDeger, tutma;

        public Hafta03_Odev02()
        {
            AddButton("Resim Yükle", (s, e) => ResimSec(), 130);
            AddButton("Sıfırla", (s, e) => { sahne.Ortala(); BilgiYaz(); }, 100);

            metin.Text = EgmeMetni();

            sahne.MouseDown += SahneDown;
            sahne.MouseMove += SahneMove;
            sahne.MouseUp += (s, e) => { surulenKenar = -1; sahne.Invalidate(); };
            sahne.MouseLeave += (s, e) => { ustKenar = -1; sahne.Invalidate(); };
            sahne.Paint += (s, e) => Boya(e.Graphics);

            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.Controls.Add(Kart("Resmin kenarından tutup sürükleyin (üst/alt: yatay, sol/sağ: dikey)", sahne, null), 0, 0);
            t.Controls.Add(Kart("Eğme formülleri", metin, null), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin. Bir kenara yaklaşınca imleç değişir; basılı tutup sürükleyin, karşı kenar sabit kalır.";
        }

        private void ResimSec()
        {
            if (!SahneResmiYukle(sahne, 380)) return;
            BilgiYaz();
        }

        private int KenarBul(PointF q)
        {
            PointF[] p = sahne.Koseler();
            if (p.Length == 0) return -1;
            double en = double.MaxValue; int k = -1;
            for (int i = 0; i < 4; i++)
            {
                double d = Geo.SegUzaklik(q, p[i], p[(i + 1) % 4]);
                if (d < en) { en = d; k = i; }
            }
            return en <= 14 ? k : -1;
        }

        private void SahneDown(object sender, MouseEventArgs e)
        {
            if (sahne.Img == null || e.Button != MouseButtons.Left) return;
            int k = KenarBul(e.Location);
            if (k < 0) return;

            PointF[] p = sahne.Koseler();
            int j = (k + 2) % 4;                                // karşı (sabit kalacak) kenar
            PointF mid = new PointF((p[j].X + p[(j + 1) % 4].X) / 2f, (p[j].Y + p[(j + 1) % 4].Y) / 2f);
            if (k % 2 == 0) { refDeger = mid.Y; tutma = e.Y; }
            else { refDeger = mid.X; tutma = e.X; }

            if (Math.Abs(tutma - refDeger) < 20) { Info.Text = "Resim bu yönde çok ince; farklı bir kenardan tutun."; return; }
            surulenKenar = k;
            baslangic = e.Location;
            m0 = sahne.M.Clone();
        }

        private void SahneMove(object sender, MouseEventArgs e)
        {
            if (sahne.Img == null) return;

            if (surulenKenar >= 0)
            {
                // Yatay eğme: x' = x + kk (y - yRef)     Dikey eğme: y' = y + kk (x - xRef)
                // kk, tutulan noktanın tam fare kadar kaymasını sağlar; karşı kenar yerinde kalır.
                Matrix s;
                float kk;
                if (surulenKenar % 2 == 0)
                {
                    kk = (e.X - baslangic.X) / (tutma - refDeger);
                    kk = Math.Max(-6f, Math.Min(6f, kk));
                    s = new Matrix(1, 0, kk, 1, -kk * refDeger, 0);
                }
                else
                {
                    kk = (e.Y - baslangic.Y) / (tutma - refDeger);
                    kk = Math.Max(-6f, Math.Min(6f, kk));
                    s = new Matrix(1, kk, 0, 1, 0, -kk * refDeger);
                }
                Matrix mm = m0.Clone();
                mm.Multiply(s, MatrixOrder.Append);       // önceki dönüşümün ÜZERİNE eklenir
                sahne.M = mm;
                BilgiYaz();
                sahne.Invalidate();
            }
            else
            {
                int k = KenarBul(e.Location);
                if (k != ustKenar) { ustKenar = k; sahne.Invalidate(); }
                sahne.Cursor = k < 0 ? Cursors.Default : (k % 2 == 0 ? Cursors.SizeWE : Cursors.SizeNS);
            }
        }

        private void BilgiYaz()
        {
            float[] m = sahne.M.Elements;   // M11, M12, M21, M22, Dx, Dy
            Info.Text = string.Format("Toplam dönüşüm:  x' = {0:0.00}·x + {1:0.00}·y + {2:0};   y' = {3:0.00}·x + {4:0.00}·y + {5:0}",
                m[0], m[2], m[4], m[1], m[3], m[5]);
        }

        private void Boya(Graphics g)
        {
            if (sahne.Img == null) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PointF[] p = sahne.Koseler();

            using (Pen cerceve = new Pen(Color.FromArgb(0, 120, 215), 1.5f))
                g.DrawPolygon(cerceve, p);

            int vurgu = surulenKenar >= 0 ? surulenKenar : ustKenar;
            if (vurgu >= 0)
                using (Pen pn = new Pen(Color.OrangeRed, 3f)) g.DrawLine(pn, p[vurgu], p[(vurgu + 1) % 4]);

            List<PointF> tut = new List<PointF>(p);
            for (int i = 0; i < 4; i++) tut.Add(new PointF((p[i].X + p[(i + 1) % 4].X) / 2f, (p[i].Y + p[(i + 1) % 4].Y) / 2f));
            foreach (PointF q in tut)
            {
                g.FillRectangle(Brushes.Black, q.X - 4, q.Y - 4, 8, 8);
                g.DrawRectangle(Pens.White, q.X - 4, q.Y - 4, 8, 8);
            }
            PointF c = new PointF((p[0].X + p[2].X) / 2f, (p[0].Y + p[2].Y) / 2f);
            g.FillEllipse(Brushes.Black, c.X - 3, c.Y - 3, 6, 6);
        }

        private static string EgmeMetni()
        {
            return
"KULLANIM\n" +
"Resmin bir kenarına (üst, alt, sol, sağ) yaklaşın, imleç değişir. Basılı tutup yana (üst/alt kenar) ya da aşağı/yukarı (sol/sağ kenar) sürükleyin. Karşı kenar sabit kalır, iki yöne de kayabilir. Bırakınca resim aynı sahnede kalır ve yeniden eğilebilir.\n\n" +
"Her eğme bir 2x2 matristir ve önceki dönüşümün üzerine çarpılarak eklenir. Resim her seferinde ORİJİNAL piksellerinden yeniden çizildiği için dışarı taşan piksellerin koordinat ve renk bilgisi kaybolmaz (ayrıca bir dizide tutmaya gerek kalmaz).\n\n" +
"EĞME FORMÜLLERİ  (resim G x Y, y aşağı artar, b = eğme katsayısı)\n\n" +
"Slayttaki (sabit kenar: üst ya da sol, yani koordinat başlangıcı):\n" +
"  x2 = x1 + b·y1 ,  y2 = y1       [[1, b],[0, 1]]    alt kenar sağa\n" +
"  x2 = x1 - b·y1 ,  y2 = y1       [[1,-b],[0, 1]]    alt kenar sola\n" +
"  x2 = x1 ,  y2 = y1 + b·x1       [[1, 0],[b, 1]]    sağ kenar aşağı\n" +
"  x2 = x1 ,  y2 = y1 - b·x1       [[1, 0],[-b,1]]    sağ kenar yukarı\n\n" +
"ÖDEV: Verilmeyen yönlerin çıkarılışı\n" +
"Genel kural: kayma, sabit kalan doğruya olan uzaklıkla orantılıdır:\n" +
"  yatay eğme :  x2 = x1 + b·(y1 - y_sabit)\n" +
"  dikey eğme :  y2 = y1 + b·(x1 - x_sabit)\n" +
"Slayttakilerde sabit doğru y = 0 ya da x = 0 olduğu için formül kısalmıştır. Sabit kenar karşı tarafta (y = Y ya da x = G) olursa:\n\n" +
"  Üst kenar sola (alt sabit):   x2 = x1 + b·(y1 - Y) = x1 + b·y1 - b·Y     matris [[1, b],[0,1]], öteleme (-bY, 0)\n" +
"  Üst kenar sağa (alt sabit):   x2 = x1 - b·(y1 - Y) = x1 - b·y1 + b·Y     matris [[1,-b],[0,1]], öteleme (+bY, 0)\n" +
"  Sol kenar aşağı (sağ sabit):  y2 = y1 - b·(x1 - G) = y1 - b·x1 + b·G     matris [[1,0],[-b,1]], öteleme (0, +bG)\n" +
"  Sol kenar yukarı (sağ sabit): y2 = y1 + b·(x1 - G) = y1 + b·x1 - b·G     matris [[1,0],[b,1]], öteleme (0, -bG)\n\n" +
"Kontrol: y1 = Y (alt kenar) için x2 = x1, yani alt kenar kımıldamaz; y1 = 0 (üst kenar) için kayma -b·Y olur, yani üst kenar b·Y kadar kayar. Uygulamada sürüklenen kenarın tutulan noktası farenin hareketi kadar kayacak şekilde b otomatik hesaplanır: b = (fare farkı) / (tutulan noktanın sabit kenara uzaklığı).";
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 3 (İKİ NOKTALIK EKSENE GÖRE AYNALAMA) ═════════════════════════
    public class Hafta03_Odev03 : Hafta03Taban
    {
        private readonly Sahne sahne = new Sahne();
        private readonly PixelBox sonuc = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly List<PointF> nok = new List<PointF>();

        public Hafta03_Odev03()
        {
            AddButton("Resim Yükle", (s, e) => ResimSec(), 130);
            AddButton("Noktaları Sıfırla", (s, e) => { nok.Clear(); Guncelle(); }, 160);

            sahne.MouseDown += (s, e) =>
            {
                if (sahne.Img == null || e.Button != MouseButtons.Left) return;
                if (nok.Count >= 2) nok.Clear();
                nok.Add(e.Location);
                Guncelle();
            };
            sahne.Paint += (s, e) => Boya(e.Graphics);

            Build(SolSag(sahne, "Sahne: eksen için iki noktaya tıklayın (A, B)", sonuc, "Aynalanmış resim", metin));
            metin.Text = "Resim yükleyin, sonra sahnede iki noktaya tıklayın: A ve B. Bu iki noktadan geçen doğru eksen olur ve resim bu doğruya göre aynalanır.";
            Info.Text = "Resim yükleyin, sonra eksen için A ve B noktalarına tıklayın. Üçüncü tıklama yeni eksen başlatır.";
        }

        private void ResimSec()
        {
            if (!SahneResmiYukle(sahne, 400)) return;
            nok.Clear();
            SetImage(sonuc, null);
            Guncelle();
        }

        private void Guncelle()
        {
            sahne.Invalidate();
            if (sahne.Img == null) return;
            if (nok.Count < 2)
            {
                SetImage(sonuc, null);
                Info.Text = nok.Count == 0 ? "A noktasına tıklayın." : "B noktasına tıklayın.";
                return;
            }

            PointF a = nok[0], b = nok[1];
            double dx = b.X - a.X, dy = b.Y - a.Y, L = Math.Sqrt(dx * dx + dy * dy);
            if (L < 2) { SetImage(sonuc, null); Info.Text = "A ve B aynı nokta; eksen belirlenemez. Farklı bir B seçin."; nok.RemoveAt(1); return; }

            double th = Math.Atan2(dy, dx);
            SetImage(sonuc, Geo.AynalaSahne(sahne.Img, (int)Math.Round(sahne.M.OffsetX), (int)Math.Round(sahne.M.OffsetY),
                sahne.ClientSize.Width, sahne.ClientSize.Height, a.X, a.Y, th));

            PointF k = sahne.Koseler()[0];
            double x2, y2;
            Geo.Aynala(k.X, k.Y, a.X, a.Y, th, out x2, out y2);
            double delta = Geo.Delta(k.X, k.Y, a.X, a.Y, th);

            metin.Text = string.Format(
"A = ({0:0}, {1:0}),  B = ({2:0}, {3:0})\n" +
"X2 - X1 = {4:0},  Y2 - Y1 = {5:0},  uzunluk L = {6:0.00}\n\n" +
"1) Eksenin açısı:   θ = atan2(Y2 - Y1, X2 - X1) = {7:0.00}°   (eğim m = (Y2-Y1)/(X2-X1); atan2 dikey doğruda da çalışır)\n" +
"   sinθ = (Y2-Y1)/L = {8:0.0000},   cosθ = (X2-X1)/L = {9:0.0000}\n" +
"2) Eksen noktası (x0, y0) = A\n" +
"3) Her piksel (x1, y1) için:\n" +
"      Δ  = (x1 - x0) sinθ - (y1 - y0) cosθ\n" +
"      x2 = x1 + 2Δ(-sinθ),   y2 = y1 + 2Δ cosθ\n" +
"   (Trigonometri kullanmadan:  Δ = [(x1-X1)(Y2-Y1) - (y1-Y1)(X2-X1)] / L,  x2 = x1 - 2Δ(Y2-Y1)/L,  y2 = y1 + 2Δ(X2-X1)/L)\n\n" +
"ÖRNEK: resmin sol üst köşesi P1 = ({10:0}, {11:0})\n" +
"   Δ = {12:0.000}\n" +
"   P2 = ({13:0.0}, {14:0.0})\n\n" +
"Not: Formül derste verilen aynalama formülüyle aynıdır (Ödev 1-c'de çıkarılışı var). Aynalama kendi tersi olduğu için her hedef piksel formülle kaynak pikseline eşlenir.",
                a.X, a.Y, b.X, b.Y, dx, dy, L, th * 180 / Math.PI, Math.Sin(th), Math.Cos(th), k.X, k.Y, delta, x2, y2);

            Info.Text = string.Format("Eksen: A({0:0}, {1:0}) - B({2:0}, {3:0}),  θ = {4:0.0}°", a.X, a.Y, b.X, b.Y, th * 180 / Math.PI);
        }

        private void Boya(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (nok.Count == 2)
            {
                double th = Math.Atan2(nok[1].Y - nok[0].Y, nok[1].X - nok[0].X);
                using (Pen pn = new Pen(Color.Red, 2f) { DashStyle = DashStyle.Dash })
                    Geo.SonsuzCizgi(g, pn, nok[0].X, nok[0].Y, th, sahne.Width, sahne.Height);
            }
            string[] ad = { "A", "B" };
            using (Font f = new Font("Segoe UI", 10f, FontStyle.Bold))
                for (int i = 0; i < nok.Count; i++)
                {
                    Geo.Kare(g, nok[i], Color.Red);
                    g.DrawString(ad[i], f, Brushes.Black, nok[i].X + 8, nok[i].Y - 22);
                }
        }
    }

    // ═════════════════════════ BÜYÜTME YÖNTEMLERİ ═════════════════════════
    // Tüm dizilerde bayt sırası: B, G, R, A
    public static class Buyut
    {
        private static int Kel(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }

        /// <summary>İLERİ EŞLEME: her kaynak pikseli (x·s, y·s) konumuna koyar → aradaki pikseller BOŞ kalır (alias). Boşluklar magenta.</summary>
        public static byte[] Ileri(byte[] s, int w, int h, int nw, int nh, double sc, out double bosOran)
        {
            byte[] o = new byte[nw * nh * 4];
            bool[] dolu = new bool[nw * nh];
            for (int i = 0; i < o.Length; i += 4) { o[i] = 255; o[i + 1] = 0; o[i + 2] = 255; o[i + 3] = 255; }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int dx = Math.Min(nw - 1, (int)(x * sc)), dy = Math.Min(nh - 1, (int)(y * sc));
                    int si = (y * w + x) * 4, di = (dy * nw + dx) * 4;
                    o[di] = s[si]; o[di + 1] = s[si + 1]; o[di + 2] = s[si + 2]; o[di + 3] = 255;
                    dolu[dy * nw + dx] = true;
                }
            int bos = 0;
            for (int i = 0; i < dolu.Length; i++) if (!dolu[i]) bos++;
            bosOran = (double)bos / dolu.Length;
            return o;
        }

        /// <summary>TERS EŞLEME + EN YAKIN KOMŞU: her hedef pikselin kaynaktaki karşılığı bulunur, en yakın pikselin değeri kopyalanır.</summary>
        public static byte[] EnYakin(byte[] s, int w, int h, int nw, int nh, double sc)
        {
            byte[] o = new byte[nw * nh * 4];
            for (int y = 0; y < nh; y++)
            {
                int sy = Kel((int)Math.Floor((y + 0.5) / sc), 0, h - 1);
                for (int x = 0; x < nw; x++)
                {
                    int sx = Kel((int)Math.Floor((x + 0.5) / sc), 0, w - 1);
                    int si = (sy * w + sx) * 4, di = (y * nw + x) * 4;
                    o[di] = s[si]; o[di + 1] = s[si + 1]; o[di + 2] = s[si + 2]; o[di + 3] = 255;
                }
            }
            return o;
        }

        /// <summary>BİLİNEAR: kaynaktaki 4 komşunun uzaklığa göre ağırlıklı ortalaması.</summary>
        public static byte[] Bilinear(byte[] s, int w, int h, int nw, int nh, double sc)
        {
            byte[] o = new byte[nw * nh * 4];
            for (int y = 0; y < nh; y++)
            {
                double fy = (y + 0.5) / sc - 0.5;
                int y0 = (int)Math.Floor(fy);
                double ty = fy - y0;
                int ya = Kel(y0, 0, h - 1), yb = Kel(y0 + 1, 0, h - 1);
                for (int x = 0; x < nw; x++)
                {
                    double fx = (x + 0.5) / sc - 0.5;
                    int x0 = (int)Math.Floor(fx);
                    double tx = fx - x0;
                    int xa = Kel(x0, 0, w - 1), xb = Kel(x0 + 1, 0, w - 1);
                    int di = (y * nw + x) * 4;
                    for (int c = 0; c < 3; c++)
                    {
                        double p00 = s[(ya * w + xa) * 4 + c], p01 = s[(ya * w + xb) * 4 + c];
                        double p10 = s[(yb * w + xa) * 4 + c], p11 = s[(yb * w + xb) * 4 + c];
                        double v = (1 - ty) * ((1 - tx) * p00 + tx * p01) + ty * ((1 - tx) * p10 + tx * p11);
                        o[di + c] = (byte)Math.Max(0, Math.Min(255, Math.Round(v)));
                    }
                    o[di + 3] = 255;
                }
            }
            return o;
        }

        private static double K(double x)
        {
            const double a = -0.5;      // Catmull-Rom çekirdeği
            x = Math.Abs(x);
            if (x <= 1) return (a + 2) * x * x * x - (a + 3) * x * x + 1;
            if (x < 2) return a * x * x * x - 5 * a * x * x + 8 * a * x - 4 * a;
            return 0;
        }

        /// <summary>BİKÜBİK: 4x4 = 16 komşu, kübik çekirdekle ağırlıklandırılır. En keskin ve en yumuşak geçişi verir.</summary>
        public static byte[] Bicubic(byte[] s, int w, int h, int nw, int nh, double sc)
        {
            byte[] o = new byte[nw * nh * 4];
            int[] xi = new int[nw * 4]; double[] wx = new double[nw * 4];
            for (int x = 0; x < nw; x++)
            {
                double fx = (x + 0.5) / sc - 0.5;
                int x0 = (int)Math.Floor(fx);
                double t = fx - x0;
                for (int k = 0; k < 4; k++) { xi[x * 4 + k] = Kel(x0 - 1 + k, 0, w - 1); wx[x * 4 + k] = K(t - (k - 1)); }
            }
            for (int y = 0; y < nh; y++)
            {
                double fy = (y + 0.5) / sc - 0.5;
                int y0 = (int)Math.Floor(fy);
                double t = fy - y0;
                int[] yi = new int[4]; double[] wy = new double[4];
                for (int k = 0; k < 4; k++) { yi[k] = Kel(y0 - 1 + k, 0, h - 1); wy[k] = K(t - (k - 1)); }

                for (int x = 0; x < nw; x++)
                {
                    int di = (y * nw + x) * 4;
                    for (int c = 0; c < 3; c++)
                    {
                        double v = 0;
                        for (int j = 0; j < 4; j++)
                        {
                            double satir = 0;
                            int ro = yi[j] * w;
                            for (int i = 0; i < 4; i++) satir += wx[x * 4 + i] * s[(ro + xi[x * 4 + i]) * 4 + c];
                            v += wy[j] * satir;
                        }
                        o[di + c] = (byte)Math.Max(0, Math.Min(255, Math.Round(v)));
                    }
                    o[di + 3] = 255;
                }
            }
            return o;
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 4 (RESİM BÜYÜTME VE ALİAS / PİKSEL BOŞLUKLARI) ═════════════════════════
    // Resim tablosunu (sheet) gösterileceği kutuya en iyi oturan sütun sayısıyla ve resmin gerçek en-boy oranıyla dizer.
    public static class SheetDuzen
    {
        public static Bitmap Fit(List<KeyValuePair<string, Bitmap>> items, int minCell, Control pb)
        {
            int n = items.Count, mw = 1, mh = 1;
            foreach (var kv in items) { mw = Math.Max(mw, kv.Value.Width); mh = Math.Max(mh, kv.Value.Height); }
            double k = Math.Min(1.0, 700.0 / Math.Max(mw, mh));            // en büyük kenar en çok 700 px
            int cw = Math.Max(1, (int)(mw * k)), ch = Math.Max(1, (int)(mh * k));
            const int pad = 10, cap = 34;
            double pw = Math.Max(200, pb.ClientSize.Width), ph = Math.Max(150, pb.ClientSize.Height), best = 0;
            int cols = 1;
            for (int c = 1; c <= n; c++)
            {
                int r = (n + c - 1) / c;
                double sw = c * (cw + pad) + pad, sh = r * (ch + cap + pad) + pad;
                double o = Math.Min(pw / sw, ph / sh);
                if (o > best + 1e-9) { best = o; cols = c; }
            }
            int rows = (n + cols - 1) / cols;
            Bitmap sheet = new Bitmap(cols * (cw + pad) + pad, rows * (ch + cap + pad) + pad);
            using (Graphics g = Graphics.FromImage(sheet))
            using (Font f = Theme.F(13f, FontStyle.Bold))
            using (SolidBrush br = new SolidBrush(Theme.Text))
            {
                g.Clear(Color.White);
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                for (int i = 0; i < n; i++)
                {
                    int x = pad + (i % cols) * (cw + pad), y = pad + (i / cols) * (ch + cap + pad);
                    g.DrawString(items[i].Key, f, br, x, y + 4);
                    Bitmap b = items[i].Value;
                    double s2 = Math.Min((double)cw / b.Width, (double)ch / b.Height);
                    g.DrawImage(b, new Rectangle(x, y + cap, (int)(b.Width * s2), (int)(b.Height * s2)));
                }
            }
            return sheet;
        }
    }

    public class Hafta03_Odev04 : Hafta03Taban
    {
        private static readonly string[] Adlar =
        {
            "Boşluklu (ileri eşleme)", "En yakın komşu", "Bilinear (4 komşu)", "Bicubic (16 komşu)"
        };
        private const int MaxKenar = 2000;

        private readonly PixelBox picOrj = new PixelBox();
        private readonly PixelBox picSonuc = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudOran;
        private Label capSonuc;
        private byte[] kaynak;
        private int kw, kh;

        public Hafta03_Odev04()
        {
            AddButton("Küçük Resim Yükle", (s, e) => ResimSec(), 180);
            AddLabel("Büyütme oranı:", 110);
            nudOran = AddNumeric(1, 8, 3, 80);
            nudOran.DecimalPlaces = 1;
            nudOran.Increment = 0.5M;
            AddButton("Boşluklu", (s, e) => Uygula(0), 100);
            AddButton("En Yakın Komşu", (s, e) => Uygula(1), 160);
            AddButton("Bilinear", (s, e) => Uygula(2), 100);
            AddButton("Bicubic", (s, e) => Uygula(3), 100);
            AddButton("Karşılaştır (yakın plan)", (s, e) => Karsilastir(), 210);
            AddButton("Sayısal Örnek", (s, e) => { metin.Text = SayisalOrnek(); }, 140);

            metin.Text = Aciklama();

            TableLayoutPanel t = Izgara(2, 2, 80f, 20f);
            t.ColumnStyles[0].Width = 30; t.ColumnStyles[1].Width = 70;
            t.Controls.Add(Kart("Küçük (orijinal) resim", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Büyütülmüş resim", picSonuc, null, out capSonuc), 1, 0);
            Panel mk = Kart("Alias (piksel boşlukları) ve çözümü", metin, null);
            t.Controls.Add(mk, 0, 1);
            t.SetColumnSpan(mk, 2);
            Build(t);
            Info.Text = "Küçük bir resim yükleyin (en uzun kenarı 300 piksele kadar küçültülür), oranı seçin ve bir yöntemi deneyin.";
        }

        private void ResimSec()
        {
            Bitmap b = Kanal.Yukle(300);
            if (b == null) return;
            kaynak = ImageTools.GetBytes(b, out kw, out kh);
            SetImage(picOrj, b);
            SetImage(picSonuc, null);
            Info.Text = string.Format("Resim {0} x {1} piksel.", kw, kh);
        }

        private bool Hazir(out double sc, out int nw, out int nh)
        {
            sc = (double)nudOran.Value; nw = nh = 0;
            if (kaynak == null) { MessageBox.Show("Önce küçük bir resim yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            int en = Math.Max(kw, kh);
            if (en * sc > MaxKenar) { sc = Math.Floor(MaxKenar * 10.0 / en) / 10.0; }
            nw = Math.Max(1, (int)Math.Round(kw * sc));
            nh = Math.Max(1, (int)Math.Round(kh * sc));
            return true;
        }

        private byte[] Hesapla(int yontem, double sc, int nw, int nh, out double bos)
        {
            bos = 0;
            switch (yontem)
            {
                case 0: return Buyut.Ileri(kaynak, kw, kh, nw, nh, sc, out bos);
                case 1: return Buyut.EnYakin(kaynak, kw, kh, nw, nh, sc);
                case 2: return Buyut.Bilinear(kaynak, kw, kh, nw, nh, sc);
                default: return Buyut.Bicubic(kaynak, kw, kh, nw, nh, sc);
            }
        }

        private void Uygula(int yontem)
        {
            double sc; int nw, nh;
            if (!Hazir(out sc, out nw, out nh)) return;
            Cursor.Current = Cursors.WaitCursor;
            Stopwatch sw = Stopwatch.StartNew();
            double bos;
            byte[] o = Hesapla(yontem, sc, nw, nh, out bos);
            sw.Stop();
            SetImage(picSonuc, ImageTools.FromBytes(o, nw, nh));
            capSonuc.Text = string.Format("{0}  -  {1} x {2}", Adlar[yontem], nw, nh);
            Cursor.Current = Cursors.Default;

            string ek = sc < (double)nudOran.Value - 1e-9 ? string.Format("  (en fazla {0} piksel için oran {1:0.0}'e düşürüldü)", MaxKenar, sc) : "";
            if (yontem == 0)
                Info.Text = string.Format("{0} x {1} → {2} x {3} (oran {4:0.0}).  Boş (magenta) piksel oranı: %{5:0.0}  ← alias sorunu.{6}", kw, kh, nw, nh, sc, bos * 100, ek);
            else
                Info.Text = string.Format("{0} x {1} → {2} x {3} (oran {4:0.0}), süre {5} ms. Boşluk yok: her hedef pikselin değeri hesaplandı.{6}", kw, kh, nw, nh, sc, sw.ElapsedMilliseconds, ek);
        }

        private void Karsilastir()
        {
            double sc; int nw, nh;
            if (!Hazir(out sc, out nw, out nh)) return;
            Cursor.Current = Cursors.WaitCursor;

            int c = Math.Min(80, Math.Min(nw, nh));
            int ox = (nw - c) / 2, oy = (nh - c) / 2;
            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            for (int m = 0; m < 4; m++)
            {
                double bos;
                byte[] o = Hesapla(m, sc, nw, nh, out bos);
                byte[] kes = new byte[c * c * 4];
                for (int y = 0; y < c; y++)
                    Array.Copy(o, ((oy + y) * nw + ox) * 4, kes, y * c * 4, c * 4);
                Bitmap b = ImageTools.FromBytes(kes, c, c);
                gecici.Add(b);
                items.Add(new KeyValuePair<string, Bitmap>(Adlar[m], b));
            }
            Bitmap sheet = SheetDuzen.Fit(items, 380, picSonuc);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSonuc, sheet);
            capSonuc.Text = string.Format("Dört yöntemin yakın planı (sonucun ortasından {0} x {0} piksel)", c);
            Cursor.Current = Cursors.Default;
            Info.Text = "Boşluklu: delikler.  En yakın komşu: bloklaşma (kare kare).  Bilinear: yumuşak ama bulanık.  Bicubic: en doğal ve keskin geçiş.";
        }

        private static string Aciklama()
        {
            return
"ALIAS (PİKSEL BOŞLUKLARI) NEDİR?\n" +
"Resmi s kat büyütünce hedef resimde s·s kat daha fazla piksel vardır. Kaynak pikselleri yeni konumlarına yerleştirmeye (İLERİ EŞLEME: (x, y) -> (x·s, y·s)) kalkarsak, aradaki pikseller hiç doldurulmaz ve resimde delikler oluşur (magenta). Örn. s = 2 için piksellerin yalnızca 1/4'ü dolar.\n\n" +
"ÇÖZÜM: TERS EŞLEME. Hedefteki HER piksel için kaynaktaki karşılığı bulunur: xk = (x + 0,5)/s - 0,5, yk = (y + 0,5)/s - 0,5. Bu nokta genelde tam sayı çıkmaz; değeri komşu piksellerden hesaplarız (interpolasyon):\n" +
"  1) En yakın komşu : en yakın pikselin değeri kopyalanır. Hızlıdır, ama büyütünce kare kare bloklaşma olur.\n" +
"  2) Bilinear       : çevredeki 4 pikselin uzaklığa göre ağırlıklı ortalaması. Geçişler yumuşar, kenarlar biraz bulanıklaşır.\n" +
"       değer = (1-ty)[(1-tx)p00 + tx p01] + ty[(1-tx)p10 + tx p11],   tx, ty = kesirli kısımlar.\n" +
"  3) Bicubic        : çevredeki 4x4 = 16 piksel, kübik çekirdekle ağırlıklandırılır. En doğal görüntüyü verir, yavaştır.\n\n" +
"Bu sayfada bir resim yükleyip dört yöntemi deneyin; \"Karşılaştır (yakın plan)\" hepsini aynı bölgede yan yana gösterir. \"Sayısal Örnek\" 2x2'lik küçük bir matrisin 3x3 ve 4x4'e büyütülmesini sayılarla gösterir.";
        }

        private static string Matris(byte[] d, int w, int h)
        {
            StringBuilder sb = new StringBuilder();
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    bool delik = d[i + 2] == 255 && d[i + 1] == 0 && d[i] == 255;
                    sb.Append(delik ? "   ·  " : string.Format("{0,5} ", d[i]));
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        private static string SayisalOrnek()
        {
            byte[] s = new byte[2 * 2 * 4];
            int[] v = { 10, 20, 30, 40 };
            for (int i = 0; i < 4; i++) { s[i * 4] = s[i * 4 + 1] = s[i * 4 + 2] = (byte)v[i]; s[i * 4 + 3] = 255; }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("SAYISAL ÖRNEK: 2x2'lik resim       10  20");
            sb.AppendLine("                                    30  40");
            sb.AppendLine("(· işareti = boş kalan piksel)\n");
            foreach (int n in new[] { 3, 4 })
            {
                double sc = n / 2.0, bos;
                sb.AppendLine(string.Format("───── {0}x{0}'e büyütme (oran {1:0.0}) ─────", n, sc));
                sb.AppendLine("Boşluklu (ileri eşleme):");
                sb.Append(Matris(Buyut.Ileri(s, 2, 2, n, n, sc, out bos), n, n));
                sb.AppendLine(string.Format("  → boş piksel oranı %{0:0}\n", bos * 100));
                sb.AppendLine("En yakın komşu:");
                sb.Append(Matris(Buyut.EnYakin(s, 2, 2, n, n, sc), n, n));
                sb.AppendLine("\nBilinear:");
                sb.Append(Matris(Buyut.Bilinear(s, 2, 2, n, n, sc), n, n));
                sb.AppendLine("\nBicubic:");
                sb.Append(Matris(Buyut.Bicubic(s, 2, 2, n, n, sc), n, n));
                sb.AppendLine();
            }
            sb.AppendLine("Yorum: İleri eşlemede yeni pikseller dolmuyor. Ters eşlemede hepsi doluyor; en yakın komşu değerleri kopyalıyor (yeni değer üretmez), bilinear ve bicubic ise aradaki piksellere 10-40 arasında yeni, yumuşak geçişli değerler üretiyor.");
            return sb.ToString();
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 5 (KIRPMA ARACI) ═════════════════════════
    // Fare ile iki nokta (iki tıklama ya da sürükleme) → dikdörtgen çizilir, dışı karartılır, içi ikinci resme kopyalanır.
    public class Hafta03_Odev05 : Hafta03Taban
    {
        private readonly PixelBox pic = new PixelBox();
        private readonly PixelBox sonuc = new PixelBox();
        private Bitmap kaynak;
        private Point a, b;
        private bool var, surukle, bekle;

        public Hafta03_Odev05()
        {
            AddButton("Resim Yükle", (s, e) => ResimSec(), 130);
            AddButton("Sıfırla", (s, e) => Sifirla(), 100);
            AddButton("Kırpılanı Kaydet", (s, e) => Kaydet(), 170);

            pic.MouseDown += PicDown;
            pic.MouseMove += PicMove;
            pic.MouseUp += PicUp;
            pic.Cursor = Cursors.Cross;
            pic.Paint += (s, e) => Boya(e.Graphics);

            TableLayoutPanel t = Izgara(2, 1);
            t.Controls.Add(Kart("Resim (iki noktaya tıklayın ya da sürükleyin)", pic, null), 0, 0);
            t.Controls.Add(Kart("Kırpılmış resim", sonuc, null), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin. Bir noktaya tıklayıp ikinci noktaya tıklayın (ya da basılı tutup sürükleyin): dikdörtgenin içi kırpılır.";
        }

        private void ResimSec()
        {
            Bitmap bm = Kanal.Yukle(1000);
            if (bm == null) return;
            if (kaynak != null) kaynak.Dispose();
            kaynak = bm;
            SetImage(pic, new Bitmap(kaynak));
            Sifirla();
        }

        private void Sifirla()
        {
            var = surukle = bekle = false;
            SetImage(sonuc, null);
            pic.Invalidate();
            if (kaynak != null) Info.Text = string.Format("Resim {0} x {1} piksel. Kırpma için ilk köşeye tıklayın.", kaynak.Width, kaynak.Height);
        }

        private Rectangle Dikdortgen()
        {
            int x = Math.Min(a.X, b.X), y = Math.Min(a.Y, b.Y);
            return new Rectangle(x, y, Math.Abs(a.X - b.X) + 1, Math.Abs(a.Y - b.Y) + 1);
        }

        private void PicDown(object sender, MouseEventArgs e)
        {
            if (kaynak == null || e.Button != MouseButtons.Left) return;
            int x, y;
            if (!pic.TryGetImagePoint(e.Location, out x, out y)) return;

            if (bekle)
            {
                b = new Point(x, y);
                Bitir();
            }
            else
            {
                a = new Point(x, y); b = a;
                var = true; surukle = true; bekle = false;
                SetImage(sonuc, null);
                Info.Text = string.Format("1. köşe ({0}, {1}). İkinci köşeye tıklayın ya da sürükleyip bırakın.", x, y);
            }
            pic.Invalidate();
        }

        private void PicMove(object sender, MouseEventArgs e)
        {
            if (!(surukle || bekle)) return;
            int x, y;
            if (!pic.TryGetImagePoint(e.Location, out x, out y)) return;
            b = new Point(x, y);
            Rectangle r = Dikdortgen();
            Info.Text = string.Format("Seçim: x = {0}, y = {1}, genişlik = {2}, yükseklik = {3}", r.X, r.Y, r.Width, r.Height);
            pic.Invalidate();
        }

        private void PicUp(object sender, MouseEventArgs e)
        {
            if (!surukle) return;
            surukle = false;
            int dx = Math.Abs(b.X - a.X), dy = Math.Abs(b.Y - a.Y);
            if (dx > 3 || dy > 3) Bitir();          // sürükleyerek seçildi
            else bekle = true;                      // sadece tıklandı: ikinci tıklamayı bekle
            pic.Invalidate();
        }

        private void Bitir()
        {
            bekle = false; surukle = false;
            Rectangle r = Dikdortgen();
            r.Intersect(new Rectangle(0, 0, kaynak.Width, kaynak.Height));
            if (r.Width < 1 || r.Height < 1) return;
            SetImage(sonuc, kaynak.Clone(r, PixelFormat.Format32bppArgb));
            Info.Text = string.Format("Kırpıldı: sol üst ({0}, {1}), boyut {2} x {3} piksel. Dışındaki kısımlar ikinci resimde yok.", r.X, r.Y, r.Width, r.Height);
        }

        private void Kaydet()
        {
            if (sonuc.Image == null) { MessageBox.Show("Önce bir alan seçip kırpın."); return; }
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "PNG|*.png|JPEG|*.jpg|BMP|*.bmp";
                d.FileName = "kirpilmis";
                if (d.ShowDialog() != DialogResult.OK) return;
                ImageFormat f = d.FilterIndex == 2 ? ImageFormat.Jpeg : (d.FilterIndex == 3 ? ImageFormat.Bmp : ImageFormat.Png);
                sonuc.Image.Save(d.FileName, f);
            }
        }

        private void Boya(Graphics g)
        {
            if (pic.Image == null || !var) return;
            Rectangle r = Dikdortgen();
            PointF tl = Cizim.ToCtrl(pic, pic.Image, new Point(r.Left, r.Top));
            PointF br = Cizim.ToCtrl(pic, pic.Image, new Point(r.Right - 1, r.Bottom - 1));
            float yarim = (Cizim.ToCtrl(pic, pic.Image, new Point(1, 0)).X - Cizim.ToCtrl(pic, pic.Image, new Point(0, 0)).X) / 2f;
            RectangleF rf = new RectangleF(tl.X - yarim, tl.Y - yarim, br.X - tl.X + 2 * yarim, br.Y - tl.Y + 2 * yarim);

            using (Region dis = new Region(new RectangleF(0, 0, pic.Width, pic.Height)))
            using (SolidBrush koyu = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
            {
                dis.Exclude(rf);
                g.FillRegion(koyu, dis);
            }
            using (Pen p = new Pen(Color.FromArgb(220, 30, 60), 2f)) g.DrawRectangle(p, rf.X, rf.Y, rf.Width, rf.Height);
            Geo.Kare(g, tl, Color.FromArgb(220, 30, 60));
            if (!(a == b) || !surukle) Geo.Kare(g, br, Color.FromArgb(220, 30, 60));
        }
    }

    // ═════════════════════════ ORTAK: EĞME MATRİSLERİ ═════════════════════════
    public static class Egme
    {
        /// <summary>Yatay eğme (c noktası sabit): x' = x - a (y - cy)</summary>
        public static Matrix X(double a, PointF c) { return new Matrix(1, 0, (float)-a, 1, (float)(a * c.Y), 0); }
        /// <summary>Dikey eğme (c noktası sabit): y' = y + s (x - cx)</summary>
        public static Matrix Y(double s, PointF c) { return new Matrix(1, (float)s, 0, 1, 0, (float)(-s * c.X)); }

        public static PointF Merkez(Sahne s)
        {
            PointF[] p = s.Koseler();
            return new PointF((p[0].X + p[2].X) / 2f, (p[0].Y + p[2].Y) / 2f);
        }

        /// <summary>Resmin tamamı (iç kenar payıyla) sahnenin içinde kalsın diye gerekirse küçültüp kaydırır.</summary>
        public static void Sigdir(Sahne s)
        {
            PointF[] p = s.Koseler();
            float minX = 1e9f, minY = 1e9f, maxX = -1e9f, maxY = -1e9f;
            foreach (PointF q in p) { minX = Math.Min(minX, q.X); maxX = Math.Max(maxX, q.X); minY = Math.Min(minY, q.Y); maxY = Math.Max(maxY, q.Y); }
            float bw = maxX - minX, bh = maxY - minY, cx = (minX + maxX) / 2f, cy = (minY + maxY) / 2f;
            float k = Math.Min(1f, Math.Min((s.Width - 20f) / Math.Max(1f, bw), (s.Height - 20f) / Math.Max(1f, bh)));
            if (k < 1f) s.M.Multiply(new Matrix(k, 0, 0, k, cx * (1 - k), cy * (1 - k)), MatrixOrder.Append);
            p = s.Koseler();
            minX = 1e9f; minY = 1e9f; maxX = -1e9f; maxY = -1e9f;
            foreach (PointF q in p) { minX = Math.Min(minX, q.X); maxX = Math.Max(maxX, q.X); minY = Math.Min(minY, q.Y); maxY = Math.Max(maxY, q.Y); }
            float dx = 0, dy = 0;
            if (minX < 10) dx = 10 - minX; else if (maxX > s.Width - 10) dx = s.Width - 10 - maxX;
            if (minY < 10) dy = 10 - minY; else if (maxY > s.Height - 10) dy = s.Height - 10 - maxY;
            s.M.Translate(dx, dy, MatrixOrder.Append);
        }
    }

    // ═════════════════════════ KÜÇÜLTME YÖNTEMLERİ ═════════════════════════
    public static class Kucult
    {
        /// <summary>Piksel atlama: hedef (x, y) için kaynak (x/oran, y/oran) pikseli alınır, aradakiler atılır.</summary>
        public static byte[] Atla(byte[] s, int w, int h, int nw, int nh, double oran)
        {
            byte[] o = new byte[nw * nh * 4];
            for (int y = 0; y < nh; y++)
            {
                int sy = Math.Min(h - 1, (int)Math.Floor(y / oran));
                for (int x = 0; x < nw; x++)
                {
                    int sx = Math.Min(w - 1, (int)Math.Floor(x / oran));
                    int si = (sy * w + sx) * 4, di = (y * nw + x) * 4;
                    o[di] = s[si]; o[di + 1] = s[si + 1]; o[di + 2] = s[si + 2]; o[di + 3] = 255;
                }
            }
            return o;
        }

        /// <summary>Ortalama alma: hedef pikselin kapladığı kaynak bloğunun ortalaması (daha az alias).</summary>
        public static byte[] Ortalama(byte[] s, int w, int h, int nw, int nh, double oran)
        {
            byte[] o = new byte[nw * nh * 4];
            for (int y = 0; y < nh; y++)
            {
                int ya = Math.Min(h - 1, (int)Math.Floor(y / oran));
                int yb = Math.Min(h - 1, (int)Math.Ceiling((y + 1) / oran) - 1); if (yb < ya) yb = ya;
                for (int x = 0; x < nw; x++)
                {
                    int xa = Math.Min(w - 1, (int)Math.Floor(x / oran));
                    int xb = Math.Min(w - 1, (int)Math.Ceiling((x + 1) / oran) - 1); if (xb < xa) xb = xa;
                    long b = 0, g = 0, r = 0; int n = 0;
                    for (int j = ya; j <= yb; j++)
                        for (int i = xa; i <= xb; i++)
                        {
                            int si = (j * w + i) * 4;
                            b += s[si]; g += s[si + 1]; r += s[si + 2]; n++;
                        }
                    int di = (y * nw + x) * 4;
                    o[di] = (byte)(b / n); o[di + 1] = (byte)(g / n); o[di + 2] = (byte)(r / n); o[di + 3] = 255;
                }
            }
            return o;
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 6 (BELLİ ORANDA KÜÇÜLTME) ═════════════════════════
    public class Hafta03_Odev06 : Hafta03Taban
    {
        private readonly PixelBox picOrj = new PixelBox();
        private readonly PixelBox picSonuc = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudOran;
        private Label capSonuc;
        private byte[] kaynak;
        private int kw, kh;

        public Hafta03_Odev06()
        {
            AddButton("Resim Yükle", (s, e) => ResimSec(), 130);
            AddLabel("Oran (%):", 75);
            nudOran = AddNumeric(1, 100, 70, 70);
            AddButton("Piksel Atla", (s, e) => Uygula(false), 120);
            AddButton("Ortalama Al", (s, e) => Uygula(true), 120);
            AddButton("%70 ve %30 Birlikte", (s, e) => Birlikte(), 190);
            AddButton("Sayısal Örnek", (s, e) => { metin.Text = Ornek(); }, 140);

            metin.Text = Aciklama();
            TableLayoutPanel t = Izgara(2, 2, 80f, 20f);
            t.ColumnStyles[0].Width = 30; t.ColumnStyles[1].Width = 70;
            t.Controls.Add(Kart("Orijinal resim", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Küçültülmüş resim", picSonuc, null, out capSonuc), 1, 0);
            Panel mk = Kart("Küçültme nasıl yapılır?", metin, null);
            t.Controls.Add(mk, 0, 1);
            t.SetColumnSpan(mk, 2);
            Build(t);
            Info.Text = "Resim yükleyin, oranı yüzde olarak girin (ör. 70 ya da 30) ve bir yöntemi uygulayın.";
        }

        private void ResimSec()
        {
            Bitmap b = Kanal.Yukle(800);
            if (b == null) return;
            kaynak = ImageTools.GetBytes(b, out kw, out kh);
            SetImage(picOrj, b);
            SetImage(picSonuc, null);
            Info.Text = string.Format("Resim {0} x {1} piksel.", kw, kh);
        }

        private bool Hazir(out double oran)
        {
            oran = (double)nudOran.Value / 100.0;
            if (kaynak == null) { MessageBox.Show("Önce bir resim yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            return true;
        }

        private Bitmap Yap(bool ortalama, double oran, out int nw, out int nh)
        {
            nw = Math.Max(1, (int)Math.Round(kw * oran));
            nh = Math.Max(1, (int)Math.Round(kh * oran));
            byte[] o = ortalama ? Kucult.Ortalama(kaynak, kw, kh, nw, nh, oran) : Kucult.Atla(kaynak, kw, kh, nw, nh, oran);
            return ImageTools.FromBytes(o, nw, nh);
        }

        private void Uygula(bool ortalama)
        {
            double oran; if (!Hazir(out oran)) return;
            int nw, nh;
            SetImage(picSonuc, Yap(ortalama, oran, out nw, out nh));
            capSonuc.Text = string.Format("{0} - %{1:0}  ({2} x {3})", ortalama ? "Ortalama alma" : "Piksel atlama", oran * 100, nw, nh);
            Info.Text = string.Format("{0} x {1} → {2} x {3}.  Her hedef piksel için kaynakta x/{4:0.00}, y/{4:0.00} konumuna bakıldı.", kw, kh, nw, nh, oran);
        }

        private void Birlikte()
        {
            if (kaynak == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            foreach (double o in new[] { 0.7, 0.3 })
                foreach (bool ort in new[] { false, true })
                {
                    int nw, nh;
                    Bitmap b = Yap(ort, o, out nw, out nh);
                    gecici.Add(b);
                    items.Add(new KeyValuePair<string, Bitmap>(string.Format("%{0:0} {1} ({2}x{3})", o * 100, ort ? "ortalama" : "atlama", nw, nh), b));
                }
            Bitmap sheet = SheetDuzen.Fit(items, 300, picSonuc);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSonuc, sheet);
            capSonuc.Text = "%70 ve %30 - piksel atlama / ortalama alma";
            Info.Text = "Aynı oranda iki yöntem yan yana: atlama daha tırtıklı, ortalama alma daha pürüzsüz.";
        }

        private static string Aciklama()
        {
            return
"Slayttaki örnek yarı yarıya küçültmeydi (4x4 → 2x2: her 2x2 bloktan bir piksel alınır). Burada her ORANA göre küçültme yapılır:\n\n" +
"  Yeni genişlik  = G · oran,    yeni yükseklik = Y · oran      (ör. 0,7 ya da 0,3)\n" +
"  Hedef (x, y) pikseli için kaynak piksel:   xk = floor(x / oran),   yk = floor(y / oran)\n\n" +
"PİKSEL ATLAMA: kaynaktan yalnızca bir piksel alınır, geri kalanlar atılır. %70'te yaklaşık her 10 pikselden 3'ü atlanır. Hızlıdır ama ince çizgiler kaybolur / tırtıklanır (alias).\n" +
"ORTALAMA ALMA: hedef pikselin kapladığı kaynak bloğunun ortalaması alınır; daha pürüzsüz sonuç verir.\n\n" +
"Not: Oran 1'den küçük olduğu için ters eşleme (hedeften kaynağa) kullanılır; böylece boşluk ya da taşma oluşmaz. \"Sayısal Örnek\" slayttaki 4x4 matrisi %50 ve %75'e küçültür.";
        }

        private static string Mat(byte[] d, int w, int h)
        {
            StringBuilder sb = new StringBuilder();
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++) sb.AppendFormat("{0,4} ", d[(y * w + x) * 4]);
                sb.AppendLine();
            }
            return sb.ToString();
        }

        private static string Ornek()
        {
            int[] v = { 2, 5, 2, 2, 6, 7, 2, 6, 2, 8, 2, 1, 9, 9, 1, 1 };
            byte[] s = new byte[16 * 4];
            for (int i = 0; i < 16; i++) { s[i * 4] = s[i * 4 + 1] = s[i * 4 + 2] = (byte)v[i]; s[i * 4 + 3] = 255; }
            StringBuilder sb = new StringBuilder("SAYISAL ÖRNEK (slayttaki 4x4 matris)\n\n");
            sb.AppendLine(Mat(s, 4, 4));
            foreach (double o in new[] { 0.5, 0.75 })
            {
                int n = (int)Math.Round(4 * o);
                sb.AppendLine(string.Format("───── %{0:0} → {1}x{1} ─────", o * 100, n));
                sb.AppendLine("Piksel atlama (xk = floor(x/oran)):");
                sb.AppendLine(Mat(Kucult.Atla(s, 4, 4, n, n, o), n, n));
                sb.AppendLine("Ortalama alma:");
                sb.AppendLine(Mat(Kucult.Ortalama(s, 4, 4, n, n, o), n, n));
            }
            return sb.ToString();
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 7 (TIKLANAN NOKTA ETRAFINDA DÖNDÜRME) ═════════════════════════
    public class Hafta03_Odev07 : Hafta03Taban
    {
        private readonly Sahne sahne = new Sahne();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudAci;
        private bool var;
        private PointF pt;

        public Hafta03_Odev07()
        {
            AddButton("Resim Yükle", (s, e) => ResimSec(), 130);
            AddLabel("Açı (derece):", 100);
            nudAci = AddNumeric(-360, 360, 30, 80);
            AddButton("Döndür", (s, e) => Dondur(), 110);
            AddButton("Sıfırla", (s, e) => { if (sahne.Img != null) { sahne.Ortala(); var = false; sahne.Invalidate(); } }, 100);

            sahne.MouseDown += (s, e) =>
            {
                if (sahne.Img == null || e.Button != MouseButtons.Left) return;
                if (!sahne.Icinde(e.Location)) { Info.Text = "Dönme noktası resmin üzerinde olmalı."; return; }
                pt = e.Location; var = true;
                Info.Text = string.Format("Dönme noktası ({0}, {1}). Açıyı girip \"Döndür\"e basın.", e.X, e.Y);
                sahne.Invalidate();
            };
            sahne.Paint += (s, e) =>
            {
                if (!var) return;
                e.Graphics.SmoothingMode = SmoothingMode.None;
                using (Pen pn = new Pen(Color.Red, 3f))
                {
                    e.Graphics.DrawLine(pn, pt.X - 8, pt.Y, pt.X + 8, pt.Y);   // küçük artı işareti
                    e.Graphics.DrawLine(pn, pt.X, pt.Y - 8, pt.X, pt.Y + 8);
                }
            };

            metin.Text =
"KULLANIM: Resmin üzerinde bir noktaya tıklayın (küçük kırmızı + işareti çıkar), açıyı yazıp \"Döndür\"e basın. Dönme işleminden sonra işaret kalkar. Tekrar tıklayıp yeniden döndürebilirsiniz. Pozitif açı saat yönündedir.\n\n" +
"FORMÜL (P = (px, py) dönme noktası, θ açı):\n" +
"  x2 = px + (x1 - px)·cosθ - (y1 - py)·sinθ\n" +
"  y2 = py + (x1 - px)·sinθ + (y1 - py)·cosθ\n\n" +
"Önce noktayı P merkezli koordinata taşırız (x1 - px, y1 - py), orada orijin etrafında döndürürüz, sonra geri taşırız. Kodda bu, matrise RotateAt(θ, P) eklemekle yapılır; resim her seferinde ORİJİNALİNDEN çizildiği için ardışık döndürmelerde kalite kaybı olmaz ve sahne dışına çıkan kısımlar silinmez.";
            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.Controls.Add(Kart("Resim üzerinde dönme noktasına tıklayın", sahne, null), 0, 0);
            t.Controls.Add(Kart("Açıklama", metin, null), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin ve üzerinde bir noktaya tıklayın.";
        }

        private void ResimSec()
        {
            if (!SahneResmiYukle(sahne, 420)) return;
            var = false;
        }

        private void Dondur()
        {
            if (sahne.Img == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            if (!var) { Info.Text = "Önce resim üzerinde dönme noktasına tıklayın."; return; }
            sahne.M.RotateAt((float)nudAci.Value, pt, MatrixOrder.Append);
            var = false;
            Info.Text = string.Format("({0:0}, {1:0}) noktası etrafında {2}° döndürüldü; işaret kaldırıldı.", pt.X, pt.Y, nudAci.Value);
            sahne.Invalidate();
        }
    }

    // ═════════════════════════ ÖLÇEKLEME KUTUSU (8 TUTAMAÇLI) ═════════════════════════
    public class OlcekTuval : Control
    {
        public Bitmap Img;
        public RectangleF R, R0;
        public InterpolationMode Mod = InterpolationMode.HighQualityBilinear;
        public event EventHandler Degisti;
        private int tut = -1;
        private RectangleF basla;
        private PointF anchor;
        private PointF tutPt;

        public OlcekTuval()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(214, 217, 222);
        }

        public void Sifirla()
        {
            if (Img == null) return;
            float w = Img.Width, h = Img.Height;
            R = new RectangleF((Width - w) / 2f, (Height - h) / 2f, w, h);
            R0 = R;
            Invalidate();
        }

        private PointF Tut(int i)
        {
            float l = R.Left, t = R.Top, r = R.Right, b = R.Bottom, cx = (l + r) / 2, cy = (t + b) / 2;
            switch (i)
            {
                case 0: return new PointF(l, t);
                case 1: return new PointF(cx, t);
                case 2: return new PointF(r, t);
                case 3: return new PointF(r, cy);
                case 4: return new PointF(r, b);
                case 5: return new PointF(cx, b);
                case 6: return new PointF(l, b);
                default: return new PointF(l, cy);
            }
        }

        private int Bul(Point q)
        {
            if (Img == null) return -1;
            for (int i = 0; i < 8; i++)
            {
                PointF p = Tut(i);
                if (Math.Abs(q.X - p.X) <= 8 && Math.Abs(q.Y - p.Y) <= 8) return i;
            }
            return -1;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            tut = Bul(e.Location);
            if (tut >= 0) { basla = R; anchor = Tut((tut + 4) % 8); tutPt = Tut(tut); }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (tut < 0)
            {
                int k = Bul(e.Location);
                Cursor = k < 0 ? Cursors.Default : (k % 2 == 0 ? (k == 0 || k == 4 ? Cursors.SizeNWSE : Cursors.SizeNESW) : (k == 1 || k == 5 ? Cursors.SizeNS : Cursors.SizeWE));
                return;
            }

            float sx = 1, sy = 1;
            float dx = tutPt.X - anchor.X, dy = tutPt.Y - anchor.Y;
            bool kose = tut % 2 == 0;
            if (kose)
            {
                // Oran bozulmaz: iki yönde de aynı ölçek
                float a = Math.Abs(dx) > 1e-3 ? (e.X - anchor.X) / dx : 1;
                float b = Math.Abs(dy) > 1e-3 ? (e.Y - anchor.Y) / dy : 1;
                float s = Math.Max(Math.Abs(a), Math.Abs(b));
                s = Math.Max(0.05f, s);
                sx = sy = s;
            }
            else if (tut == 3 || tut == 7) sx = Math.Max(0.05f, (e.X - anchor.X) / dx);
            else sy = Math.Max(0.05f, (e.Y - anchor.Y) / dy);

            float x0 = anchor.X + (basla.Left - anchor.X) * sx, x1 = anchor.X + (basla.Right - anchor.X) * sx;
            float y0 = anchor.Y + (basla.Top - anchor.Y) * sy, y1 = anchor.Y + (basla.Bottom - anchor.Y) * sy;
            R = new RectangleF(Math.Min(x0, x1), Math.Min(y0, y1), Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            Invalidate();
            if (Degisti != null) Degisti(this, EventArgs.Empty);
        }

        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); tut = -1; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            if (Img == null) return;
            g.InterpolationMode = Mod;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(Img, R);
            g.SmoothingMode = SmoothingMode.None;
            using (Pen p = new Pen(Color.FromArgb(0, 120, 215), 1f) { DashStyle = DashStyle.Dash })
                g.DrawRectangle(p, R.X, R.Y, R.Width, R.Height);
            for (int i = 0; i < 8; i++)
            {
                PointF q = Tut(i);
                g.FillRectangle(Brushes.Black, q.X - 4, q.Y - 4, 8, 8);
                g.DrawRectangle(Pens.White, q.X - 4, q.Y - 4, 8, 8);
            }
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 8 (MOUSE İLE ÖLÇEKLEME) ═════════════════════════
    public class Hafta03_Odev08 : Hafta03Taban
    {
        private readonly OlcekTuval tuval = new OlcekTuval();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly ComboBox cbMod;

        public Hafta03_Odev08()
        {
            AddButton("Resim Yükle", (s, e) => ResimSec(), 130);
            AddButton("Ölçeği Sıfırla", (s, e) => tuval.Sifirla(), 150);
            AddLabel("Yöntem:", 65);
            cbMod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Font = Theme.F(11f), Margin = new Padding(0, 7, 14, 6) };
            cbMod.Items.AddRange(new object[] { "Piksel interpolasyonu", "Piksel değiştirme (en yakın)" });
            cbMod.SelectedIndex = 0;
            cbMod.SelectedIndexChanged += (s, e) =>
            {
                tuval.Mod = cbMod.SelectedIndex == 0 ? InterpolationMode.HighQualityBilinear : InterpolationMode.NearestNeighbor;
                tuval.Invalidate();
            };
            Bar.Controls.Add(cbMod);

            tuval.Degisti += (s, e) => Bilgi();
            metin.Text =
"KULLANIM\n\n" +
"• Resmin KÖŞELERİNDEKİ kutucuklardan tutup sürükleyin: karşı köşe sabit kalır, resim bırakılan noktaya kadar küçülür ya da büyür. ORAN BOZULMAZ (iki yönde aynı ölçek).\n" +
"• KENAR ORTALARINDAKİ kutucuklardan çekerseniz yalnızca o yönde (yatay ya da dikey) uzar/kısalır, ORAN BOZULUR.\n\n" +
"FORMÜL: Sabit nokta A (karşı köşe/kenar), tutamaç T, fare M ise ölçek\n" +
"   s = (M - A) / (T - A)\n" +
"   köşede  sx = sy = max(|sx|, |sy|)   (oran korunur)\n" +
"   yeni nokta  x' = Ax + (x - Ax)·sx ,  y' = Ay + (y - Ay)·sy\n\n" +
"Büyütürken piksel boşluğu kalmaması için ters eşleme + interpolasyon kullanılır (bkz. Ödev 4 ve Ödev 9). Üstteki seçimle \"piksel değiştirme\" ve \"interpolasyon\" arasında geçip farkı görebilirsiniz.";
            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.Controls.Add(Kart("Köşe/kenar kutucuklarından çekin", tuval, null), 0, 0);
            t.Controls.Add(Kart("Açıklama", metin, null), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin; köşelerden tutup sürükleyerek oranlı, kenar ortalarından tutup oransız ölçekleyin.";
        }

        private void ResimSec()
        {
            Bitmap b = Kanal.Yukle(300);
            if (b == null) return;
            if (Resim != null) Resim.Dispose();
            Resim = b;
            tuval.Img = b;
            tuval.Sifirla();
            Bilgi();
        }

        private void Bilgi()
        {
            if (tuval.Img == null) return;
            RectangleF r = tuval.R;
            Info.Text = string.Format("Boyut: {0:0} x {1:0} piksel   (orijinal {2} x {3};  ölçek x: {4:0.00},  y: {5:0.00})",
                r.Width, r.Height, tuval.Img.Width, tuval.Img.Height, r.Width / tuval.Img.Width, r.Height / tuval.Img.Height);
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 9 (PİKSEL DEĞİŞTİRME - İNTERPOLASYON KARŞILAŞTIRMASI) ═════════════════════════
    public class Hafta03_Odev09 : Hafta03Taban
    {
        private readonly PixelBox picA = new PixelBox(), picB = new PixelBox(), zoomA = new PixelBox(), zoomB = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudOran;
        private byte[] kaynak;
        private int kw, kh;

        public Hafta03_Odev09()
        {
            AddButton("Küçük Resim Yükle", (s, e) => ResimSec(), 180);
            AddLabel("Büyütme oranı:", 115);
            nudOran = AddNumeric(2, 8, 4, 70);
            AddButton("Büyüt ve Karşılaştır", (s, e) => Calistir(), 190);

            metin.Text =
"İKİ YÖNTEM\n" +
"1) PİKSEL DEĞİŞTİRME (replikasyon): her kaynak piksel oran x oran kadar hedef piksele KOPYALANIR. Yeni renk üretilmez, bu yüzden kenarlarda kare kare basamaklar (bloklaşma) görülür.\n" +
"2) PİKSEL İNTERPOLASYONU (bilinear): hedef pikselin kaynaktaki karşılığı çevresindeki 4 pikselden uzaklığa göre ağırlıklı ortalamayla hesaplanır. Geçişler yumuşak olur, kenarlar biraz bulanıklaşır.\n\n" +
"Paint'te yakınlaştırıp bakmak yerine aşağıdaki \"yakın plan\" kutuları iki sonucun ORTASINDAKİ aynı bölgeyi büyüterek yan yana gösterir.\n\n" +
"SONUÇ: Daha iyi görüntüyü interpolasyon verir; piksel değiştirme basamaklı ve \"Lego\" gibi görünür. Tek avantajı hızlı olması ve orijinal renkleri bozmamasıdır (piksel sanatı/ikonlar için uygundur).";

            TableLayoutPanel t = Izgara(3, 2, 62f, 38f);
            t.Controls.Add(Kart("Piksel Değiştirme (kopyalama)", picA, null), 0, 0);
            t.Controls.Add(Kart("Piksel İnterpolasyonu (bilinear)", picB, null), 1, 0);
            t.Controls.Add(Kart("Açıklama", metin, null), 2, 0);
            t.SetRowSpan(t.GetControlFromPosition(2, 0), 2);
            t.Controls.Add(Kart("Yakın plan - değiştirme", zoomA, null), 0, 1);
            t.Controls.Add(Kart("Yakın plan - interpolasyon", zoomB, null), 1, 1);
            Build(t);
            Info.Text = "Küçük bir resim yükleyin (en uzun kenarı 200 piksele kadar küçültülür), oranı seçin.";
        }

        private void ResimSec()
        {
            Bitmap b = Kanal.Yukle(200);
            if (b == null) return;
            kaynak = ImageTools.GetBytes(b, out kw, out kh);
            b.Dispose();
            Info.Text = string.Format("Resim {0} x {1} piksel.", kw, kh);
        }

        private void Calistir()
        {
            if (kaynak == null) { MessageBox.Show("Önce küçük bir resim yükleyin."); return; }
            double sc = (double)nudOran.Value;
            int nw = (int)Math.Round(kw * sc), nh = (int)Math.Round(kh * sc);
            Cursor.Current = Cursors.WaitCursor;
            byte[] a = Buyut.EnYakin(kaynak, kw, kh, nw, nh, sc);
            byte[] b = Buyut.Bilinear(kaynak, kw, kh, nw, nh, sc);
            SetImage(picA, ImageTools.FromBytes(a, nw, nh));
            SetImage(picB, ImageTools.FromBytes(b, nw, nh));

            int c = Math.Min(Math.Min(nw, nh), 60), ox = (nw - c) / 2, oy = (nh - c) / 2;
            SetImage(zoomA, Kes(a, nw, ox, oy, c));
            SetImage(zoomB, Kes(b, nw, ox, oy, c));
            Cursor.Current = Cursors.Default;
            Info.Text = string.Format("{0} x {1} → {2} x {3} (x{4}). Solda basamaklı, sağda yumuşak geçişli sonuç.", kw, kh, nw, nh, sc);
        }

        private static Bitmap Kes(byte[] d, int w, int ox, int oy, int c)
        {
            byte[] k = new byte[c * c * 4];
            for (int y = 0; y < c; y++) Array.Copy(d, ((oy + y) * w + ox) * 4, k, y * c * 4, c * 4);
            return ImageTools.FromBytes(k, c, c);
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 10 (MOUSE İLE DÖNDÜRME) ═════════════════════════
    public class Hafta03_Odev10 : Hafta03Taban
    {
        private readonly Sahne sahne = new Sahne();
        private bool surukle;
        private double a0, aci;
        private Matrix m0;
        private PointF merkez;

        public Hafta03_Odev10()
        {
            AddButton("Resim Yükle", (s, e) => { SahneResmiYukle(sahne, 400); }, 130);
            AddButton("Sıfırla", (s, e) => { if (sahne.Img != null) { sahne.Ortala(); sahne.Invalidate(); } }, 100);

            sahne.MouseDown += (s, e) =>
            {
                if (sahne.Img == null || e.Button != MouseButtons.Left || !sahne.Icinde(e.Location)) return;
                merkez = Egme.Merkez(sahne);
                a0 = Math.Atan2(e.Y - merkez.Y, e.X - merkez.X);
                m0 = sahne.M.Clone();
                aci = 0; surukle = true;
            };
            sahne.MouseMove += (s, e) =>
            {
                if (!surukle) return;
                aci = Math.Atan2(e.Y - merkez.Y, e.X - merkez.X) - a0;
                Info.Text = string.Format("Dönme açısı: {0:0.0}°  (merkez: {1:0}, {2:0})", aci * 180 / Math.PI, merkez.X, merkez.Y);
                sahne.Invalidate();
            };
            sahne.MouseUp += (s, e) =>
            {
                if (!surukle) return;
                surukle = false;
                Matrix m = m0.Clone();
                m.RotateAt((float)(aci * 180 / Math.PI), merkez, MatrixOrder.Append);
                sahne.M = m;                    // resim son dikdörtgenin içinde dönmüş olarak kalır
                sahne.Invalidate();             // picturebox dışına taşan kısımlar zaten görünmez
            };
            sahne.Paint += (s, e) =>
            {
                if (!surukle) return;
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                PointF[] c = sahne.Koseler();
                Matrix r = new Matrix();
                r.RotateAt((float)(aci * 180 / Math.PI), merkez);
                r.TransformPoints(c);
                using (Pen pn = new Pen(Color.Red, 2f))
                    for (int i = 0; i < 4; i++) g.DrawLine(pn, c[i], c[(i + 1) % 4]);   // 4 kenar çizgisi fareyi izler
                g.FillEllipse(Brushes.Red, merkez.X - 4, merkez.Y - 4, 8, 8);
                using (Pen pn = new Pen(Color.FromArgb(150, 0, 0, 0), 1f) { DashStyle = DashStyle.Dot })
                    g.DrawLine(pn, merkez, new PointF((float)(merkez.X + 200 * Math.Cos(a0 + aci)), (float)(merkez.Y + 200 * Math.Sin(a0 + aci))));
            };

            Build(Kart("Resme basılı tutup döndürün; bırakınca resim son konumunda kalır", sahne, null));
            Info.Text = "Resim yükleyin, üzerinde sol tuşa basılı tutup fareyi merkez etrafında çevirin: 4 kenar çizgisi fareyi izler.";
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 11 (KAYDIRMA İLE DÖNDÜRME, AÇISIZ) ═════════════════════════
    public class Hafta03_Odev11 : Hafta03Taban
    {
        private readonly Sahne sahne = new Sahne();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudD;
        private readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer { Interval = 700 };
        private int adim;
        private double a, s;
        private PointF c;

        public Hafta03_Odev11()
        {
            AddButton("Resim Yükle", (x, e) => { SahneResmiYukle(sahne, 380); }, 130);
            AddLabel("Köşe kayması (px):", 150);
            nudD = AddNumeric(1, 400, 50, 70);
            AddButton("Saat Yönünde ↻", (x, e) => Baslat(1), 160);
            AddButton("Saat Yönü Tersi ↺", (x, e) => Baslat(-1), 170);
            AddButton("Sıfırla", (x, e) => { if (sahne.Img != null) { tm.Stop(); sahne.Ortala(); } }, 100);
            tm.Tick += (x, e) => Adim();

            metin.Text =
"AÇI KULLANMADAN, SADECE KAYDIRMAYLA DÖNDÜRME\n\n" +
"Bir dönme, üç eğme (kaydırma) işleminin ardışık uygulanmasıdır (Paeth döndürmesi):\n" +
"  1) Yatay kaydırma : x' = x - a·(y - cy)\n" +
"  2) Dikey kaydırma : y' = y + s·(x - cx)\n" +
"  3) Yatay kaydırma : x' = x - a·(y - cy)\n\n" +
"Burada a = tan(θ/2) ve s = sin θ. Kullanıcıdan AÇI istenmez; köşenin kaç piksel kaydırılacağı (d) verilir:\n" +
"  Resmin köşesi merkezden H/2 uzaklıkta olduğundan  a·(H/2) = d  →  a = 2d / H\n" +
"  ve bu kayma miktarından dönme açısı kendiliğinden çıkar: θ = 2·atan(a), s = sin θ.\n\n" +
"Örnek: H = 300, d = 50 → a = 0,333 → θ ≈ 36,9°.\n\n" +
"Saat yönünde için a ve s pozitif, tersi için negatif alınır (iki yönde de çalışır). Üç adım 0,7 sn arayla gösterilir; resim yine orijinal piksellerinden çizilir.";
            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.Controls.Add(Kart("Kaydırmayla döndürme", sahne, null), 0, 0);
            t.Controls.Add(Kart("Yöntem", metin, null), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin, köşe kayma miktarını (varsayılan 50 piksel) seçip yöne basın.";
        }

        private void Baslat(int yon)
        {
            if (sahne.Img == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            if (tm.Enabled) return;
            double H = sahne.Img.Height;
            double th = yon * 2 * Math.Atan(2.0 * (double)nudD.Value / H);
            a = Math.Tan(th / 2); s = Math.Sin(th);
            c = Egme.Merkez(sahne);
            adim = 0;
            Info.Text = string.Format("d = {0} px → a = {1:0.000}, s = {2:0.000}, θ = {3:0.0}°", nudD.Value, a, s, th * 180 / Math.PI);
            tm.Start();
        }

        private void Adim()
        {
            adim++;
            sahne.M.Multiply(adim == 2 ? Egme.Y(s, c) : Egme.X(a, c), MatrixOrder.Append);
            sahne.Invalidate();
            Info.Text += string.Format("   | adım {0}/3", adim);
            if (adim >= 3) tm.Stop();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tm.Dispose();
            base.Dispose(disposing);
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 12-a (GEOMETRİK DÖNÜŞÜMLE DÖNDÜRME + ALİAS DÜZELTME) ═════════════════════════
    public class Hafta03_Odev12a : Hafta03Taban
    {
        private readonly PixelBox picOrj = new PixelBox(), picSonuc = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudAci;
        private Label capSonuc;
        private byte[] src, rot;
        private bool[] dolu, ic;
        private int sw, sh, rw, rh;

        public Hafta03_Odev12a()
        {
            AddButton("Resim Yükle", (s, e) => ResimSec(), 130);
            AddLabel("Açı (derece):", 100);
            nudAci = AddNumeric(-360, 360, 30, 80);
            AddButton("1) Döndür (ileri eşleme)", (s, e) => Dondur(), 220);
            AddButton("2) Boşlukları Doldur", (s, e) => Doldur(), 180);
            AddButton("Ters Eşleme (öneri)", (s, e) => Ters(), 180);

            metin.Text = Aciklama();
            TableLayoutPanel t = Izgara(2, 2, 62f, 38f);
            t.Controls.Add(Kart("Orijinal", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Döndürülmüş", picSonuc, null, out capSonuc), 1, 0);
            Panel mk = Kart("Alias boşlukları ve çözümü", metin, null);
            t.Controls.Add(mk, 0, 1);
            t.SetColumnSpan(mk, 2);
            Build(t);
            Info.Text = "Resim yükleyin, açıyı girin: önce ileri eşlemeyle döndürün (siyah noktalar oluşur), sonra boşlukları doldurun.";
        }

        private void ResimSec()
        {
            Bitmap b = Kanal.Yukle(350);
            if (b == null) return;
            src = ImageTools.GetBytes(b, out sw, out sh);
            SetImage(picOrj, b);
            SetImage(picSonuc, null);
            rot = null;
        }

        private double Th { get { return (double)nudAci.Value * Math.PI / 180.0; } }

        // Döndürülmüş tuvalin ölçüleri; resim merkezi etrafında döner
        private void Olcu(out double cx, out double cy, out double minX, out double minY)
        {
            cx = (sw - 1) / 2.0; cy = (sh - 1) / 2.0;
            double cs = Math.Cos(Th), sn = Math.Sin(Th);
            minX = 1e9; minY = 1e9; double maxX = -1e9, maxY = -1e9;
            double[,] k = { { -cx, -cy }, { cx, -cy }, { cx, cy }, { -cx, cy } };
            for (int i = 0; i < 4; i++)
            {
                double X = k[i, 0] * cs - k[i, 1] * sn, Y = k[i, 0] * sn + k[i, 1] * cs;
                minX = Math.Min(minX, X); maxX = Math.Max(maxX, X); minY = Math.Min(minY, Y); maxY = Math.Max(maxY, Y);
            }
            rw = (int)Math.Ceiling(maxX - minX) + 1; rh = (int)Math.Ceiling(maxY - minY) + 1;
        }

        private bool KaynakHazir()
        {
            if (src == null) { MessageBox.Show("Önce bir resim yükleyin."); return false; }
            return true;
        }

        private void Dondur()
        {
            if (!KaynakHazir()) return;
            double cx, cy, minX, minY; Olcu(out cx, out cy, out minX, out minY);
            double cs = Math.Cos(Th), sn = Math.Sin(Th);
            rot = new byte[rw * rh * 4]; dolu = new bool[rw * rh]; ic = new bool[rw * rh];
            for (int i = 0; i < rot.Length; i += 4) { rot[i] = rot[i + 1] = rot[i + 2] = 245; rot[i + 3] = 255; }

            // Resmin içinde kalan hedef pikseller (boşlukların hangisinin resim içinde olduğunu bilmek için)
            for (int y = 0; y < rh; y++)
                for (int x = 0; x < rw; x++)
                {
                    double dx = x + minX, dy = y + minY;
                    double sx = dx * cs + dy * sn + cx, sy = -dx * sn + dy * cs + cy;
                    ic[y * rw + x] = sx >= -0.5 && sx < sw - 0.5 && sy >= -0.5 && sy < sh - 0.5;
                }

            // İLERİ EŞLEME: x2 = dx cosθ - dy sinθ,  y2 = dx sinθ + dy cosθ
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                {
                    double dx = x - cx, dy = y - cy;
                    int X = (int)Math.Round(dx * cs - dy * sn - minX), Y = (int)Math.Round(dx * sn + dy * cs - minY);
                    if (X < 0 || Y < 0 || X >= rw || Y >= rh) continue;
                    int si = (y * sw + x) * 4, di = (Y * rw + X) * 4;
                    rot[di] = src[si]; rot[di + 1] = src[si + 1]; rot[di + 2] = src[si + 2];
                    dolu[Y * rw + X] = true;
                }

            int bos = 0, toplam = 0;
            for (int i = 0; i < ic.Length; i++)
                if (ic[i]) { toplam++; if (!dolu[i]) { bos++; rot[i * 4] = rot[i * 4 + 1] = rot[i * 4 + 2] = 0; } }
            Goster("İleri eşleme (siyah noktalar = alias boşlukları)");
            Info.Text = string.Format("{0}° döndürüldü: resim içinde {1} piksel boş kaldı (%{2:0.0}) → siyah noktalar. Şimdi \"Boşlukları Doldur\".", nudAci.Value, bos, 100.0 * bos / Math.Max(1, toplam));
        }

        private void Doldur()
        {
            if (rot == null) { MessageBox.Show("Önce \"Döndür\"e basın."); return; }
            int tur = 0, doldurulan = 0;
            while (tur < 6)
            {
                List<int> yeni = new List<int>();
                List<byte[]> renk = new List<byte[]>();
                for (int y = 0; y < rh; y++)
                    for (int x = 0; x < rw; x++)
                    {
                        int p = y * rw + x;
                        if (!ic[p] || dolu[p]) continue;
                        int n = 0, b = 0, g = 0, r = 0;
                        for (int j = -1; j <= 1; j++)
                            for (int i = -1; i <= 1; i++)
                            {
                                int xx = x + i, yy = y + j;
                                if ((i == 0 && j == 0) || xx < 0 || yy < 0 || xx >= rw || yy >= rh || !dolu[yy * rw + xx]) continue;
                                int q = (yy * rw + xx) * 4;
                                b += rot[q]; g += rot[q + 1]; r += rot[q + 2]; n++;
                            }
                        if (n > 0) { yeni.Add(p); renk.Add(new[] { (byte)(b / n), (byte)(g / n), (byte)(r / n) }); }
                    }
                if (yeni.Count == 0) break;
                for (int k = 0; k < yeni.Count; k++)
                {
                    int q = yeni[k] * 4;
                    rot[q] = renk[k][0]; rot[q + 1] = renk[k][1]; rot[q + 2] = renk[k][2];
                    dolu[yeni[k]] = true;
                }
                doldurulan += yeni.Count; tur++;
            }
            Goster("Boşluklar komşu ortalamasıyla dolduruldu");
            Info.Text = string.Format("{0} boş piksel, her biri çevresindeki dolu piksellerin ortalamasıyla dolduruldu ({1} tur).", doldurulan, tur);
        }

        private void Ters()
        {
            if (!KaynakHazir()) return;
            double cx, cy, minX, minY; Olcu(out cx, out cy, out minX, out minY);
            double cs = Math.Cos(Th), sn = Math.Sin(Th);
            rot = new byte[rw * rh * 4];
            for (int y = 0; y < rh; y++)
                for (int x = 0; x < rw; x++)
                {
                    double dx = x + minX, dy = y + minY;
                    int sx = (int)Math.Round(dx * cs + dy * sn + cx), sy = (int)Math.Round(-dx * sn + dy * cs + cy);
                    int di = (y * rw + x) * 4;
                    if (sx >= 0 && sy >= 0 && sx < sw && sy < sh)
                    {
                        int si = (sy * sw + sx) * 4;
                        rot[di] = src[si]; rot[di + 1] = src[si + 1]; rot[di + 2] = src[si + 2];
                    }
                    else rot[di] = rot[di + 1] = rot[di + 2] = 245;
                    rot[di + 3] = 255;
                }
            dolu = null;
            Goster("Ters eşleme (boşluk yok)");
            Info.Text = "Ters eşleme: her HEDEF piksel için formülün tersiyle kaynak piksel bulundu, hiç boşluk oluşmadı.";
        }

        private void Goster(string baslik)
        {
            SetImage(picSonuc, ImageTools.FromBytes(rot, rw, rh));
            capSonuc.Text = baslik + string.Format("  -  {0} x {1}", rw, rh);
        }

        private static string Aciklama()
        {
            return
"GEOMETRİK DÖNÜŞÜM: Resmin merkezi (cx, cy) etrafında θ kadar döndürmek için her piksele (dx = x - cx, dy = y - cy):\n" +
"   x2 = dx·cosθ - dy·sinθ + (yeni merkez),   y2 = dx·sinθ + dy·cosθ + (yeni merkez)\n\n" +
"SORUN: Bu İLERİ EŞLEME'dir. Koordinatlar yuvarlanır; bazı hedef pikseller birden çok kaynak alır, bazılarına HİÇ kaynak düşmez → resimde SİYAH NOKTALAR (alias boşlukları) oluşur.\n\n" +
"İSTENEN ÇÖZÜM (2. buton): Siyah noktaların çevresindeki 8 komşu pikselden RENKLİ (dolu) olanlar okunur, ortalaması alınır ve boş piksele yazılır; böylece boşluklar kapanır. Yeni doldurulan pikseller aynı turda kullanılmaz (tur tur ilerlenir). Resmin dışındaki zemin (gri) boşluk sayılmaz, çünkü ters formülle kaynağın resim içinde olup olmadığı kontrol edilir.\n\n" +
"DAHA İYİ ALGORİTMA (BÜYÜK HARFLE): HEDEF PİKSELLERİ DOLAŞIP HER BİRİ İÇİN DÖNÜŞÜMÜN TERSİ UYGULANARAK KAYNAK RESİMDEKİ KONUMUNU BULMAK (TERS EŞLEME / INVERSE MAPPING):  xk = dx·cosθ + dy·sinθ + cx,  yk = -dx·sinθ + dy·cosθ + cy.  BÖYLECE HER HEDEF PİKSEL KESİNLİKLE BİR DEĞER ALIR, HİÇBİR BOŞLUK KALMAZ VE ORTALAMA ALMAYA GEREK DUYULMAZ. KALİTE İÇİN BİLİNEAR İNTERPOLASYON EKLENİRSE KENARLAR DA PÜRÜZSÜZ OLUR.";
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 12-b (KÖŞEDEN, YANA VE AŞAĞI KAYDIRARAK DÖNDÜRME) ═════════════════════════
    public class Hafta03_Odev12b : Hafta03Taban
    {
        private readonly Sahne sahne = new Sahne();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudAci;
        private readonly ComboBox cbKose;
        private readonly CheckBox chkSigdir;
        private Matrix baz;

        public Hafta03_Odev12b()
        {
            AddButton("Resim Yükle", (s, e) => ResimSec(), 130);
            AddLabel("Köşe:", 50);
            cbKose = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120, Font = Theme.F(11f), Margin = new Padding(0, 7, 14, 6) };
            cbKose.Items.AddRange(new object[] { "Sol üst", "Sağ üst", "Sağ alt", "Sol alt" });
            cbKose.SelectedIndex = 0;
            cbKose.SelectedIndexChanged += (s, e) => Uygula(3);
            Bar.Controls.Add(cbKose);
            AddLabel("Açı (derece):", 100);
            nudAci = AddNumeric(-180, 180, 30, 70);
            chkSigdir = AddCheck("Dışa taşanı kaybetme", 180);
            chkSigdir.Checked = true;
            AddButton("1. Kayma", (s, e) => Uygula(1), 100);
            AddButton("2. Kayma", (s, e) => Uygula(2), 100);
            AddButton("3. Kayma (sonuç)", (s, e) => Uygula(3), 160);

            metin.Text =
"AÇI VERİLDİĞİ ZAMAN SEÇİLEN KÖŞE ETRAFINDA TAM O AÇI KADAR DÖNDÜRME (üç kaydırmayla)\n\n" +
"Notlardaki formül resmin ortasına göre kaymaydı; burada sabit nokta olarak SEÇİLEN KÖŞE (px, py) alınır:\n" +
"  a = tan(θ/2),   s = sin θ\n" +
"  1) Yana kaydır   : x' = x - a·(y - py)\n" +
"  2) Aşağı kaydır  : y' = y + s·(x - px)\n" +
"  3) Yana kaydır   : x'' = x' - a·(y' - py)\n" +
"Üç kaymanın bileşkesi, matris çarpımıyla:  [[1,-a],[0,1]]·[[1,0],[s,1]]·[[1,-a],[0,1]] = [[cosθ, -sinθ],[sinθ, cosθ]]. Yani tam θ kadar dönme.\n\n" +
"Kontrol (θ = 90°): a = tan45° = 1, s = 1 → (x, y) → (x - y, y) → (x - y, y + x - y = x) → (x - y - x, x) = (-y, x). 90° dönme doğru.\n\n" +
"RESİM DIŞINA ÇIKAN KISIMLAR (BÜYÜK HARFLE): KÖŞE ETRAFINDA DÖNEN RESİM SAHNENİN DIŞINA TAŞABİLİR. ÇÖZÜM: DÖNÜŞÜM HER SEFERİNDE ORİJİNAL PİKSELLERDEN HESAPLANIR (KAYBOLAN PİKSEL YOKTUR) VE ÇERÇEVEYE SIĞMASI İÇİN DÖNMÜŞ RESMİN SINIR KUTUSU HESAPLANIP GEREKİRSE KÜÇÜLTÜLÜP/KAYDIRILARAK SAHNE İÇİNE ALINIR. İşaretli kutuyu kapatırsanız taşan kısımlar görünmez kalır; açınca tamamı görünür.\n\n" +
"Adım adım izlemek için 1., 2., 3. kayma butonlarını kullanın.";
            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.Controls.Add(Kart("Köşe etrafında kaydırarak döndürme", sahne, null), 0, 0);
            t.Controls.Add(Kart("Formüller", metin, null), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin, köşeyi ve açıyı seçip kaymaları uygulayın.";

            sahne.Paint += (s, e) =>
            {
                if (sahne.Img == null) return;
                PointF p = Pivot();
                e.Graphics.FillEllipse(Brushes.Red, p.X - 5, p.Y - 5, 10, 10);
            };
        }

        private void ResimSec()
        {
            if (!SahneResmiYukle(sahne, 300)) return;
            baz = sahne.M.Clone();
        }

        private PointF Pivot()
        {
            // Pivot, dönüşümden önceki (baz) matristeki seçili köşedir
            PointF[] p = { new PointF(0, 0), new PointF(sahne.Img.Width, 0), new PointF(sahne.Img.Width, sahne.Img.Height), new PointF(0, sahne.Img.Height) };
            Matrix m = baz != null ? baz : sahne.M;
            m.TransformPoints(p);
            return p[Math.Max(0, cbKose.SelectedIndex)];
        }

        private void Uygula(int n)
        {
            if (sahne.Img == null || baz == null) return;
            double th = (double)nudAci.Value * Math.PI / 180.0;
            double a = Math.Tan(th / 2), s = Math.Sin(th);
            PointF pv = Pivot();
            Matrix m = baz.Clone();
            if (Math.Abs(nudAci.Value) == 180) { a = 0; }          // tan(90°) tanımsız: 180° = iki ayna, dönme matrisi doğrudan
            if (n >= 1) m.Multiply(Egme.X(a, pv), MatrixOrder.Append);
            if (n >= 2) m.Multiply(Egme.Y(s, pv), MatrixOrder.Append);
            if (n >= 3) m.Multiply(Egme.X(a, pv), MatrixOrder.Append);
            sahne.M = m;
            if (Math.Abs(nudAci.Value) == 180 && n >= 3) sahne.M.RotateAt(180f, pv, MatrixOrder.Append);
            if (chkSigdir.Checked) Egme.Sigdir(sahne);
            sahne.Invalidate();
            Info.Text = string.Format("θ = {0}°,  a = tan(θ/2) = {1:0.000},  s = sinθ = {2:0.000}   |  {3}. kayma uygulandı", nudAci.Value, a, s, n);
        }
    }

    // ═════════════════════════ HAFTA 3 - EĞME FORMÜLLERİNİN ÇIKARILIŞI (TÜM YÖNLER) ═════════════════════════
    public class Hafta03_EgmeFormulleri : Hafta03Taban
    {
        private readonly Sahne sahne = new Sahne();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly ComboBox cb;
        private readonly NumericUpDown nudB;

        // ad, yatay mı, sabit kenar sonda mı (Y / G), işaret
        private static readonly object[][] Yonler =
        {
            new object[]{ "Alt kenar sağa (üst kenar sabit)   x2 = x1 + b·y1",          true,  false,  1 },
            new object[]{ "Alt kenar sola (üst kenar sabit)   x2 = x1 - b·y1",          true,  false, -1 },
            new object[]{ "Sağ kenar aşağı (sol kenar sabit)  y2 = y1 + b·x1",          false, false,  1 },
            new object[]{ "Sağ kenar yukarı (sol kenar sabit) y2 = y1 - b·x1",          false, false, -1 },
            new object[]{ "Üst kenar sağa (alt kenar sabit)   x2 = x1 - b·(y1 - Y)",    true,  true,  -1 },
            new object[]{ "Üst kenar sola (alt kenar sabit)   x2 = x1 + b·(y1 - Y)",    true,  true,   1 },
            new object[]{ "Sol kenar yukarı (sağ kenar sabit) y2 = y1 + b·(x1 - G)",    false, true,   1 },
            new object[]{ "Sol kenar aşağı (sağ kenar sabit)  y2 = y1 - b·(x1 - G)",    false, true,  -1 },
        };

        public Hafta03_EgmeFormulleri()
        {
            AddButton("Resim Yükle", (s, e) => { if (SahneResmiYukle(sahne, 280)) Guncelle(); }, 130);
            AddLabel("Yön:", 40);
            cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 420, Font = Theme.F(10f), Margin = new Padding(0, 9, 14, 6) };
            foreach (object[] y in Yonler) cb.Items.Add((string)y[0]);
            cb.SelectedIndex = 0;
            cb.SelectedIndexChanged += (s, e) => Guncelle();
            Bar.Controls.Add(cb);
            AddLabel("b (x100):", 75);
            nudB = AddNumeric(0, 300, 40, 70);
            nudB.ValueChanged += (s, e) => Guncelle();

            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.Controls.Add(Kart("Formülle eğilmiş resim (kenar: mavi)", sahne, null), 0, 0);
            t.Controls.Add(Kart("Çıkarılış ve doğrulama", metin, null), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin ve yönleri seçin: sonuç aşağıdaki FORMÜLLE hesaplanır, kenarlar eğik çerçeveyle gösterilir.";

            sahne.Paint += (s, e) =>
            {
                if (sahne.Img == null) return;
                using (Pen pn = new Pen(Color.FromArgb(0, 120, 215), 2f)) e.Graphics.DrawPolygon(pn, sahne.Koseler());
            };
            metin.Text = Metin(null);
        }

        private void Guncelle()
        {
            if (sahne.Img == null) { metin.Text = Metin(null); return; }
            object[] y = Yonler[cb.SelectedIndex];
            bool yatay = (bool)y[1], sonda = (bool)y[2];
            double k = (int)y[3] * (double)nudB.Value / 100.0;
            double G = sahne.Img.Width, Y = sahne.Img.Height;
            double yref = sonda ? Y : 0, xref = sonda ? G : 0;

            // Formül: yatay x2 = x1 + k (y1 - yref);  dikey y2 = y1 + k (x1 - xref)
            Matrix m = yatay ? new Matrix(1, 0, (float)k, 1, (float)(-k * yref), 0)
                             : new Matrix(1, (float)k, 0, 1, 0, (float)(-k * xref));
            m.Translate((sahne.Width - sahne.Img.Width) / 2f, (sahne.Height - sahne.Img.Height) / 2f, MatrixOrder.Append);
            sahne.M = m;
            sahne.Invalidate();
            metin.Text = Metin(new double[] { G, Y, k, yref, xref, yatay ? 1 : 0 });
        }

        private static string Metin(double[] p)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ÇIKARILIŞ");
            sb.AppendLine("Slayttaki eğme formülleri resmin sol üst köşesi (0,0) sabit kabul edilerek yazılmıştır. Kayma, noktanın SABİT KENARA olan uzaklığıyla orantılıdır:");
            sb.AppendLine("   yatay eğme :  x2 = x1 + k·(y1 - y_sabit),   y2 = y1");
            sb.AppendLine("   dikey eğme :  y2 = y1 + k·(x1 - x_sabit),   x2 = x1");
            sb.AppendLine("Üst/sol kenar sabitse y_sabit = 0 ya da x_sabit = 0 olduğundan slayttaki kısa formüller çıkar. Alt kenar (y = Y) ya da sağ kenar (x = G) sabitse çıkarılmayan yönler elde edilir:");
            sb.AppendLine("   alt kenar sabit :  x2 = x1 ± b·(y1 - Y)  →  matris [[1, ±b],[0,1]], öteleme (∓bY, 0)");
            sb.AppendLine("   sağ kenar sabit :  y2 = y1 ± b·(x1 - G)  →  matris [[1,0],[±b,1]], öteleme (0, ∓bG)");
            sb.AppendLine("Dört yeni yön (üst sağa/sola, sol yukarı/aşağı) soldaki listeden seçilebilir.");
            sb.AppendLine();
            if (p == null) { sb.AppendLine("Resim yükleyince seçili yön için köşelerin sayısal kontrolü burada görünür."); return sb.ToString(); }

            double G = p[0], Y = p[1], k = p[2], yref = p[3], xref = p[4];
            bool yatay = p[5] > 0;
            sb.AppendLine(string.Format("DOĞRULAMA (G = {0:0}, Y = {1:0}, kayma katsayısı k = {2:0.00})", G, Y, k));
            double[,] c = { { 0, 0 }, { G, 0 }, { G, Y }, { 0, Y } };
            string[] ad = { "sol üst ", "sağ üst ", "sağ alt ", "sol alt  " };
            for (int i = 0; i < 4; i++)
            {
                double x1 = c[i, 0], y1 = c[i, 1];
                double x2 = yatay ? x1 + k * (y1 - yref) : x1;
                double y2 = yatay ? y1 : y1 + k * (x1 - xref);
                sb.AppendLine(string.Format("  {0}: ({1,5:0}, {2,5:0}) → ({3,7:0.0}, {4,7:0.0})   {5}", ad[i], x1, y1, x2, y2,
                    (Math.Abs(x2 - x1) < 1e-9 && Math.Abs(y2 - y1) < 1e-9) ? "← SABİT kenar, kımıldamadı" : ""));
            }
            sb.AppendLine();
            sb.AppendLine("Sabit kenardaki köşeler yerinde kalıyor, karşı kenardaki köşeler k·(kenarlar arası uzaklık) kadar kayıyor: formül doğru.");
            return sb.ToString();
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 12 (a ve b TEK SAYFADA) ═════════════════════════
    public class Hafta03_Odev12 : UserControl
    {
        private readonly Panel icerik = new Panel { Dock = DockStyle.Fill };
        private readonly Button btnA = new Button { Text = "12-a) Geometrik dönüşüm + alias düzeltme", Size = new Size(340, 38), Margin = new Padding(8, 6, 6, 6) };
        private readonly Button btnB = new Button { Text = "12-b) Köşeden yana/aşağı kaydırarak döndürme", Size = new Size(380, 38), Margin = new Padding(0, 6, 6, 6) };

        public Hafta03_Odev12()
        {
            BackColor = Theme.Bg;
            FlowLayoutPanel ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, BackColor = Theme.Bg };
            Theme.StylePrimary(btnA); Theme.StylePrimary(btnB);
            btnA.Click += (s, e) => Goster(0);
            btnB.Click += (s, e) => Goster(1);
            ust.Controls.Add(btnA); ust.Controls.Add(btnB);
            Controls.Add(icerik);   // Fill önce
            Controls.Add(ust);      // Top sonra
            Goster(0);
        }

        private void Goster(int k)
        {
            btnA.Enabled = k != 0; btnB.Enabled = k != 1;
            while (icerik.Controls.Count > 0)
            {
                Control c = icerik.Controls[0];
                icerik.Controls.RemoveAt(0);
                c.Dispose();
            }
            UserControl u = k == 0 ? (UserControl)new Hafta03_Odev12a() : new Hafta03_Odev12b();
            u.Dock = DockStyle.Fill;
            icerik.Controls.Add(u);
        }
    }

    // ═════════════════════════ HAFTA 3 - ÖDEV 13 (KIRPMA, MOUSE TAKİP EDEN ÇİZGİYLE) ═════════════════════════
    public class Hafta03_Odev13 : Hafta03_Odev05
    {
    }

    // Hafta 3 slaytlarındaki iki "Araştırma" sorusu:
    //   Araştırma 1: Kaydırma (shear) işlemi ile döndürme işlemi arasındaki bağlantı nasıl bulunur?
    //   Araştırma 2: Alias düzeltme (kaydırma yöntemi) yapıldığı halde 30 derecede neden hâlâ boşluklar çıkıyor?
    public static class ArastirmaYardim
    {
        public static byte[] Ornek(out int w, out int h)
        {
            w = 150; h = 110;
            Bitmap b = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(255, 245, 200), Color.FromArgb(120, 190, 255), 35f)) g.FillRectangle(lg, 0, 0, w, h);
                g.FillEllipse(Brushes.Crimson, 98, 8, 40, 40);
                g.FillRectangle(Brushes.SeaGreen, 10, 70, 60, 30);
                using (Pen p = new Pen(Color.Black, 6)) { g.DrawRectangle(p, 3, 3, w - 7, h - 7); }
                using (Font f = new Font("Arial", 54f, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString("F", f, Brushes.Black, 22, 6);
                using (Pen p = new Pen(Color.Black, 3)) g.DrawLine(p, 14, 62, 136, 62);
            }
            byte[] r = ImageTools.GetBytes(b, out w, out h);
            b.Dispose();
            return r;
        }

        public static byte[] Kanvas(byte[] src, int sw, int sh, int S, byte bg)
        {
            byte[] k = new byte[S * S * 4];
            for (int i = 0; i < k.Length; i += 4) { k[i] = bg; k[i + 1] = bg; k[i + 2] = bg; k[i + 3] = 255; }
            int ox = (S - sw) / 2, oy = (S - sh) / 2;
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                {
                    int a = (y * sw + x) * 4, d = ((y + oy) * S + x + ox) * 4;
                    k[d] = src[a]; k[d + 1] = src[a + 1]; k[d + 2] = src[a + 2]; k[d + 3] = 255;
                }
            return k;
        }
    }

    // ═════════════════════════ HAFTA 3 - ARAŞTIRMA 1 (KAYDIRMA ↔ DÖNDÜRME BAĞLANTISI) ═════════════════════════
    public class Hafta03_Arastirma01 : Hafta05Taban
    {
        private byte[] src; private int sw, sh;
        private readonly PixelBox[] pb = new PixelBox[5];
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudAci;
        private const byte BG = 170;

        public Hafta03_Arastirma01()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 130);
            AddLabel("Açı θ (−90…90):", 130);
            nudAci = AddNumeric(-90, 90, 30, 70);
            nudAci.ValueChanged += (s, e) => Hesapla();
            AddButton("Örnek Resim", (s, e) => { src = ArastirmaYardim.Ornek(out sw, out sh); Hesapla(); }, 130);

            string[] bas = { "1) Normal resim", "2) Sağa kaydırma", "3) Aşağı kaydırma", "4) Tekrar sağa kaydırma", "Doğrudan döndürme (karşılaştırma)" };
            TableLayoutPanel ust = Izgara(5, 1);
            for (int i = 0; i < 5; i++) { pb[i] = new PixelBox(); ust.Controls.Add(Kart(bas[i], pb[i], null), i, 0); }
            TableLayoutPanel t = Izgara(1, 2, 52f, 48f);
            t.Controls.Add(ust, 0, 0);
            t.Controls.Add(Kart("Bağlantının çıkarılışı (sayılarla)", metin, null), 0, 1);
            Build(t);
            src = ArastirmaYardim.Ornek(out sw, out sh);
            Hesapla();
        }

        private void ResimYukle()
        {
            byte[] b; int w, h;
            Bitmap bm = Sec(110, out b, out w, out h);
            if (bm == null) return;
            src = b; sw = w; sh = h; Hesapla();
        }

        private static byte[] Yatay(byte[] s, int S, double a)       // x2 = x1 − a·(y1−y0)   (ters eşleme: x1 = x2 + a·(y−y0))
        {
            byte[] r = new byte[s.Length]; int c = S / 2;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int sx = (int)Math.Round(x + a * (y - c)); int d = (y * S + x) * 4;
                    if (sx >= 0 && sx < S) { int q = (y * S + sx) * 4; r[d] = s[q]; r[d + 1] = s[q + 1]; r[d + 2] = s[q + 2]; r[d + 3] = 255; }
                    else { r[d] = BG; r[d + 1] = BG; r[d + 2] = BG; r[d + 3] = 255; }
                }
            return r;
        }

        private static byte[] Dikey(byte[] s, int S, double sn)       // y2 = y1 + sinθ·(x1−x0)   (ters eşleme: y1 = y2 − sinθ·(x−x0))
        {
            byte[] r = new byte[s.Length]; int c = S / 2;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int sy = (int)Math.Round(y - sn * (x - c)); int d = (y * S + x) * 4;
                    if (sy >= 0 && sy < S) { int q = (sy * S + x) * 4; r[d] = s[q]; r[d + 1] = s[q + 1]; r[d + 2] = s[q + 2]; r[d + 3] = 255; }
                    else { r[d] = BG; r[d + 1] = BG; r[d + 2] = BG; r[d + 3] = 255; }
                }
            return r;
        }

        private static byte[] Dondur(byte[] s, int S, double th)
        {
            byte[] r = new byte[s.Length]; int c = S / 2; double cs = Math.Cos(th), sn = Math.Sin(th);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    double dx = x - c, dy = y - c;
                    int sx = (int)Math.Round(dx * cs + dy * sn + c), sy = (int)Math.Round(-dx * sn + dy * cs + c); int d = (y * S + x) * 4;
                    if (sx >= 0 && sx < S && sy >= 0 && sy < S) { int q = (sy * S + sx) * 4; r[d] = s[q]; r[d + 1] = s[q + 1]; r[d + 2] = s[q + 2]; r[d + 3] = 255; }
                    else { r[d] = BG; r[d + 1] = BG; r[d + 2] = BG; r[d + 3] = 255; }
                }
            return r;
        }

        private void Hesapla()
        {
            if (src == null) return;
            double deg = (double)nudAci.Value, th = deg * Math.PI / 180, a = Math.Tan(th / 2), s = Math.Sin(th);
            int S = Math.Max(sw, sh) * 2 + 8;
            byte[] k0 = ArastirmaYardim.Kanvas(src, sw, sh, S, BG);
            byte[] k1 = Yatay(k0, S, a), k2 = Dikey(k1, S, s), k3 = Yatay(k2, S, a), dr = Dondur(k0, S, th);
            byte[][] hepsi = { k0, k1, k2, k3, dr };
            for (int i = 0; i < 5; i++) SetImage(pb[i], ImageTools.FromBytes(hepsi[i], S, S));

            // 3 kaymanın matris çarpımı
            double[,] A = { { 1, -a }, { 0, 1 } }, B = { { 1, 0 }, { s, 1 } };
            double[,] BA = Carp(B, A), ABA = Carp(A, BA);
            double[,] R = { { Math.Cos(th), -Math.Sin(th) }, { Math.Sin(th), Math.Cos(th) } };
            double hata = 0; for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) hata = Math.Max(hata, Math.Abs(ABA[i, j] - R[i, j]));
            long fark = 0, say = 0;
            for (int i = 0; i < k3.Length; i += 4) { fark += Math.Abs(k3[i] - dr[i]) + Math.Abs(k3[i + 1] - dr[i + 1]) + Math.Abs(k3[i + 2] - dr[i + 2]); say += 3; }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("SORU: Kaydırma (shear) ile döndürme arasındaki bağlantı nasıl bulunur?");
            sb.AppendLine();
            sb.AppendLine("1) DÖNDÜRME MATRİSİ (θ kadar):   R = [ cosθ  −sinθ ; sinθ  cosθ ]");
            sb.AppendLine("2) SLAYTTAKİ ÜÇ KAYDIRMA:");
            sb.AppendLine("     A = [ 1  −a ; 0  1 ]   → yatay kaydırma  (x2 = x1 − a·(y1−y0)),  a = tan(θ/2)");
            sb.AppendLine("     B = [ 1  0 ; s  1 ]    → dikey kaydırma  (y2 = y1 + s·(x1−x0)),  s = sinθ");
            sb.AppendLine("   Sırayla: sağa kaydır (A), aşağı kaydır (B), tekrar sağa kaydır (A):   M = A · B · A");
            sb.AppendLine();
            sb.AppendLine("3) ÇARPIMI HESAPLAYALIM:");
            sb.AppendLine("     B·A   = [ 1  −a ; s  1 − a·s ]");
            sb.AppendLine("     A·B·A = [ 1 − a·s    −2a + a²·s ;  s    1 − a·s ]");
            sb.AppendLine("4) a = tan(θ/2) ve sinθ = 2a / (1 + a²) özdeşliklerini koyalım:");
            sb.AppendLine("     1 − a·s     = 1 − 2a²/(1+a²) = (1 − a²)/(1 + a²) = cosθ      ✔");
            sb.AppendLine("     −2a + a²·s  = −2a + 2a³/(1+a²) = −2a/(1 + a²)   = −sinθ      ✔");
            sb.AppendLine("     alt satır:   s = sinθ ,  1 − a·s = cosθ                      ✔");
            sb.AppendLine("   Yani   A·B·A = [ cosθ  −sinθ ; sinθ  cosθ ] = R :  üç kaydırmanın bileşkesi TAM θ kadar döndürmedir.");
            sb.AppendLine();
            sb.AppendLine(string.Format("5) BU AÇI İÇİN SAYISAL DOĞRULAMA (θ = {0}°):  a = tan(θ/2) = {1:0.0000},  s = sinθ = {2:0.0000}", deg, a, s));
            sb.AppendLine(string.Format("     A·B·A = [ {0,8:0.0000} {1,8:0.0000} ; {2,8:0.0000} {3,8:0.0000} ]", ABA[0, 0], ABA[0, 1], ABA[1, 0], ABA[1, 1]));
            sb.AppendLine(string.Format("     R     = [ {0,8:0.0000} {1,8:0.0000} ; {2,8:0.0000} {3,8:0.0000} ]      en büyük fark = {4:0.0E+0}", R[0, 0], R[0, 1], R[1, 0], R[1, 1], hata));
            sb.AppendLine(string.Format("     Resimde: 4. kutu (3 kaydırma) ile 5. kutu (doğrudan döndürme) arasında ortalama piksel farkı = {0:0.00} / 255", (double)fark / Math.Max(1, say)));
            sb.AppendLine();
            sb.AppendLine("6) NEDEN BU YOL KULLANILIR?  Her kaydırma, bir satırı (ya da sütunu) olduğu gibi, tek parça kaydırır; pikseller birbirinin üstüne binmez ve arada boşluk bırakmaz.");
            sb.AppendLine("   Döndürme ise tek adımda yapılırsa koordinatlar yuvarlanınca boşluklar oluşur (bkz. Araştırma 2). Orijin (x0, y0) resmin merkezidir: önce (x−x0, y−y0) alınır, sonra x0, y0 geri eklenir.");
            sb.AppendLine("   Not: tan(θ/2), θ = ±180° için tanımsızdır; bu yüzden açı −90…90 arası alındı (diğer açılar önce 90°'lik döndürmelerle elde edilebilir).");
            metin.Text = sb.ToString();
            Info.Text = string.Format("θ = {0}°: üç kaydırma sırayla uygulandı (2, 3, 4. kutular); 4. kutu doğrudan döndürmeyle (5. kutu) aynıdır.", deg);
        }

        private static double[,] Carp(double[,] x, double[,] y)
        {
            double[,] r = new double[2, 2];
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) r[i, j] = x[i, 0] * y[0, j] + x[i, 1] * y[1, j];
            return r;
        }
    }

    // ═════════════════════════ HAFTA 3 - ARAŞTIRMA 2 (ALIAS DÜZELTME YAPILSA DA 30°'DE NEDEN BOŞLUK ÇIKAR?) ═════════════════════════
    public class Hafta03_Arastirma02 : Hafta05Taban
    {
        private static readonly string[] Modlar =
        {
            "Convert.ToInt16 (slayttaki: .5 → çift sayıya)",
            "Math.Floor(x + 0.5) (.5 hep yukarı)",
            "Kesme (int) (ondalığı at)",
            "Ters eşleme (hedeften kaynağa)"
        };
        private byte[] src; private int sw, sh;
        private readonly PixelBox picOrj = new PixelBox(), picSon = new PixelBox(), picZoom = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudAci; private readonly ComboBox cbMod;
        private const byte BG = 170;

        public Hafta03_Arastirma02()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 130);
            AddButton("Örnek Resim", (s, e) => { src = ArastirmaYardim.Ornek(out sw, out sh); Hesapla(); }, 130);
            AddLabel("Açı θ:", 55);
            nudAci = AddNumeric(-89, 89, 30, 70);
            nudAci.ValueChanged += (s, e) => Hesapla();
            AddLabel("Yuvarlama:", 85);
            cbMod = AddCombo2(Modlar, 0, 330);
            cbMod.SelectedIndexChanged += (s, e) => Hesapla();

            TableLayoutPanel ust = Izgara(3, 1, 25f, 40f, 35f);
            ust.Controls.Add(Kart("Orijinal", picOrj, null), 0, 0);
            ust.Controls.Add(Kart("Sonuç (magenta = boşluk)", picSon, null), 1, 0);
            ust.Controls.Add(Kart("Merkezden 8× büyütülmüş kesit", picZoom, null), 2, 0);
            TableLayoutPanel t = Izgara(1, 2, 55f, 45f);
            t.Controls.Add(ust, 0, 0);
            t.Controls.Add(Kart("Neden boşluk çıkıyor?", metin, null), 0, 1);
            Build(t);
            src = ArastirmaYardim.Ornek(out sw, out sh);
            Hesapla();
        }

        private void ResimYukle()
        {
            byte[] b; int w, h;
            Bitmap bm = Sec(150, out b, out w, out h);
            if (bm == null) return;
            src = b; sw = w; sh = h; Hesapla();
        }

        private static double R(double v, int mod)
        {
            if (mod == 0) return Math.Round(v, MidpointRounding.ToEven);
            if (mod == 1) return Math.Floor(v + 0.5);
            return Math.Truncate(v);
        }

        /// <summary>Slayttaki gibi: her KAYNAK pikseli üç kaymayla (sağa, aşağı, sağa) taşır. hit[] her hedef pikselin kaç kez yazıldığını sayar.</summary>
        private static int[] Ileri(byte[] s, int w, int h, double deg, int mod, int S, byte[] cikis)
        {
            double th = deg * Math.PI / 180, a = Math.Tan(th / 2), sn = Math.Sin(th);
            int[] hit = new int[S * S]; int ox = (S - w) / 2, oy = (S - h) / 2; double x0 = S / 2, y0 = S / 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double x1 = x + ox, y1 = y + oy;
                    double x2 = R((x1 - x0) - a * (y1 - y0) + x0, mod);
                    double y2 = R(sn * (x2 - x0) + (y1 - y0) + y0, mod);
                    x2 = R((x2 - x0) - a * (y2 - y0) + x0, mod);
                    int X = (int)x2, Y = (int)y2;
                    if (X < 0 || X >= S || Y < 0 || Y >= S) continue;
                    hit[Y * S + X]++;
                    if (cikis != null) { int q = (y * w + x) * 4, d = (Y * S + X) * 4; cikis[d] = s[q]; cikis[d + 1] = s[q + 1]; cikis[d + 2] = s[q + 2]; cikis[d + 3] = 255; }
                }
            return hit;
        }

        private static int Bosluk(int[] hit, int S, bool[] isaret)
        {
            int n = 0;
            for (int y = 1; y < S - 1; y++)
                for (int x = 1; x < S - 1; x++)
                    if (hit[y * S + x] == 0 && hit[y * S + x - 1] > 0 && hit[y * S + x + 1] > 0 && hit[(y - 1) * S + x] > 0 && hit[(y + 1) * S + x] > 0)
                    { n++; if (isaret != null) isaret[y * S + x] = true; }
            return n;
        }

        private void Hesapla()
        {
            if (src == null) return;
            double deg = (double)nudAci.Value; int mod = cbMod.SelectedIndex;
            int S = (int)Math.Ceiling(Math.Sqrt(sw * sw + sh * sh)) + 6; if (S % 2 == 1) S++;
            SetImage(picOrj, ImageTools.FromBytes(src, sw, sh));
            byte[] k = new byte[S * S * 4]; for (int i = 0; i < k.Length; i += 4) { k[i] = BG; k[i + 1] = BG; k[i + 2] = BG; k[i + 3] = 255; }
            int bos, dolu = 0, cakisma = 0;
            if (mod == 3)
            {
                double th = deg * Math.PI / 180, cs = Math.Cos(th), sn = Math.Sin(th); double c = S / 2; int ox = (S - sw) / 2, oy = (S - sh) / 2;
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        double dx = x - c, dy = y - c;
                        int px = (int)Math.Round(dx * cs + dy * sn + c) - ox, py = (int)Math.Round(-dx * sn + dy * cs + c) - oy;
                        if (px >= 0 && px < sw && py >= 0 && py < sh) { int q = (py * sw + px) * 4, d = (y * S + x) * 4; k[d] = src[q]; k[d + 1] = src[q + 1]; k[d + 2] = src[q + 2]; dolu++; }
                    }
                bos = 0;
            }
            else
            {
                int[] hit = Ileri(src, sw, sh, deg, mod, S, k);
                bool[] isr = new bool[S * S]; bos = Bosluk(hit, S, isr);
                foreach (int v in hit) { if (v > 0) dolu++; if (v > 1) cakisma += v - 1; }
                for (int i = 0; i < isr.Length; i++) if (isr[i]) { k[i * 4] = 255; k[i * 4 + 1] = 0; k[i * 4 + 2] = 255; }
            }
            SetImage(picSon, ImageTools.FromBytes(k, S, S));
            // 8x büyütülmüş merkez kesiti
            int zw = 48, zh = 36, cx = S / 2 - zw / 2, cy = S / 2 - zh / 2, z = 8;
            byte[] zb = new byte[zw * z * zh * z * 4];
            for (int y = 0; y < zh * z; y++)
                for (int x = 0; x < zw * z; x++)
                {
                    int q = ((cy + y / z) * S + cx + x / z) * 4, d = (y * zw * z + x) * 4;
                    zb[d] = k[q]; zb[d + 1] = k[q + 1]; zb[d + 2] = k[q + 2]; zb[d + 3] = 255;
                }
            SetImage(picZoom, ImageTools.FromBytes(zb, zw * z, zh * z));

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("θ = {0}°,  yuvarlama: {1}", deg, Modlar[mod]));
            if (mod == 3) sb.AppendLine("Ters eşleme: her HEDEF piksel için kaynak konum hesaplanıp okunur; hiçbir hedef boş kalamaz → boşluk = 0.");
            else sb.AppendLine(string.Format("Kaynak {0} piksel → sonuçta {1} farklı piksel dolu, {2} piksel bir başkasının üstüne yazıldı (çakışma), {3} BOŞLUK (magenta).", sw * sh, dolu, cakisma, bos));
            sb.AppendLine();
            sb.AppendLine("BAŞKA AÇILARDA BOŞLUK SAYISI (bu resimle, ileri eşleme):");
            sb.AppendLine("   açı     Convert.ToInt16    Floor(x+0.5)     Kesme (int)");
            int[] acilar = { 10, 15, 20, 30, 45, 60 };
            foreach (int ac in acilar)
            {
                int[] sonuc = new int[3];
                for (int m = 0; m < 3; m++) sonuc[m] = Bosluk(Ileri(src, sw, sh, ac, m, S, null), S, null);
                sb.AppendLine(string.Format("   {0,3}°   {1,12}    {2,12}    {3,12}", ac, sonuc[0], sonuc[1], sonuc[2]));
            }
            sb.AppendLine();
            sb.AppendLine("NEDEN?");
            sb.AppendLine("1) Piksel konumları tamsayı olmak zorundadır, bu yüzden slayttaki kodda her kaydırmadan sonra Convert.ToInt16 ile yuvarlanır. Kaydırma tüm satırı/sütunu AYNI tamsayı kadar taşırsa (15°, 45° gibi) yuvarlama zarar vermez: pikseller bire bir yerine oturur, boşluk 0'dır.");
            sb.AppendLine(string.Format("2) 30°'de sin30° = {0:0.0000} yani 0,5. İkinci adımdaki y2 = sinθ·(x−x0) + (y−y0) + y0 değeri her tek sütunda yaklaşık x,5 biçiminde olur (tam yarım).", Math.Sin(30 * Math.PI / 180)));
            sb.AppendLine("3) Convert.ToInt16 yarımı en yakın ÇİFT sayıya yuvarlar (0,5→0   1,5→2   2,5→2   3,5→4). Toplam y'yi de içerdiği için sonuç y'nin tek/çift olmasına göre değişir: aynı sütundaki komşu pikseller bazen 0, bazen +1 kayar.");
            sb.AppendLine("4) Böylece iki piksel aynı hedef hücreye düşer (çakışma, biri diğerini siler), yanındaki hücreye ise hiçbir piksel düşmez → BOŞLUK. Resimde noktalı/ızgara gibi desen olarak görünür. Diğer açılarda kesirli kısım tam .5 olmadığı için bu olmaz.");
            sb.AppendLine("5) Çözüm: kaydırmalar için yuvarlamayı tutarlı yapmak (Floor(x+0.5): boşluk çok azalır) ya da hiç ileri eşleme kullanmamak: hedef pikselden kaynağa ters eşleme (4. seçenek) boşluğu tamamen yok eder. Bu yüzden slayt \"ondalık sayıların tam sayıya çevrilmesi bu derecede hataya neden olmaktadır\" der.");
            metin.Text = sb.ToString();
            Info.Text = mod == 3 ? "Ters eşleme: boşluk yok." : string.Format("{0}° için {1} boşluk piksel bulundu.", deg, bos);
        }
    }
}
