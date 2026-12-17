#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ GAUSS-JORDAN VE PERSPEKTİF (HOMOGRAFİ) ═════════════════════════
    public static class Lineer
    {
        public static string Yaz(double[,] a, int n, int m)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                sb.Append("   [");
                for (int j = 0; j < m; j++)
                {
                    if (j == n && m > n) sb.Append(" |");
                    sb.AppendFormat("{0,9:0.####}", Math.Abs(a[i, j]) < 1e-12 ? 0.0 : a[i, j]);
                }
                sb.AppendLine(" ]");
            }
            return sb.ToString();
        }

        /// <summary>Gauss-Jordan indirgemesi: n x m genişletilmiş matrisin ilk n sütununu birim matrise çevirir (kısmi pivotlamalı).</summary>
        public static double[,] GaussJordan(double[,] giris, int n, int m, StringBuilder log, bool ayrintili)
        {
            double[,] a = (double[,])giris.Clone();
            for (int c = 0; c < n; c++)
            {
                int p = c; double en = Math.Abs(a[c, c]);
                for (int r = c + 1; r < n; r++) if (Math.Abs(a[r, c]) > en) { en = Math.Abs(a[r, c]); p = r; }
                if (en < 1e-12) throw new InvalidOperationException("Matris tekil (determinant = 0), çözüm yok.");
                if (p != c)
                {
                    for (int j = 0; j < m; j++) { double t = a[c, j]; a[c, j] = a[p, j]; a[p, j] = t; }
                    if (log != null) log.AppendLine(string.Format("  Adım {0}: pivot en büyük mutlak değerli satırda → S{1} ↔ S{2} yer değiştirdi", c + 1, p + 1, c + 1));
                }
                else if (log != null) log.AppendLine(string.Format("  Adım {0}: pivot a[{0},{0}] = {1:0.####}", c + 1, a[c, c]));

                double d = a[c, c];
                for (int j = 0; j < m; j++) a[c, j] /= d;                   // pivot satırını pivota böl → pivot = 1
                for (int r = 0; r < n; r++)                                   // pivot sütununu TÜM diğer satırlarda (alt VE üst) sıfırla
                {
                    if (r == c) continue;
                    double f = a[r, c];
                    if (Math.Abs(f) < 1e-15) continue;
                    for (int j = 0; j < m; j++) a[r, j] -= f * a[c, j];
                }
                if (log != null && ayrintili) log.Append(Yaz(a, n, m));
            }
            return a;
        }

        public static double[] Coz(double[,] A, double[] b, StringBuilder log = null, bool ayrintili = false)
        {
            int n = b.Length;
            double[,] g = new double[n, n + 1];
            for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) g[i, j] = A[i, j]; g[i, n] = b[i]; }
            if (log != null && ayrintili) { log.AppendLine("Genişletilmiş matris [A | b]:"); log.Append(Yaz(g, n, n + 1)); }
            double[,] r = GaussJordan(g, n, n + 1, log, ayrintili);
            double[] x = new double[n];
            for (int i = 0; i < n; i++) x[i] = r[i, n];
            return x;
        }

        public static double[,] Ters(double[,] A, int n, StringBuilder log = null, bool ayrintili = false)
        {
            double[,] g = new double[n, 2 * n];
            for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) g[i, j] = A[i, j]; g[i, n + i] = 1; }
            if (log != null && ayrintili) { log.AppendLine("[A | I]:"); log.Append(Yaz(g, n, 2 * n)); }
            double[,] r = GaussJordan(g, n, 2 * n, log, ayrintili);
            double[,] t = new double[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) t[i, j] = r[i, n + j];
            return t;
        }

        public static double[,] Carp(double[,] a, double[,] b)
        {
            int n = a.GetLength(0), m = b.GetLength(1), k = a.GetLength(1);
            double[,] c = new double[n, m];
            for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) { double s = 0; for (int t = 0; t < k; t++) s += a[i, t] * b[t, j]; c[i, j] = s; }
            return c;
        }
    }

    public static class Persp
    {
        /// <summary>s[i] noktalarını d[i] noktalarına götüren 3x3 homografi matrisi (h33 = 1): 8 bilinmeyen, 8x8 sistem.</summary>
        public static double[] H(Point[] s, Point[] d, StringBuilder log = null, bool ayrintili = false)
        {
            double[,] A = new double[8, 8]; double[] b = new double[8];
            for (int i = 0; i < 4; i++)
            {
                double x = s[i].X, y = s[i].Y, u = d[i].X, v = d[i].Y;
                int r = 2 * i;
                A[r, 0] = x; A[r, 1] = y; A[r, 2] = 1; A[r, 6] = -u * x; A[r, 7] = -u * y; b[r] = u;
                A[r + 1, 3] = x; A[r + 1, 4] = y; A[r + 1, 5] = 1; A[r + 1, 6] = -v * x; A[r + 1, 7] = -v * y; b[r + 1] = v;
            }
            double[] h = Lineer.Coz(A, b, log, ayrintili);
            double[] r9 = new double[9];
            Array.Copy(h, r9, 8); r9[8] = 1;
            return r9;
        }

        public static void Uygula(double[] h, double x, double y, out double u, out double v)
        {
            double w = h[6] * x + h[7] * y + h[8];
            u = (h[0] * x + h[1] * y + h[2]) / w;
            v = (h[3] * x + h[4] * y + h[5]) / w;
        }

        public static string Yaz(double[] h)
        {
            return string.Format("   [{0,10:0.#####} {1,10:0.#####} {2,10:0.#####}]\n   [{3,10:0.#####} {4,10:0.#####} {5,10:0.#####}]\n   [{6,10:0.#####} {7,10:0.#####} {8,10:0.#####}]\n",
                h[0], h[1], h[2], h[3], h[4], h[5], h[6], h[7], h[8]);
        }
    }

    // ═════════════════════════ HAFTA 4 - ÖDEV 1 (PERSPEKTİF ALANINI MOUSE İLE SEÇME) ═════════════════════════
    public class Hafta04_Odev01 : Hafta03Taban
    {
        private readonly PixelBox picKaynak = new PixelBox(), picHedef = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly List<Point> sp = new List<Point>();      // 1, 2, 3, 4
        private readonly List<Point> dp = new List<Point>();      // a, b, c, d
        private Label capHedef;
        private byte[] src, cikti;
        private bool[] dolu, ic;
        private int sw, sh;
        private static readonly string[] SAd = { "1", "2", "3", "4" };
        private static readonly string[] DAd = { "a", "b", "c", "d" };

        public Hafta04_Odev01()
        {
            AddButton("Resim Yükle", (s, e) => ResimSec(), 120);
            AddButton("Hedefi Otomatik Öner", (s, e) => Oner(), 190);
            AddButton("Noktaları Sıfırla", (s, e) => Sifirla(), 160);
            AddButton("1) İleri Eşleme", (s, e) => Ileri(), 140);
            AddButton("2) Boşlukları Doldur", (s, e) => Doldur(), 180);
            AddButton("3) Ters Eşleme + Bilinear", (s, e) => Ters(), 210);

            // 8 nokta da mouse ile RESİM ÜZERİNDE seçilir: önce 1-4, sonra a-d (a-d hedef tuvalde de, resmin üzerinde de tıklanabilir)
            picKaynak.MouseDown += (s, e) => Tikla(picKaynak, e);
            picHedef.MouseDown += (s, e) => Tikla(picHedef, e);
            picKaynak.Paint += (s, e) => { Boya(e.Graphics, picKaynak, sp, SAd, Color.Red); Boya(e.Graphics, picKaynak, dp, DAd, Color.Blue); };
            picHedef.Paint += (s, e) => { Boya(e.Graphics, picHedef, dp, DAd, Color.Blue); };
            picKaynak.Cursor = Cursors.Cross; picHedef.Cursor = Cursors.Cross;

            metin.Text = Aciklama();
            TableLayoutPanel t = Izgara(2, 2, 66f, 34f);
            t.Controls.Add(Kart("Kaynak resim: önce 1, 2, 3, 4 (sol üst → sağ üst → sağ alt → sol alt), sonra a, b, c, d noktalarını tıklayın", picKaynak, null), 0, 0);
            t.Controls.Add(Kart("Hedef tuval (a, b, c, d buraya da tıklanabilir)", picHedef, null, out capHedef), 1, 0);
            Panel mk = Kart("Perspektif düzeltme: formüller, matris ve alias çözümü", metin, null);
            t.Controls.Add(mk, 0, 1);
            t.SetColumnSpan(mk, 2);
            Build(t);
            Info.Text = "Resim yükleyin. Resim üzerinde önce 1-4 noktalarını, sonra a-d noktalarını tıklayın (toplam 8 nokta).";
        }

        private void ResimSec()
        {
            Bitmap b = Kanal.Yukle(700);
            if (b == null) return;
            src = ImageTools.GetBytes(b, out sw, out sh);
            SetImage(picKaynak, b);
            Sifirla();
        }

        private Bitmap Tuval()
        {
            byte[] o = new byte[sw * sh * 4];
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                {
                    int i = (y * sw + x) * 4;
                    byte v = (byte)((x % 50 == 0 || y % 50 == 0) ? 215 : 238);
                    o[i] = o[i + 1] = o[i + 2] = v; o[i + 3] = 255;
                }
            return ImageTools.FromBytes(o, sw, sh);
        }

        private void Sifirla()
        {
            sp.Clear(); dp.Clear(); cikti = null; dolu = null;
            if (src != null) SetImage(picHedef, Tuval());
            capHedef.Text = "Hedef tuval (a, b, c, d buraya da tıklanabilir)";
            picKaynak.Invalidate(); picHedef.Invalidate();
            if (src != null) Info.Text = string.Format("Resim {0} x {1}. Kaynakta 1. noktayı (sol üst köşe) tıklayın.", sw, sh);
        }

        private void Tikla(PixelBox pb, MouseEventArgs e)
        {
            if (src == null || e.Button != MouseButtons.Left) return;
            int x, y;
            if (!pb.TryGetImagePoint(e.Location, out x, out y)) return;

            if (sp.Count < 4)
            {
                if (pb != picKaynak) { Info.Text = "Önce resim üzerinde 1-4 noktalarını tıklayın."; return; }
                sp.Add(new Point(x, y));
                Info.Text = sp.Count < 4 ? string.Format("Nokta {0}/8 seçildi. Sıradaki: {1}", sp.Count, SAd[sp.Count])
                                         : "1-4 tamam (4/8). Şimdi a noktasını tıklayın (resim üzerinde ya da hedef tuvalde).";
            }
            else if (dp.Count < 4)
            {
                dp.Add(new Point(x, y));      // hedef tuval, resimle aynı boyutta: iki yerde de aynı koordinat
                Info.Text = dp.Count < 4 ? string.Format("Nokta {0}/8 seçildi. Sıradaki: {1}", 4 + dp.Count, DAd[dp.Count])
                                         : "8 nokta tamam. Şimdi 1), 2) ya da 3) butonuyla perspektifi düzeltin.";
            }
            else Info.Text = "8 nokta zaten seçili. Yeniden seçmek için \"Noktaları Sıfırla\"ya basın.";
            picKaynak.Invalidate(); picHedef.Invalidate();
        }

        private void Boya(Graphics g, PixelBox pb, List<Point> liste, string[] ad, Color renk)
        {
            if (pb.Image == null || liste.Count == 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PointF[] p = new PointF[liste.Count];
            for (int i = 0; i < p.Length; i++) p[i] = Cizim.ToCtrl(pb, pb.Image, liste[i]);
            if (p.Length >= 2)
                using (Pen pn = new Pen(Color.FromArgb(200, renk), 2f) { DashStyle = DashStyle.Dash })
                {
                    for (int i = 0; i < p.Length - 1; i++) g.DrawLine(pn, p[i], p[i + 1]);
                    if (p.Length == 4) g.DrawLine(pn, p[3], p[0]);
                }
            using (Font f = new Font("Segoe UI", 11f, FontStyle.Bold))
                for (int i = 0; i < p.Length; i++)
                {
                    g.FillEllipse(Brushes.White, p[i].X - 7, p[i].Y - 7, 14, 14);
                    using (Pen pn = new Pen(renk, 2.5f)) g.DrawEllipse(pn, p[i].X - 7, p[i].Y - 7, 14, 14);
                    using (SolidBrush b = new SolidBrush(renk)) g.DrawString(ad[i], f, b, p[i].X + 8, p[i].Y - 24);
                }
        }

        private void Oner()
        {
            if (sp.Count < 4) { MessageBox.Show("Önce kaynakta 1-4 noktalarını seçin."); return; }
            double w = (Dist(sp[0], sp[1]) + Dist(sp[3], sp[2])) / 2, h = (Dist(sp[0], sp[3]) + Dist(sp[1], sp[2])) / 2;
            double k = Math.Min(1.0, Math.Min((sw - 40.0) / w, (sh - 40.0) / h));
            w *= k; h *= k;
            int x0 = (int)((sw - w) / 2), y0 = (int)((sh - h) / 2);
            dp.Clear();
            dp.Add(new Point(x0, y0)); dp.Add(new Point((int)(x0 + w), y0));
            dp.Add(new Point((int)(x0 + w), (int)(y0 + h))); dp.Add(new Point(x0, (int)(y0 + h)));
            picHedef.Invalidate();
            Info.Text = string.Format("Hedef dikdörtgen önerildi ({0:0} x {1:0}). Dilerseniz sıfırlayıp kendiniz tıklayabilirsiniz.", w, h);
        }

        private static double Dist(Point a, Point b) { return Math.Sqrt((a.X - b.X) * (double)(a.X - b.X) + (a.Y - b.Y) * (double)(a.Y - b.Y)); }

        // Dört nokta, verilen sırayla (sol üst → sağ üst → sağ alt → sol alt) dışbükey bir dörtgen oluşturmalı;
        // aksi halde (noktalar aynı doğrunun üstünde, sıra karışık) perspektif matrisi anlamsız / bozuk görüntü üretir.
        private static string DortgenKontrol(List<Point> p, string ad)
        {
            double isaret = 0; double alan = 0;
            for (int i = 0; i < 4; i++)
            {
                Point a0 = p[i], b0 = p[(i + 1) % 4], c0 = p[(i + 2) % 4];
                double cz = (double)(b0.X - a0.X) * (c0.Y - b0.Y) - (double)(b0.Y - a0.Y) * (c0.X - b0.X);
                if (Math.Abs(cz) < 1e-9) return ad + " noktaları bir doğru üzerinde ya da çakışık.";
                if (isaret == 0) isaret = Math.Sign(cz);
                else if (Math.Sign(cz) != isaret) return ad + " noktaları dışbükey bir dörtgen oluşturmuyor (sıra karışık ya da bir nokta içeride kalmış). Sıra: sol üst → sağ üst → sağ alt → sol alt.";
                alan += (double)a0.X * b0.Y - (double)b0.X * a0.Y;
            }
            if (Math.Abs(alan) / 2 < 400) return ad + " noktalarının oluşturduğu dörtgen çok küçük / ince. Noktaları birbirinden uzak seçin.";
            return null;
        }

        private bool Hazir(out double[] h, out double[] hi)
        {
            h = hi = null;
            if (src == null) { MessageBox.Show("Önce bir resim yükleyin."); return false; }
            if (sp.Count < 4 || dp.Count < 4) { MessageBox.Show("Önce 8 noktayı (1-4 ve a-d) mouse ile seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            string hata = DortgenKontrol(sp, "1-2-3-4");
            if (hata == null) hata = DortgenKontrol(dp, "a-b-c-d");
            if (hata != null)
            {
                MessageBox.Show(hata + "\n\nNoktaları \"Noktaları Sıfırla\" ile yeniden seçin.", "Geçersiz nokta seçimi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            try
            {
                h = Persp.H(sp.ToArray(), dp.ToArray());       // kaynak → hedef
                hi = Persp.H(dp.ToArray(), sp.ToArray());      // hedef → kaynak (ters)
            }
            catch (InvalidOperationException)
            {
                MessageBox.Show("Seçilen noktalar geçersiz (üçü aynı doğru üzerinde ya da çakışık). Noktaları yeniden seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private void Goster(string baslik)
        {
            SetImage(picHedef, ImageTools.FromBytes(cikti, sw, sh));
            capHedef.Text = baslik;
            picHedef.Invalidate();
        }

        // 1) İLERİ EŞLEME: her kaynak pikselini H ile hedefe koy → boşluklar (siyah) oluşur
        private void Ileri()
        {
            double[] h, hi;
            if (!Hazir(out h, out hi)) return;
            cikti = new byte[sw * sh * 4]; dolu = new bool[sw * sh]; ic = new bool[sw * sh];
            for (int i = 0; i < cikti.Length; i += 4) { cikti[i] = cikti[i + 1] = cikti[i + 2] = 238; cikti[i + 3] = 255; }

            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                {
                    double u, v; Persp.Uygula(hi, x, y, out u, out v);      // bu hedef pikselin kaynağı resmin içinde mi?
                    ic[y * sw + x] = u >= -0.5 && v >= -0.5 && u < sw - 0.5 && v < sh - 0.5;
                }

            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                {
                    double u, v; Persp.Uygula(h, x, y, out u, out v);
                    int X = (int)Math.Round(u), Y = (int)Math.Round(v);
                    if (X < 0 || Y < 0 || X >= sw || Y >= sh) continue;
                    int si = (y * sw + x) * 4, di = (Y * sw + X) * 4;
                    cikti[di] = src[si]; cikti[di + 1] = src[si + 1]; cikti[di + 2] = src[si + 2];
                    dolu[Y * sw + X] = true;
                }

            int bos = 0, top = 0;
            for (int i = 0; i < ic.Length; i++)
                if (ic[i]) { top++; if (!dolu[i]) { bos++; cikti[i * 4] = cikti[i * 4 + 1] = cikti[i * 4 + 2] = 0; } }
            Goster("İleri eşleme (siyah noktalar = alias boşlukları)");
            metin.Text = Aciklama() + "\n──────────────\nH (kaynak → hedef):\n" + Persp.Yaz(h);
            Info.Text = string.Format("İleri eşleme: resim bölgesinde {0} piksel boş kaldı (%{1:0.0}) → siyah noktalar. Şimdi \"Boşlukları Doldur\".", bos, 100.0 * bos / Math.Max(1, top));
        }

        // 2) BOŞLUKLARI DOLDUR: siyah pikselin çevresindeki dolu piksellerin (3x3 = 9'luk pencere) ortalaması
        private void Doldur()
        {
            if (cikti == null || dolu == null) { MessageBox.Show("Önce \"İleri Eşleme\"yi uygulayın."); return; }
            int tur = 0, say = 0;
            while (tur < 8)
            {
                List<int> yeni = new List<int>(); List<byte[]> renk = new List<byte[]>();
                for (int y = 0; y < sh; y++)
                    for (int x = 0; x < sw; x++)
                    {
                        int p = y * sw + x;
                        if (!ic[p] || dolu[p]) continue;
                        int n = 0, b = 0, g = 0, r = 0;
                        for (int j = -1; j <= 1; j++)
                            for (int i = -1; i <= 1; i++)
                            {
                                int xx = x + i, yy = y + j;
                                if ((i == 0 && j == 0) || xx < 0 || yy < 0 || xx >= sw || yy >= sh || !dolu[yy * sw + xx]) continue;
                                int q = (yy * sw + xx) * 4;
                                b += cikti[q]; g += cikti[q + 1]; r += cikti[q + 2]; n++;
                            }
                        if (n > 0) { yeni.Add(p); renk.Add(new[] { (byte)(b / n), (byte)(g / n), (byte)(r / n) }); }
                    }
                if (yeni.Count == 0) break;
                for (int k = 0; k < yeni.Count; k++)
                {
                    int q = yeni[k] * 4;
                    cikti[q] = renk[k][0]; cikti[q + 1] = renk[k][1]; cikti[q + 2] = renk[k][2];
                    dolu[yeni[k]] = true;
                }
                say += yeni.Count; tur++;
            }
            Goster("Boşluklar komşu ortalamasıyla dolduruldu");
            Info.Text = string.Format("{0} boş piksel, çevresindeki dolu piksellerin ortalamasıyla dolduruldu ({1} tur). Daha iyisi için 3) Ters Eşleme.", say, tur);
        }

        // 3) TERS EŞLEME + BİLİNEAR: her hedef pikselin kaynağı H^-1 ile bulunur, 4 komşudan interpolasyon
        private void Ters()
        {
            double[] h, hi;
            if (!Hazir(out h, out hi)) return;
            cikti = new byte[sw * sh * 4]; dolu = null;
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                {
                    int di = (y * sw + x) * 4;
                    double u, v; Persp.Uygula(hi, x, y, out u, out v);
                    if (u < -0.5 || v < -0.5 || u > sw - 0.5 || v > sh - 0.5)
                    {
                        cikti[di] = cikti[di + 1] = cikti[di + 2] = 238; cikti[di + 3] = 255; continue;
                    }
                    u = Math.Max(0, Math.Min(sw - 1, u)); v = Math.Max(0, Math.Min(sh - 1, v));
                    int x0 = (int)Math.Floor(u), y0 = (int)Math.Floor(v);
                    int x1 = Math.Min(sw - 1, x0 + 1), y1 = Math.Min(sh - 1, y0 + 1);
                    double tx = u - x0, ty = v - y0;
                    for (int c = 0; c < 3; c++)
                    {
                        double a = src[(y0 * sw + x0) * 4 + c], b = src[(y0 * sw + x1) * 4 + c];
                        double cc = src[(y1 * sw + x0) * 4 + c], d = src[(y1 * sw + x1) * 4 + c];
                        double val = (1 - ty) * ((1 - tx) * a + tx * b) + ty * ((1 - tx) * cc + tx * d);
                        cikti[di + c] = (byte)Math.Max(0, Math.Min(255, Math.Round(val)));
                    }
                    cikti[di + 3] = 255;
                }
            Goster("Ters eşleme + bilinear interpolasyon (boşluk yok)");
            metin.Text = Aciklama() + "\n──────────────\nH (kaynak → hedef):\n" + Persp.Yaz(h) + "H⁻¹ (hedef → kaynak, ters eşlemede kullanılan):\n" + Persp.Yaz(hi);
            Info.Text = "Ters eşleme: her hedef piksel için H⁻¹ ile kaynaktaki yeri bulundu, 4 komşudan ağırlıklı ortalama alındı; hiç boşluk oluşmadı.";
        }

        private static string Aciklama()
        {
            return
"PERSPEKTİF DÜZELTME: Kaynaktaki dört nokta (1,2,3,4) hedefteki dört noktaya (a,b,c,d) götürülür. Dönüşüm 3x3 bir homografi matrisidir (h33 = 1):\n" +
"   u = (h11·x + h12·y + h13) / (h31·x + h32·y + 1)\n" +
"   v = (h21·x + h22·y + h23) / (h31·x + h32·y + 1)\n" +
"Her nokta çifti iki denklem verir: h11·x + h12·y + h13 - u·h31·x - u·h32·y = u  ve  h21·x + h22·y + h23 - v·h31·x - v·h32·y = v. 4 nokta = 8 denklem = 8 bilinmeyen → 8x8 doğrusal sistem, GAUSS-JORDAN yöntemiyle çözülür (bkz. Araştırma 2).\n\n" +
"ALİAS: Düz (ileri) eşlemede koordinatlar yuvarlanınca bazı hedef piksellere hiç değer düşmez → siyah noktalar. İstenen çözüm: siyah pikselin çevresindeki 3x3'lük pencereden (9 piksel) dolu olanların ortalamasını almak (2. buton).\n\n" +
"DAHA İYİ YÖNTEM (BÜYÜK HARFLE): İLERİ EŞLEME YERİNE TERS EŞLEME KULLANMAK. HEDEFTEKİ HER PİKSEL İÇİN TERS MATRİS (H⁻¹, HEDEF → KAYNAK NOKTALARIYLA AYNI 8x8 SİSTEM TEKRAR ÇÖZÜLEREK BULUNUR) UYGULANIR; KAYNAKTAKİ KARŞILIĞI TAM SAYI ÇIKMAZSA ÇEVRESİNDEKİ 4 PİKSELDEN BİLİNEAR İNTERPOLASYONLA DEĞER ALINIR. BÖYLECE HİÇBİR BOŞLUK OLUŞMAZ, ORTALAMAYLA DOLDURMAYA GEREK KALMAZ VE KENARLAR DAHA PÜRÜZSÜZ OLUR (3. buton).\n\n" +
"İPUCU: 1-2-3-4 sırası sol üst, sağ üst, sağ alt, sol alt olsun; a-b-c-d de aynı sırada olmalı. Örnek resim: Resimler/bina_perspektif_tabela.jpg (tabelanın 4 köşesi 1-4).";
        }
    }

    // ═════════════════════════ HAFTA 4 - ARAŞTIRMA 1 (HOMOJEN KOORDİNATLAR) ═════════════════════════
    public class Hafta04_Arastirma01 : Hafta03Taban
    {
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nTx, nTy, nAci, nOlcek, nG;

        public Hafta04_Arastirma01()
        {
            AddLabel("tx:", 30); nTx = AddNumeric(-500, 500, 40, 70);
            AddLabel("ty:", 30); nTy = AddNumeric(-500, 500, 20, 70);
            AddLabel("Açı:", 40); nAci = AddNumeric(-360, 360, 30, 70);
            AddLabel("Ölçek %:", 70); nOlcek = AddNumeric(10, 500, 120, 70);
            AddLabel("Perspektif g (x0,001):", 170); nG = AddNumeric(-50, 50, 2, 70);
            AddButton("Hesapla", (s, e) => Hesapla(), 110);

            Build(Kart("Homojen koordinatlara neden ihtiyaç duyuyoruz?", metin, null));
            Hesapla();
            Info.Text = "Değerleri değiştirip \"Hesapla\"ya basın: aynı dönüşüm hem matrisle hem adım adım yapılıyor.";
        }

        private static string M(double[,] a)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < a.GetLength(0); i++)
            {
                sb.Append("   [");
                for (int j = 0; j < a.GetLength(1); j++) sb.AppendFormat("{0,10:0.####}", a[i, j]);
                sb.AppendLine(" ]");
            }
            return sb.ToString();
        }

        private void Hesapla()
        {
            double tx = (double)nTx.Value, ty = (double)nTy.Value, th = (double)nAci.Value * Math.PI / 180, s = (double)nOlcek.Value / 100, g = (double)nG.Value / 1000;
            double c = Math.Cos(th), sn = Math.Sin(th);
            double[,] T = { { 1, 0, tx }, { 0, 1, ty }, { 0, 0, 1 } };
            double[,] R = { { c, -sn, 0 }, { sn, c, 0 }, { 0, 0, 1 } };
            double[,] S = { { s, 0, 0 }, { 0, s, 0 }, { 0, 0, 1 } };
            double[,] P = { { 1, 0, 0 }, { 0, 1, 0 }, { g, 0, 1 } };
            double[,] A = Lineer.Carp(T, Lineer.Carp(R, S));
            double[,] B = Lineer.Carp(P, A);
            double[,] Bi = Lineer.Ters(B, 3);

            double x = 100, y = 50;
            double[,] p = { { x }, { y }, { 1 } };
            double[,] q = Lineer.Carp(B, p);
            double xr = q[0, 0] / q[2, 0], yr = q[1, 0] / q[2, 0];
            double[,] q2 = { { xr }, { yr }, { 1 } };
            double[,] geri = Lineer.Carp(Bi, q2);

            double adimX = (x * s) * c - (y * s) * sn + tx, adimY = (x * s) * sn + (y * s) * c + ty;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ARAŞTIRMA: Homojen koordinatlara neden ihtiyaç duyuyoruz? Bu koordinat sistemi olmadan matris tersini alamaz mıyız?\n");
            sb.AppendLine("KISA CEVAP");
            sb.AppendLine("Matris tersini homojen koordinat olmadan DA alabiliriz (2x2 bir matrisin tersi her zaman alınabilir). Homojen koordinatlara tersi almak için değil, TÜM geometrik dönüşümleri TEK TİP (matris çarpımı) yapabilmek için ihtiyaç duyarız.\n");
            sb.AppendLine("NEDEN GEREKLİ?");
            sb.AppendLine("1) ÖTELEME (taşıma) 2x2 matrisle yazılamaz. Döndürme, ölçekleme, eğme DOĞRUSAL dönüşümlerdir:  [x'; y'] = A·[x; y]. Ötelemede  x' = x + tx  ifadesinde sabit bir terim (tx) vardır; bu da A·p + t biçimidir, yani doğrusal değil AFİNdir ve tek bir 2x2 matrisle ifade edilemez. (0,0) noktası bile (tx,ty)'ye gider; 2x2 matris ise orijini hep orijinde bırakır.");
            sb.AppendLine("2) Noktaya üçüncü bir bileşen (h = 1) eklenir: (x, y) → (x, y, 1). Böylece öteleme de 3x3 matris çarpımına döner:  [x'; y'; 1] = [[1,0,tx],[0,1,ty],[0,0,1]]·[x; y; 1].");
            sb.AppendLine("3) PERSPEKTİF (uzaklaşınca küçülme) iki polinomun BÖLÜMÜDÜR: u = (h11x + h12y + h13) / (h31x + h32y + 1). Bölme matrisle yazılamaz; homojen koordinatta 3. bileşen w = h31x + h32y + 1 olarak hesaplanır, en sonda (x'/w, y'/w) ile bölünür. Matris çarpımı kısmı yine doğrusaldır. Bu, perspektif düzeltmenin (Ödev 1) temelidir.");
            sb.AppendLine("4) BİRLEŞTİRME: Ardışık dönüşümler tek matriste birleşir: M = P·T·R·S. Milyonlarca piksele tek bir matris uygulanır; her adımı ayrı ayrı yapmaya gerek kalmaz.");
            sb.AppendLine("5) GERİ ALMA/TERS EŞLEME: Öteleme ve perspektif de matris olduğundan dönüşümün tersi M⁻¹ ile bulunur; ters eşleme (alias çözümü) bu sayede mümkündür. Homojen koordinat olmasaydı öteleme için ayrıca \"çıkar sonra böl\" gibi özel işlemler gerekirdi.\n");
            sb.AppendLine("──────── SAYISAL ÖRNEK ────────");
            sb.AppendLine(string.Format("Nokta p = ({0}, {1}) → homojen (100, 50, 1).  tx = {2}, ty = {3}, θ = {4}°, ölçek = {5:0.##}, g = {6}\n", x, y, tx, ty, nAci.Value, s, g));
            sb.AppendLine("T (öteleme):"); sb.Append(M(T));
            sb.AppendLine("R (döndürme):"); sb.Append(M(R));
            sb.AppendLine("S (ölçekleme):"); sb.Append(M(S));
            sb.AppendLine("P (perspektif, g ≠ 0 ise 3. satır [g 0 1]):"); sb.Append(M(P));
            sb.AppendLine("Birleşik matris  B = P·T·R·S :"); sb.Append(M(B));
            sb.AppendLine(string.Format("B·p = ({0:0.###}, {1:0.###}, w = {2:0.####})", q[0, 0], q[1, 0], q[2, 0]));
            sb.AppendLine(string.Format("w'ye bölünce kartezyen sonuç: ({0:0.###}, {1:0.###})", xr, yr));
            if (Math.Abs(g) < 1e-12)
                sb.AppendLine(string.Format("Kontrol (g = 0, adım adım ölçek→döndür→ötele): ({0:0.###}, {1:0.###})  ← matris sonucuyla aynı.", adimX, adimY));
            else
                sb.AppendLine(string.Format("(Perspektif varken w ≠ 1 olduğundan bölme gerekir; g = 0 yapıp adım adım sonuçla karşılaştırabilirsiniz: ({0:0.###}, {1:0.###}).)", adimX, adimY));
            sb.AppendLine();
            sb.AppendLine("B⁻¹ (Gauss-Jordan ile):"); sb.Append(M(Bi));
            sb.AppendLine(string.Format("B⁻¹ ile geri dönüş: ({0:0.###}, {1:0.###}) / w = ({2:0.###}, {3:0.###})  ← başlangıç noktasına dönüldü.",
                geri[0, 0], geri[1, 0], geri[0, 0] / geri[2, 0], geri[1, 0] / geri[2, 0]));
            metin.Text = sb.ToString();
        }
    }

    // ═════════════════════════ HAFTA 4 - ARAŞTIRMA 2 (GAUSS-JORDAN) ═════════════════════════
    public class Hafta04_Arastirma02 : Hafta03Taban
    {
        private readonly RichTextBox metin = MetinKutusu();

        public Hafta04_Arastirma02()
        {
            AddButton("Gauss-Jordan Nedir?", (s, e) => metin.Text = Teori(), 190);
            AddButton("3x3 Adım Adım", (s, e) => Kucuk(), 140);
            AddButton("Matris Tersi [A|I]", (s, e) => Ters(), 170);
            AddButton("8x8 Perspektif Sistemi", (s, e) => Sekiz(), 190);
            Build(Kart("Gauss-Jordan yöntemi", metin, null));
            metin.Text = Teori();
            Info.Text = "Butonlarla yöntemi küçük bir sistemde ve perspektif düzeltmedeki 8x8 sistemde adım adım görün.";
        }

        private static string Teori()
        {
            return
"ARAŞTIRMA: Gauss-Jordan yöntemi nedir? 8x8 matrislerin tersini/çözümünü almak için programlamada bu yöntem mi kullanılır, değilse hangisi?\n\n" +
"GAUSS-JORDAN NEDİR?\n" +
"Doğrusal denklem sistemini A·x = b çözmek (ya da A⁻¹ bulmak) için kullanılan satır işlemleri yöntemidir. Matris genişletilir: [A | b]. Her sütun için sırayla:\n" +
"  1) PİVOT SEÇ: sütunda mutlak değeri en büyük eleman (kısmi pivotlama; sıfıra bölmeyi ve yuvarlama hatasını önler), gerekirse satırları yer değiştir.\n" +
"  2) PİVOT SATIRINI pivota böl → pivot 1 olur.\n" +
"  3) O sütundaki DİĞER TÜM satırlardan (alt VE üst) uygun kat çıkar → sütunda pivot dışında sıfır kalır.\n" +
"Sonunda A birim matrise dönüşür ve sağdaki sütun doğrudan çözümdür: [I | x]. [A | I] ile başlanırsa sonunda [I | A⁻¹] elde edilir.\n\n" +
"GAUSS YOK ETME İLE FARKI: Gauss'ta yalnız pivotun ALTI sıfırlanır (üçgen matris), sonra GERİ YERİNE KOYMA yapılır. Gauss-Jordan üstü de sıfırladığı için geri yerine koyma gerekmez, ama işlem sayısı biraz artar (yaklaşık n³/2 çarpma, Gauss ≈ n³/3).\n\n" +
"BİZİM PROGRAMDA: EVET, 8x8 PERSPEKTİF SİSTEMİ GAUSS-JORDAN İLE (KISMİ PİVOTLAMALI) ÇÖZÜLÜYOR (Lineer.Coz / GaussJordan metotları). 8x8 çok küçük bir sistem olduğundan işlem sayısı önemsizdir (≈ 512 çarpma) ve kod kısadır. H matrisini bulmak için A⁻¹'yi hesaplayıp b ile çarpmaya gerek yoktur; sistem doğrudan çözülür (tersi almak daha yavaş ve daha az kararlıdır).\n\n" +
"DİĞER YÖNTEMLER: LU ayrıştırması (kütüphanelerde, ör. OpenCV getPerspectiveTransform / MathNet, standart yöntemdir; büyük sistemlerde ve aynı A ile birçok b çözerken daha verimli), Cholesky (simetrik pozitif tanımlı), QR/SVD (kararlılık ve en küçük kareler için, 4'ten fazla nokta ile homografi hesaplanırken kullanılır). Cramer kuralı (determinant) 8x8'de çok yavaştır, pratikte kullanılmaz.\n\n" +
"Butonlar: \"3x3 Adım Adım\" küçük bir sistemi çözer, \"Matris Tersi\" [A|I] yöntemini gösterir, \"8x8 Perspektif Sistemi\" ders slaytındaki türden 4 nokta çiftiyle homografiyi bulup noktaları doğrular.";
        }

        private void Kucuk()
        {
            double[,] A = { { 2, 1, -1 }, { -3, -1, 2 }, { -2, 1, 2 } };
            double[] b = { 8, -11, -3 };
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("3x3 ÖRNEK:  2x + y - z = 8,  -3x - y + 2z = -11,  -2x + y + 2z = -3\n");
            double[] x = Lineer.Coz(A, b, sb, true);
            sb.AppendLine(string.Format("\nÇÖZÜM:  x = {0:0.####},  y = {1:0.####},  z = {2:0.####}   (beklenen: 2, 3, -1)", x[0], x[1], x[2]));
            sb.AppendLine("Kontrol: 2·2 + 3 - (-1) = 8 ✓.   -3·2 - 3 + 2·(-1) = -11 ✓.   -2·2 + 3 + 2·(-1) = -3 ✓");
            metin.Text = sb.ToString();
        }

        private void Ters()
        {
            double[,] A = { { 2, 1, 1 }, { 1, 3, 2 }, { 1, 0, 0 } };
            StringBuilder sb = new StringBuilder("MATRİS TERSİ: [A | I] → [I | A⁻¹]\n\n");
            sb.AppendLine("A:"); sb.Append(Lineer.Yaz(A, 3, 3)); sb.AppendLine();
            double[,] T = Lineer.Ters(A, 3, sb, true);
            sb.AppendLine("\nA⁻¹:"); sb.Append(Lineer.Yaz(T, 3, 3));
            sb.AppendLine("\nKontrol A·A⁻¹ (birim matris çıkmalı):"); sb.Append(Lineer.Yaz(Lineer.Carp(A, T), 3, 3));
            metin.Text = sb.ToString();
        }

        private void Sekiz()
        {
            Point[] s = { new Point(300, 110), new Point(780, 170), new Point(760, 470), new Point(320, 400) };
            Point[] d = { new Point(100, 100), new Point(500, 100), new Point(500, 340), new Point(100, 340) };
            StringBuilder sb = new StringBuilder("8x8 PERSPEKTİF SİSTEMİ (Gauss-Jordan)\n\n");
            sb.AppendLine("Kaynak noktaları (1-4):  (300,110) (780,170) (760,470) (320,400)");
            sb.AppendLine("Hedef noktaları  (a-d):  (100,100) (500,100) (500,340) (100,340)\n");
            sb.AppendLine("Her nokta çifti 2 denklem verir:");
            sb.AppendLine("   h11·x + h12·y + h13 - u·x·h31 - u·y·h32 = u");
            sb.AppendLine("   h21·x + h22·y + h23 - v·x·h31 - v·y·h32 = v\n");
            double[] h = Persp.H(s, d, sb, false);
            sb.AppendLine("\nBulunan H (h33 = 1):"); sb.Append(Persp.Yaz(h));
            sb.AppendLine("\nDOĞRULAMA: kaynak noktaları H ile hedefe gider mi?");
            for (int i = 0; i < 4; i++)
            {
                double u, v; Persp.Uygula(h, s[i].X, s[i].Y, out u, out v);
                sb.AppendLine(string.Format("   ({0},{1}) → ({2:0.000}, {3:0.000})   hedef: ({4},{5})", s[i].X, s[i].Y, u, v, d[i].X, d[i].Y));
            }
            double[] hi = Persp.H(d, s);
            sb.AppendLine("\nTers dönüşüm H⁻¹ (aynı sistem hedef→kaynak olarak çözüldü; ters eşlemede kullanılır):"); sb.Append(Persp.Yaz(hi));
            metin.Text = sb.ToString();
        }
    }
}
