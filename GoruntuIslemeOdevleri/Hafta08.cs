#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ ORTAK KÜTÜPHANE: MORFOLOJİ, ETİKETLEME, NESNE BULMA ═════════════════════════
    public class Blob
    {
        public int Id, Alan, X0, Y0, X1, Y1;
        public double Cx, Cy;
        public int Gen { get { return X1 - X0 + 1; } }
        public int Yuk { get { return Y1 - Y0 + 1; } }
        /// <summary>Çap: sınır kutusunun (x1,x2,y1,y2) genişlik ve yüksekliğinin ortalaması (hocanın ipucu).</summary>
        public double Cap { get { return (Gen + Yuk) / 2.0; } }
        public Point Merkez { get { return new Point((X0 + X1) / 2, (Y0 + Y1) / 2); } }
    }

    public class NesneSonuc
    {
        public bool[] Maske;
        public int[] Et;
        public List<Blob> Bloblar = new List<Blob>();
        public int[] Sinif;          // 0 = fındık, 1 = ceviz
        public int Findik, Ceviz;
        public double AlanEsigi;
        public string Yontem;
    }

    public static class Nesne
    {
        public static readonly string[] SablonAd = { "9'luk kare şablon (3x3)", "5'lik artı şablon" };
        private static readonly int[][] Kare = { new[] { -1, -1 }, new[] { 0, -1 }, new[] { 1, -1 }, new[] { -1, 0 }, new[] { 0, 0 }, new[] { 1, 0 }, new[] { -1, 1 }, new[] { 0, 1 }, new[] { 1, 1 } };
        private static readonly int[][] Arti = { new[] { 0, -1 }, new[] { -1, 0 }, new[] { 0, 0 }, new[] { 1, 0 }, new[] { 0, 1 } };
        public static int[][] Sablon(int s) { return s == 0 ? Kare : Arti; }

        // ───────── ikili morfoloji ─────────
        public static bool[] Genislet(bool[] m, int w, int h, int sablon)
        {
            int[][] sb = Sablon(sablon); bool[] o = new bool[m.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!m[y * w + x]) continue;
                    foreach (int[] d in sb) { int xx = x + d[0], yy = y + d[1]; if (xx >= 0 && yy >= 0 && xx < w && yy < h) o[yy * w + xx] = true; }
                }
            return o;
        }

        public static bool[] Asindir(bool[] m, int w, int h, int sablon)
        {
            int[][] sb = Sablon(sablon); bool[] o = new bool[m.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool hepsi = true;
                    foreach (int[] d in sb)
                    {
                        int xx = x + d[0], yy = y + d[1];
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;      // dışarısı sayılmaz
                        if (!m[yy * w + xx]) { hepsi = false; break; }
                    }
                    o[y * w + x] = hepsi;
                }
            return o;
        }

        /// <summary>islem: 0 Kapatma (genişlet→daralt), 1 Genişletme, 2 Daraltma, 3 Açma (daralt→genişlet). n = tekrar.</summary>
        public static bool[] Uygula(bool[] m, int w, int h, int islem, int sablon, int n)
        {
            bool[] r = m;
            if (islem == 1) { for (int i = 0; i < n; i++) r = Genislet(r, w, h, sablon); }
            else if (islem == 2) { for (int i = 0; i < n; i++) r = Asindir(r, w, h, sablon); }
            else if (islem == 0) { for (int i = 0; i < n; i++) r = Genislet(r, w, h, sablon); for (int i = 0; i < n; i++) r = Asindir(r, w, h, sablon); }
            else { for (int i = 0; i < n; i++) r = Asindir(r, w, h, sablon); for (int i = 0; i < n; i++) r = Genislet(r, w, h, sablon); }
            return r;
        }

        public static bool[] DelikDoldur(bool[] m, int w, int h)
        {
            bool[] arka = new bool[m.Length];                  // kenardan ulaşılabilen arka plan
            Stack<int> st = new Stack<int>();
            Action<int, int> ekle = (x, y) => { int p = y * w + x; if (!m[p] && !arka[p]) { arka[p] = true; st.Push(p); } };
            for (int x = 0; x < w; x++) { ekle(x, 0); ekle(x, h - 1); }
            for (int y = 0; y < h; y++) { ekle(0, y); ekle(w - 1, y); }
            while (st.Count > 0)
            {
                int p = st.Pop(); int x = p % w, y = p / w;
                if (x > 0) ekle(x - 1, y); if (x < w - 1) ekle(x + 1, y);
                if (y > 0) ekle(x, y - 1); if (y < h - 1) ekle(x, y + 1);
            }
            bool[] o = new bool[m.Length];
            for (int i = 0; i < o.Length; i++) o[i] = !arka[i];
            return o;
        }

        // ───────── bağlı bileşen etiketleme (8 komşuluk) ─────────
        public static List<Blob> Etiketle(bool[] m, int w, int h, out int[] et)
        {
            et = new int[m.Length]; List<Blob> L = new List<Blob>(); Stack<int> st = new Stack<int>(); int id = 0;
            for (int s = 0; s < m.Length; s++)
            {
                if (!m[s] || et[s] != 0) continue;
                id++; Blob b = new Blob { Id = id, X0 = int.MaxValue, Y0 = int.MaxValue, X1 = -1, Y1 = -1 };
                double sx = 0, sy = 0;
                et[s] = id; st.Push(s);
                while (st.Count > 0)
                {
                    int p = st.Pop(); int x = p % w, y = p / w;
                    b.Alan++; sx += x; sy += y;
                    if (x < b.X0) b.X0 = x; if (x > b.X1) b.X1 = x; if (y < b.Y0) b.Y0 = y; if (y > b.Y1) b.Y1 = y;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            int xx = x + i, yy = y + j; if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                            int q = yy * w + xx; if (m[q] && et[q] == 0) { et[q] = id; st.Push(q); }
                        }
                }
                b.Cx = sx / b.Alan; b.Cy = sy / b.Alan; L.Add(b);
            }
            return L;
        }

        public static int OtsuEsik(byte[] v)
        {
            int[] hist = new int[256]; foreach (byte b in v) hist[b]++;
            double top = v.Length, sum = 0; for (int i = 0; i < 256; i++) sum += i * hist[i];
            double sb = 0, wB = 0, mx = -1; int th = 128;
            for (int t = 0; t < 256; t++)
            {
                wB += hist[t]; if (wB == 0) continue; double wF = top - wB; if (wF == 0) break;
                sb += t * hist[t]; double mB = sb / wB, mF = (sum - sb) / wF, var = wB * wF * (mB - mF) * (mB - mF);
                if (var > mx) { mx = var; th = t; }
            }
            return th;
        }

        /// <summary>Kenar piksellerinin ortanca rengi = arka plan (kağıt / duvar) rengi.</summary>
        public static void ArkaRenk(byte[] s, int w, int h, out int b, out int g, out int r)
        {
            List<byte> B = new List<byte>(), G = new List<byte>(), R = new List<byte>();
            Action<int, int> al = (x, y) => { int p = (y * w + x) * 4; B.Add(s[p]); G.Add(s[p + 1]); R.Add(s[p + 2]); };
            for (int x = 0; x < w; x++) { al(x, 0); al(x, h - 1); }
            for (int y = 1; y < h - 1; y++) { al(0, y); al(w - 1, y); }
            B.Sort(); G.Sort(); R.Sort();
            b = B[B.Count / 2]; g = G[G.Count / 2]; r = R[R.Count / 2];
        }

        public static bool[] Aralik(byte[] s, int w, int h, int rmin, int rmax, int gmin, int gmax, int bmin, int bmax)
        {
            bool[] m = new bool[w * h];
            for (int i = 0; i < m.Length; i++)
            {
                int B = s[i * 4], G = s[i * 4 + 1], R = s[i * 4 + 2];
                m[i] = R >= rmin && R <= rmax && G >= gmin && G <= gmax && B >= bmin && B <= bmax;
            }
            return m;
        }

        // ───────── Ödev 1: ceviz / fındık ─────────
        /// <summary>Arka plan beyaz. Nesne = renkli (doygun) ya da koyu piksel. Gölge gri olduğu (renksiz ve açık) için nesne sayılmaz.</summary>
        public static bool[] NesneMaske(byte[] s, int w, int h, int chroma, int koyu)
        {
            bool[] m = new bool[w * h];
            for (int i = 0; i < m.Length; i++)
            {
                int B = s[i * 4], G = s[i * 4 + 1], R = s[i * 4 + 2];
                int mx = Math.Max(R, Math.Max(G, B)), mn = Math.Min(R, Math.Min(G, B));
                m[i] = (mx - mn) >= chroma || mx <= koyu;
            }
            return m;
        }

        public static NesneSonuc CevizFindik(byte[] s, int w, int h, int chroma, int koyu, int minAlan, int elleEsik)
        {
            NesneSonuc r = new NesneSonuc();
            bool[] m = NesneMaske(s, w, h, chroma, koyu);
            m = Genislet(m, w, h, 0); m = Asindir(m, w, h, 0);          // kapatma: küçük boşluklar
            m = DelikDoldur(m, w, h);                                    // nesne içindeki açık renkli lekeler
            m = Asindir(m, w, h, 0); m = Genislet(m, w, h, 0);           // açma: küçük kirler
            int[] et; List<Blob> tum = Etiketle(m, w, h, out et);
            // küçük parçaları ele
            int[] yeni = new int[tum.Count + 1]; int k = 0;
            foreach (Blob b in tum) if (b.Alan >= minAlan) { k++; yeni[b.Id] = k; r.Bloblar.Add(b); }
            for (int i = 0; i < et.Length; i++) et[i] = et[i] > 0 ? yeni[et[i]] : 0;
            for (int i = 0; i < r.Bloblar.Count; i++) r.Bloblar[i].Id = i + 1;
            r.Et = et; r.Maske = new bool[m.Length]; for (int i = 0; i < m.Length; i++) r.Maske[i] = et[i] > 0;

            int n = r.Bloblar.Count; r.Sinif = new int[n];
            double esik;
            if (elleEsik > 0) { esik = elleEsik; r.Yontem = "elle girilen alan sınırı"; }
            else
            {
                double lo = 0, hi = 0; bool iki = n >= 2 && Kmeans(r.Bloblar, out lo, out hi) && hi / lo >= 1.45;
                if (iki) { esik = (lo + hi) / 2; r.Yontem = string.Format("otomatik: iki alan kümesi (küçük ≈ {0:0}, büyük ≈ {1:0} piksel)", lo, hi); }
                else { double d = 0.16 * Math.Min(w, h); esik = Math.PI / 4 * d * d; r.Yontem = "tek boyut grubu: alan, resim boyutuna göre değerlendirildi"; }
            }
            r.AlanEsigi = esik;
            for (int i = 0; i < n; i++) { r.Sinif[i] = r.Bloblar[i].Alan > esik ? 1 : 0; if (r.Sinif[i] == 1) r.Ceviz++; else r.Findik++; }
            return r;
        }

        private static bool Kmeans(List<Blob> L, out double lo, out double hi)
        {
            lo = double.MaxValue; hi = 0; foreach (Blob b in L) { lo = Math.Min(lo, b.Alan); hi = Math.Max(hi, b.Alan); }
            if (hi <= lo) return false;
            for (int it = 0; it < 30; it++)
            {
                double s0 = 0, s1 = 0; int n0 = 0, n1 = 0;
                foreach (Blob b in L) { if (Math.Abs(b.Alan - lo) <= Math.Abs(b.Alan - hi)) { s0 += b.Alan; n0++; } else { s1 += b.Alan; n1++; } }
                if (n0 == 0 || n1 == 0) return false;
                double a = s0 / n0, c = s1 / n1; if (Math.Abs(a - lo) < 1e-6 && Math.Abs(c - hi) < 1e-6) break; lo = a; hi = c;
            }
            return true;
        }

        public static Color Palet(int i)
        {
            double h = (i * 137.508) % 360, c = 0.75, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = 0.2;
            double r, g, b; int k = (int)(h / 60) % 6;
            if (k == 0) { r = c; g = x; b = 0; } else if (k == 1) { r = x; g = c; b = 0; } else if (k == 2) { r = 0; g = c; b = x; }
            else if (k == 3) { r = 0; g = x; b = c; } else if (k == 4) { r = x; g = 0; b = c; } else { r = c; g = 0; b = x; }
            return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
        }

        /// <summary>Her bölgeyi kendi rengine boyar (arka plan beyaz).</summary>
        public static byte[] Renklendir(int[] et, int w, int h)
        {
            byte[] o = new byte[w * h * 4];
            for (int i = 0; i < et.Length; i++)
            {
                if (et[i] == 0) { o[i * 4] = o[i * 4 + 1] = o[i * 4 + 2] = 255; o[i * 4 + 3] = 255; continue; }
                Color c = Palet(et[i]); o[i * 4] = c.B; o[i * 4 + 1] = c.G; o[i * 4 + 2] = c.R; o[i * 4 + 3] = 255;
            }
            return o;
        }

        /// <summary>Renkli resimde aynı renkli piksellerin sayısı = bölgenin alanı (hocanın istediği yöntem).</summary>
        public static Dictionary<int, int> RenkAlanlari(byte[] renkli, int w, int h)
        {
            Dictionary<int, int> d = new Dictionary<int, int>();
            for (int i = 0; i < w * h; i++)
            {
                int key = (renkli[i * 4 + 2] << 16) | (renkli[i * 4 + 1] << 8) | renkli[i * 4];
                if (key == 0xFFFFFF) continue;
                int v; d.TryGetValue(key, out v); d[key] = v + 1;
            }
            return d;
        }

        public static int Anahtar(Color c) { return (c.R << 16) | (c.G << 8) | c.B; }

        public static Bitmap Bmp(bool[] m, int w, int h)
        {
            byte[] o = new byte[w * h * 4];
            for (int i = 0; i < m.Length; i++) { byte v = (byte)(m[i] ? 255 : 0); o[i * 4] = o[i * 4 + 1] = o[i * 4 + 2] = v; o[i * 4 + 3] = 255; }
            return ImageTools.FromBytes(o, w, h);
        }

        public static Bitmap Oku(string yol, int max)
        {
            using (Bitmap b = new Bitmap(yol))
            {
                double sc = Math.Min(1.0, (double)max / Math.Max(b.Width, b.Height));
                int w = Math.Max(1, (int)(b.Width * sc)), h = Math.Max(1, (int)(b.Height * sc));
                Bitmap r = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(r)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(b, new Rectangle(0, 0, w, h)); }
                return r;
            }
        }

        // ───────── şablonlu medyan (Ödev 3a) ─────────
        public static byte[] MedyanSablon(byte[] s, int w, int h, int sablon)
        {
            int[][] sb = Sablon(sablon); int n = sb.Length;
            byte[] o = (byte[])s.Clone();
            Parallel.For(0, h, y =>
            {
                int[] v = new int[n];
                for (int x = 0; x < w; x++)
                    for (int c = 0; c < 3; c++)
                    {
                        for (int k = 0; k < n; k++)
                        {
                            int xx = Math.Max(0, Math.Min(w - 1, x + sb[k][0])), yy = Math.Max(0, Math.Min(h - 1, y + sb[k][1]));
                            v[k] = s[(yy * w + xx) * 4 + c];
                        }
                        for (int i = 1; i < n; i++) { int t = v[i], j = i - 1; while (j >= 0 && v[j] > t) { v[j + 1] = v[j]; j--; } v[j + 1] = t; }
                        o[(y * w + x) * 4 + c] = (byte)v[n / 2];
                    }
            });
            return o;
        }

        /// <summary>Tuz (hepsi 255) ya da biber (hepsi 0) kalan piksel sayısı.</summary>
        public static int TuzBiberSay(byte[] s, int w, int h)
        {
            int n = 0;
            for (int i = 0; i < w * h; i++)
            {
                int B = s[i * 4], G = s[i * 4 + 1], R = s[i * 4 + 2];
                if ((B >= 250 && G >= 250 && R >= 250) || (B <= 5 && G <= 5 && R <= 5)) n++;
            }
            return n;
        }
    }

    // ═════════════════════════ PARA TANIMA (Ödev 4) ═════════════════════════
    public class Madeni
    {
        public Blob B; public int Tip; public double Cap, Cx, Cy, R;
        public float[] Hist = new float[16];
        public double Detay;
        public int Grup = -1;          // histogram kümesi
        public int Yuz;                // 0 yazı, 1 tura
    }

    public static class Para
    {
        public static readonly string[] Ad = { "25 Kuruş", "50 Kuruş", "1 TL" };
        public static readonly string[] Kisa = { "25 kr", "50 kr", "1 TL" };
        public static readonly double[] Deger = { 0.25, 0.5, 1.0 };
        private static readonly double[] Mm = { 20.5, 23.85, 26.15 };      // gerçek çaplar (mm)

        public static List<Madeni> Bul(byte[] s, int w, int h, int esik, int enBuyuk, out int kullanilan, out bool[] maske)
        {
            int b, g, r; Nesne.ArkaRenk(s, w, h, out b, out g, out r);
            byte[] fark = new byte[w * h];
            for (int i = 0; i < fark.Length; i++)
                fark[i] = (byte)Math.Max(Math.Abs(s[i * 4] - b), Math.Max(Math.Abs(s[i * 4 + 1] - g), Math.Abs(s[i * 4 + 2] - r)));
            kullanilan = esik > 0 ? esik : Math.Max(30, Nesne.OtsuEsik(fark));
            bool[] m = new bool[w * h];
            for (int i = 0; i < m.Length; i++) m[i] = fark[i] >= kullanilan;
            m = Nesne.DelikDoldur(m, w, h);
            m = Nesne.Asindir(m, w, h, 0); m = Nesne.Genislet(m, w, h, 0);
            maske = m;
            int[] et; List<Blob> bl = Nesne.Etiketle(m, w, h, out et);
            List<Madeni> L = new List<Madeni>();
            int minAlan = Math.Max(200, (int)(0.0003 * w * h));
            foreach (Blob k in bl)
            {
                if (k.Alan < minAlan) continue;
                double daire = k.Alan / (Math.PI * (k.Cap / 2) * (k.Cap / 2));     // yuvarlaklık
                if (daire < 0.70 || daire > 1.15) continue;
                Madeni c = new Madeni { B = k, Cap = k.Cap, Cx = (k.X0 + k.X1) / 2.0, Cy = (k.Y0 + k.Y1) / 2.0, R = k.Cap / 2 };
                L.Add(c);
            }
            Siniflandir(L, enBuyuk);
            Ozellik(L, s, w, h);
            return L;
        }

        /// <summary>Gerçek çap oranlarına (20.5 : 23.85 : 26.15) göre tür atar. En büyük paranın hangisi olduğu 3 varsayımla denenir, hatası en küçük olan seçilir.</summary>
        private static void Siniflandir(List<Madeni> L, int enBuyuk)
        {
            if (L.Count == 0) return;
            double dmax = 0; foreach (Madeni c in L) dmax = Math.Max(dmax, c.Cap);
            int bestH = 2; double bestErr = double.MaxValue;
            for (int hyp = 0; hyp < 3; hyp++)
            {
                if (enBuyuk >= 0 && hyp != enBuyuk) continue;
                double sc = dmax / Mm[hyp], err = 0;
                foreach (Madeni c in L)
                {
                    double mm = c.Cap / sc, e = double.MaxValue;
                    for (int j = 0; j < 3; j++) e = Math.Min(e, (mm - Mm[j]) * (mm - Mm[j]));
                    err += e;
                }
                if (hyp < 2) err = err * 1.3 + 0.01;            // belirsizlikte "en büyük = 1 TL" tercih edilir
                if (err < bestErr) { bestErr = err; bestH = hyp; }
            }
            double scale = dmax / Mm[bestH];
            foreach (Madeni c in L)
            {
                double mm = c.Cap / scale; int en = 0;
                for (int j = 1; j < 3; j++) if (Math.Abs(mm - Mm[j]) < Math.Abs(mm - Mm[en])) en = j;
                c.Tip = en;
            }
        }

        private static void Ozellik(List<Madeni> L, byte[] s, int w, int h)
        {
            foreach (Madeni c in L)
            {
                double r2 = (0.70 * c.R) * (0.70 * c.R); int n = 0; double g = 0;
                int[] hs = new int[16];
                for (int y = (int)(c.Cy - c.R); y <= (int)(c.Cy + c.R); y++)
                    for (int x = (int)(c.Cx - c.R); x <= (int)(c.Cx + c.R); x++)
                    {
                        if (x < 1 || y < 1 || x >= w - 1 || y >= h - 1) continue;
                        double dx = x - c.Cx, dy = y - c.Cy; if (dx * dx + dy * dy > r2) continue;
                        int p = y * w + x;
                        double gr = 0.299 * s[p * 4 + 2] + 0.587 * s[p * 4 + 1] + 0.114 * s[p * 4];
                        hs[Math.Min(15, (int)(gr / 16))]++; n++;
                        double gx = 0.299 * s[(p + 1) * 4 + 2] + 0.587 * s[(p + 1) * 4 + 1] + 0.114 * s[(p + 1) * 4] - gr;
                        double gy = 0.299 * s[(p + w) * 4 + 2] + 0.587 * s[(p + w) * 4 + 1] + 0.114 * s[(p + w) * 4] - gr;
                        g += Math.Abs(gx) + Math.Abs(gy);
                    }
                for (int i = 0; i < 16; i++) c.Hist[i] = n > 0 ? (float)hs[i] / n : 0;
                c.Detay = n > 0 ? g / n : 0;
            }
        }

        public static double Uzaklik(float[] a, float[] b) { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Abs(a[i] - b[i]); return t / 2; }

        /// <summary>Aynı değerdeki paralar histogramlarına göre iki kümeye ayrılır; (yaziAzDetay) kuralıyla hangisinin yazı olduğu belirlenir.</summary>
        public static void YuzBul(List<Madeni> L, bool yaziAzDetay)
        {
            double globalOrt = 0; foreach (Madeni c in L) globalOrt += c.Detay; if (L.Count > 0) globalOrt /= L.Count;
            for (int tip = 0; tip < 3; tip++)
            {
                List<Madeni> M = L.FindAll(c => c.Tip == tip);
                foreach (Madeni c in M) c.Grup = 0;
                if (M.Count == 0) continue;
                if (M.Count >= 2)
                {
                    int ia = 0, ib = 1; double mx = -1;
                    for (int i = 0; i < M.Count; i++) for (int j = i + 1; j < M.Count; j++) { double d = Uzaklik(M[i].Hist, M[j].Hist); if (d > mx) { mx = d; ia = i; ib = j; } }
                    if (mx > 0.18)
                    {
                        float[] ca = (float[])M[ia].Hist.Clone(), cb = (float[])M[ib].Hist.Clone();
                        for (int it = 0; it < 10; it++)
                        {
                            float[] sa = new float[16], sb = new float[16]; int na = 0, nb = 0;
                            foreach (Madeni c in M)
                            {
                                if (Uzaklik(c.Hist, ca) <= Uzaklik(c.Hist, cb)) { c.Grup = 0; na++; for (int k = 0; k < 16; k++) sa[k] += c.Hist[k]; }
                                else { c.Grup = 1; nb++; for (int k = 0; k < 16; k++) sb[k] += c.Hist[k]; }
                            }
                            if (na > 0) for (int k = 0; k < 16; k++) ca[k] = sa[k] / na;
                            if (nb > 0) for (int k = 0; k < 16; k++) cb[k] = sb[k] / nb;
                        }
                        double d0 = 0, d1 = 0; int n0 = 0, n1 = 0;
                        foreach (Madeni c in M) { if (c.Grup == 0) { d0 += c.Detay; n0++; } else { d1 += c.Detay; n1++; } }
                        if (n0 > 0 && n1 > 0)
                        {
                            bool grup0Az = d0 / n0 < d1 / n1;
                            foreach (Madeni c in M) c.Yuz = ((c.Grup == 0) == grup0Az) == yaziAzDetay ? 0 : 1;
                            continue;
                        }
                    }
                }
                // tek kümeli: ayrıntı, tüm paraların ortalamasıyla karşılaştırılır
                foreach (Madeni c in M) c.Yuz = (c.Detay < globalOrt) == yaziAzDetay ? 0 : 1;
            }
        }

        public static Bitmap HistSayfa(List<Madeni> L)
        {
            int cols = 4, cw = 230, ch = 120, pad = 10; int rows = Math.Max(1, (L.Count + cols - 1) / cols);
            Bitmap bm = new Bitmap(cols * (cw + pad) + pad, rows * (ch + pad) + pad);
            using (Graphics g = Graphics.FromImage(bm))
            using (Font f = new Font("Segoe UI", 9f, FontStyle.Bold))
            {
                g.Clear(Color.White);
                for (int i = 0; i < L.Count; i++)
                {
                    int x = pad + (i % cols) * (cw + pad), y = pad + (i / cols) * (ch + pad);
                    Color renk = L[i].Yuz == 0 ? Color.FromArgb(37, 99, 235) : Color.FromArgb(220, 38, 38);
                    g.DrawRectangle(Pens.LightGray, x, y, cw, ch);
                    g.DrawString(string.Format("#{0} {1} - {2}", i + 1, Kisa[L[i].Tip], L[i].Yuz == 0 ? "YAZI" : "TURA"), f, new SolidBrush(renk), x + 4, y + 2);
                    float mx = 0.01f; foreach (float v in L[i].Hist) mx = Math.Max(mx, v);
                    for (int k = 0; k < 16; k++)
                    {
                        float bh = L[i].Hist[k] / mx * (ch - 30);
                        using (SolidBrush sb = new SolidBrush(renk)) g.FillRectangle(sb, x + 6 + k * 13, y + ch - 6 - bh, 11, bh);
                    }
                }
            }
            return bm;
        }
    }

    // ═════════════════════════ HAFTA 8 - ÖDEV 1 (BANT ÜZERİNDE CEVİZ / FINDIK SAYMA) ═════════════════════════
    public class Hafta08_Odev01 : Hafta05Taban
    {
        private readonly PixelBox picOrj = new PixelBox(), picMaske = new PixelBox(), picRenk = new PixelBox(), picSon = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private NumericUpDown nudChroma, nudKoyu, nudMin, nudSinir;
        private byte[] src; private int W, H;

        public Hafta08_Odev01()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddButton("Çoklu Resim Dene (5+)", (s, e) => Coklu(), 190);
            AddLabel("Renk farkı ≥", 95); nudChroma = AddNumeric(5, 120, 35, 70);
            AddLabel("Koyu ≤", 55); nudKoyu = AddNumeric(0, 200, 90, 70);
            AddLabel("Min alan", 70); nudMin = AddNumeric(10, 5000, 150, 80);
            AddLabel("Ceviz alan sınırı (0=oto)", 180); nudSinir = AddNumeric(0, 100000, 0, 90);
            nudChroma.ValueChanged += (s, e) => Calistir(); nudKoyu.ValueChanged += (s, e) => Calistir();
            nudMin.ValueChanged += (s, e) => Calistir(); nudSinir.ValueChanged += (s, e) => Calistir();

            TableLayoutPanel t = Izgara(2, 2, 50f, 50f);
            t.Controls.Add(Kart("1) Orijinal fotoğraf", picOrj, null), 0, 0);
            t.Controls.Add(Kart("2) Nesne maskesi (beyaz zemin ve gri gölgeler atıldı)", picMaske, null), 1, 0);
            t.Controls.Add(Kart("3) Her bölge kendi rengine boyandı", picRenk, null), 0, 1);
            metin.Height = 130;
            t.Controls.Add(Kart("4) Sonuç: ceviz (kırmızı) / fındık (mavi)", picSon, metin), 1, 1);
            Build(t);
            Info.Text = "Beyaz zeminde ceviz ve fındık içeren bir fotoğraf yükleyin (Resimler klasöründe ceviz_findik_1..5.png var). Çoklu Resim Dene ile 5 fotoğrafı birlikte deneyebilirsiniz.";
            metin.Text = "YÖNTEM\n1) Zemin beyaz olduğu için nesne = renkli (kahverengi) ya da koyu pikseldir. Gölge gri (renksiz) ve açık olduğundan nesne sayılmaz → gölgeler yok edilir.\n2) Morfoloji: kapatma, delik doldurma, açma (3x3 kare şablon).\n3) Bağlı bileşen etiketleme (8 komşuluk): her ayrı bölge farklı renge boyanır.\n4) Renkli resimde aynı renkli piksellerin sayısı = bölgenin alanı. Alanlar iki kümeye ayrılır (k-means): büyük = ceviz, küçük = fındık.";
        }

        private void ResimYukle()
        {
            byte[] b; int w, h; Bitmap bm = Sec(800, out b, out w, out h);
            if (bm == null) return;
            src = b; W = w; H = h; SetImage(picOrj, bm); Calistir();
        }

        private static Bitmap Isaretle(byte[] s, int w, int h, NesneSonuc r)
        {
            Bitmap bm = ImageTools.FromBytes(s, w, h);
            float sc = Math.Max(1f, Math.Min(w, h) / 450f);
            using (Graphics g = Graphics.FromImage(bm))
            using (Font f = new Font("Segoe UI", 9f * sc, FontStyle.Bold))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < r.Bloblar.Count; i++)
                {
                    Blob b = r.Bloblar[i]; Color c = r.Sinif[i] == 1 ? Color.FromArgb(220, 30, 30) : Color.FromArgb(30, 80, 220);
                    using (Pen p = new Pen(c, 2.5f * sc)) g.DrawRectangle(p, b.X0 - 3, b.Y0 - 3, b.Gen + 6, b.Yuk + 6);
                    string t = (r.Sinif[i] == 1 ? "Ceviz " : "Fındık ") + b.Id;
                    using (SolidBrush bg = new SolidBrush(c)) { SizeF z = g.MeasureString(t, f); g.FillRectangle(bg, b.X0 - 3, b.Y0 - 3 - z.Height, z.Width, z.Height); g.DrawString(t, f, Brushes.White, b.X0 - 3, b.Y0 - 3 - z.Height); }
                }
            }
            return bm;
        }

        private void Calistir()
        {
            if (src == null) return;
            NesneSonuc r = Nesne.CevizFindik(src, W, H, (int)nudChroma.Value, (int)nudKoyu.Value, (int)nudMin.Value, (int)nudSinir.Value);
            SetImage(picMaske, Nesne.Bmp(r.Maske, W, H));
            byte[] renkli = Nesne.Renklendir(r.Et, W, H);
            SetImage(picRenk, ImageTools.FromBytes(renkli, W, H));
            SetImage(picSon, Isaretle(src, W, H, r));
            Dictionary<int, int> alan = Nesne.RenkAlanlari(renkli, W, H);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("SONUÇ:  {0} CEVİZ,  {1} FINDIK  (toplam {2} nesne)", r.Ceviz, r.Findik, r.Bloblar.Count));
            sb.AppendLine("Ayrım: " + r.Yontem + string.Format("; sınır ≈ {0:0} piksel", r.AlanEsigi));
            sb.AppendLine("Bölge alanları (aynı renkli piksel sayısı):");
            for (int i = 0; i < r.Bloblar.Count; i++)
            {
                int a; alan.TryGetValue(Nesne.Anahtar(Nesne.Palet(r.Bloblar[i].Id)), out a);
                sb.AppendLine(string.Format("  #{0}: {1} piksel → {2}", r.Bloblar[i].Id, a, r.Sinif[i] == 1 ? "ceviz" : "fındık"));
            }
            sb.AppendLine("Not: birbirine değen nesneler tek bölge sayılır; nesneleri ayrı koyun.");
            metin.Text = sb.ToString();
            Info.Text = string.Format("{0} ceviz, {1} fındık bulundu.", r.Ceviz, r.Findik);
        }

        private void Coklu()
        {
            using (OpenFileDialog d = new OpenFileDialog { Multiselect = true, Filter = "Resimler|*.png;*.jpg;*.jpeg;*.bmp", Title = "En az 5 fotoğraf seçin" })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
                StringBuilder sb = new StringBuilder("ÇOKLU DENEME:\n");
                int tc = 0, tf = 0;
                foreach (string yol in d.FileNames)
                {
                    try
                    {
                        using (Bitmap b = Nesne.Oku(yol, 700))
                        {
                            int w, h; byte[] s = ImageTools.GetBytes(b, out w, out h);
                            NesneSonuc r = Nesne.CevizFindik(s, w, h, (int)nudChroma.Value, (int)nudKoyu.Value, (int)nudMin.Value, (int)nudSinir.Value);
                            items.Add(new KeyValuePair<string, Bitmap>(string.Format("{0}: {1} ceviz, {2} fındık", Path.GetFileNameWithoutExtension(yol), r.Ceviz, r.Findik), Isaretle(s, w, h, r)));
                            sb.AppendLine(string.Format("  {0}: {1} ceviz, {2} fındık", Path.GetFileName(yol), r.Ceviz, r.Findik));
                            tc += r.Ceviz; tf += r.Findik;
                        }
                    }
                    catch (Exception ex) { sb.AppendLine("  " + Path.GetFileName(yol) + ": okunamadı (" + ex.Message + ")"); }
                }
                if (items.Count == 0) return;
                Bitmap sheet = ImageTools.MakeSheet(items, 3, 300);
                foreach (var kv in items) kv.Value.Dispose();
                SetImage(picSon, sheet);
                sb.AppendLine(string.Format("Toplam: {0} ceviz, {1} fındık ({2} fotoğraf)", tc, tf, items.Count));
                metin.Text = sb.ToString();
                Info.Text = "Çoklu deneme bitti; sonuç sağ alttaki tabloda.";
            }
        }
    }

    // ═════════════════════════ HAFTA 8 - ÖDEV 2 (ARKA PLAN ÇIKARIP MANZARAYA YERLEŞTİRME) ═════════════════════════
    public class Hafta08_Odev02 : Hafta05Taban
    {
        private readonly PixelBox picKisi = new PixelBox(), picArka = new PixelBox(), picMaske = new PixelBox(), picSon = new PixelBox();
        private byte[] kisi, arka; private int W, H, AW, AH;
        private NumericUpDown nudTol, nudErode, nudFeather;
        private Bitmap sonBmp;

        public Hafta08_Odev02()
        {
            AddButton("Kişi Resmi Yükle", (s, e) => KisiYukle(), 150);
            AddButton("Arka Plan (Manzara) Yükle", (s, e) => ArkaYukle(), 210);
            AddLabel("Tolerans", 70); nudTol = AddNumeric(5, 150, 50, 70);
            AddLabel("Kenar daralt", 90); nudErode = AddNumeric(0, 6, 1, 60);
            AddLabel("Yumuşatma", 85); nudFeather = AddNumeric(0, 8, 2, 60);
            AddButton("Sonucu Kaydet", (s, e) => Kaydet(), 140);
            nudTol.ValueChanged += (s, e) => Calistir(); nudErode.ValueChanged += (s, e) => Calistir(); nudFeather.ValueChanged += (s, e) => Calistir();
            TableLayoutPanel t = Izgara(2, 2, 50f, 50f);
            t.Controls.Add(Kart("Kişi (düz duvar önünde)", picKisi, null), 0, 0);
            t.Controls.Add(Kart("Yeni arka plan (manzara)", picArka, null), 1, 0);
            t.Controls.Add(Kart("Çıkarılan kişi maskesi", picMaske, null), 0, 1);
            t.Controls.Add(Kart("Sonuç: manzara önünde kişi", picSon, null), 1, 1);
            Build(t);
            Info.Text = "Önce düz duvar önünde çekilmiş kişi resmini (Resimler/duvar_onunde_kisi.png), sonra manzara resmini yükleyin.";
        }

        private void KisiYukle()
        {
            byte[] b; int w, h; Bitmap bm = Sec(900, out b, out w, out h);
            if (bm == null) return;
            kisi = b; W = w; H = h; SetImage(picKisi, bm); Calistir();
        }

        private void ArkaYukle()
        {
            byte[] b; int w, h; Bitmap bm = Sec(1400, out b, out w, out h);
            if (bm == null) return;
            arka = b; AW = w; AH = h; SetImage(picArka, bm); Calistir();
        }

        /// <summary>Arka plan: kenar piksellerinden başlayıp, komşusuna ve ortanca duvar rengine yakın pikselleri yayarak bulunur (bölge büyütme). Işık geçişli duvarlarda da çalışır.</summary>
        public static bool[] Kisi(byte[] s, int w, int h, int tol, int daralt)
        {
            int mb, mg, mr; Nesne.ArkaRenk(s, w, h, out mb, out mg, out mr);
            double adim = Math.Max(8, tol / 4.0), uzak = tol * 1.2;
            bool[] bg = new bool[w * h]; Stack<int> st = new Stack<int>();
            Func<int, double> dm = p => { double a = s[p * 4] - mb, b = s[p * 4 + 1] - mg, c = s[p * 4 + 2] - mr; return Math.Sqrt(a * a + b * b + c * c); };
            Action<int> tohum = p => { if (!bg[p] && dm(p) <= tol) { bg[p] = true; st.Push(p); } };
            for (int x = 0; x < w; x++) { tohum(x); tohum((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { tohum(y * w); tohum(y * w + w - 1); }
            int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
            while (st.Count > 0)
            {
                int p = st.Pop(); int x = p % w, y = p / w;
                for (int k = 0; k < 4; k++)
                {
                    int xx = x + dx[k], yy = y + dy[k]; if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                    int q = yy * w + xx; if (bg[q]) continue;
                    double a = s[q * 4] - s[p * 4], b = s[q * 4 + 1] - s[p * 4 + 1], c = s[q * 4 + 2] - s[p * 4 + 2];
                    if (Math.Sqrt(a * a + b * b + c * c) <= adim && dm(q) <= uzak) { bg[q] = true; st.Push(q); }
                }
            }
            bool[] fg = new bool[w * h]; for (int i = 0; i < fg.Length; i++) fg[i] = !bg[i];
            fg = Nesne.DelikDoldur(fg, w, h);
            int[] et; List<Blob> L = Nesne.Etiketle(fg, w, h, out et);
            int en = 0; foreach (Blob b in L) en = Math.Max(en, b.Alan);
            bool[] tut = new bool[L.Count + 1]; foreach (Blob b in L) tut[b.Id] = b.Alan >= en * 0.05;
            for (int i = 0; i < fg.Length; i++) fg[i] = et[i] > 0 && tut[et[i]];
            for (int i = 0; i < daralt; i++) fg = Nesne.Asindir(fg, w, h, 0);
            return fg;
        }

        private static float[] Yumusat(bool[] m, int w, int h, int r)
        {
            float[] a = new float[m.Length]; for (int i = 0; i < a.Length; i++) a[i] = m[i] ? 1f : 0f;
            if (r <= 0) return a;
            for (int tur = 0; tur < 2; tur++)
            {
                float[] t = new float[a.Length];
                Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { float s = 0; int n = 0; for (int i = -r; i <= r; i++) { int xx = x + i; if (xx < 0 || xx >= w) continue; s += a[y * w + xx]; n++; } t[y * w + x] = s / n; } });
                float[] o = new float[a.Length];
                Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { float s = 0; int n = 0; for (int i = -r; i <= r; i++) { int yy = y + i; if (yy < 0 || yy >= h) continue; s += t[yy * w + x]; n++; } o[y * w + x] = s / n; } });
                a = o;
            }
            return a;
        }

        /// <summary>Manzara resmi, kişi resmini tamamen örtecek şekilde (oranı bozulmadan) ölçeklenip ortadan kırpılır.</summary>
        public static byte[] Kapla(byte[] bg, int bw, int bh, int w, int h)
        {
            using (Bitmap b = ImageTools.FromBytes(bg, bw, bh))
            using (Bitmap r = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                double sc = Math.Max((double)w / bw, (double)h / bh);
                int nw = (int)Math.Ceiling(bw * sc), nh = (int)Math.Ceiling(bh * sc);
                using (Graphics g = Graphics.FromImage(r)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(b, new Rectangle((w - nw) / 2, (h - nh) / 2, nw, nh)); }
                int rw, rh; return ImageTools.GetBytes(r, out rw, out rh);
            }
        }

        private void Calistir()
        {
            if (kisi == null) return;
            bool[] fg = Kisi(kisi, W, H, (int)nudTol.Value, (int)nudErode.Value);
            SetImage(picMaske, Nesne.Bmp(fg, W, H));
            if (arka == null) { Info.Text = "Kişi maskesi hazır. Şimdi manzara resmini yükleyin."; return; }
            float[] alfa = Yumusat(fg, W, H, (int)nudFeather.Value);
            byte[] bg = Kapla(arka, AW, AH, W, H), o = new byte[W * H * 4];
            for (int i = 0; i < alfa.Length; i++)
            {
                float a = alfa[i];
                for (int c = 0; c < 3; c++) o[i * 4 + c] = (byte)(kisi[i * 4 + c] * a + bg[i * 4 + c] * (1 - a));
                o[i * 4 + 3] = 255;
            }
            Bitmap bm = ImageTools.FromBytes(o, W, H);
            if (sonBmp != null) sonBmp.Dispose(); sonBmp = (Bitmap)bm.Clone();
            SetImage(picSon, bm);
            Info.Text = "Tamam. Kenarlarda duvar rengi kalırsa \"Kenar daralt\"ı, sert görünürse \"Yumuşatma\"yı artırın; kişi eksik çıkarsa toleransı azaltın.";
        }

        private void Kaydet()
        {
            if (sonBmp == null) { MessageBox.Show("Önce iki resmi de yükleyin."); return; }
            using (SaveFileDialog d = new SaveFileDialog { Filter = "PNG|*.png", FileName = "sonuc.png" })
                if (d.ShowDialog() == DialogResult.OK) sonBmp.Save(d.FileName, ImageFormat.Png);
        }
    }

    // ═════════════════════════ HAFTA 8 - ÖDEV 3 (a: TUZ-BİBER ŞABLONLARI, b: KENAR BOŞLUKLARI) ═════════════════════════
    public class Hafta08_Odev03 : UserControl
    {
        private readonly Panel icerik = new Panel { Dock = DockStyle.Fill };
        private readonly Button btnA = new Button { Text = "3-a) Tuz-biber: 9'luk kare / 5'lik artı şablon", Size = new Size(360, 38), Margin = new Padding(8, 6, 6, 6) };
        private readonly Button btnB = new Button { Text = "3-b) Kenar boşluklarını kapatma + renk aralığı", Size = new Size(380, 38), Margin = new Padding(0, 6, 6, 6) };

        public Hafta08_Odev03()
        {
            BackColor = Theme.Bg;
            FlowLayoutPanel ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, BackColor = Theme.Bg };
            Theme.StylePrimary(btnA); Theme.StylePrimary(btnB);
            btnA.Click += (s, e) => Goster(0); btnB.Click += (s, e) => Goster(1);
            ust.Controls.Add(btnA); ust.Controls.Add(btnB);
            Controls.Add(icerik); Controls.Add(ust);
            Goster(0);
        }

        private void Goster(int k)
        {
            btnA.Enabled = k != 0; btnB.Enabled = k != 1;
            while (icerik.Controls.Count > 0) { Control c = icerik.Controls[0]; icerik.Controls.RemoveAt(0); c.Dispose(); }
            UserControl u = k == 0 ? (UserControl)new Hafta08_Odev03a() : new Hafta08_Odev03b();
            u.Dock = DockStyle.Fill; icerik.Controls.Add(u);
        }
    }

    public class Hafta08_Odev03a : Hafta05Taban
    {
        private readonly PixelBox picGur = new PixelBox(), picKare = new PixelBox(), picArti = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private byte[] orj, gur; private int W, H; private bool eklendi;
        private NumericUpDown nudOran, nudTekrar;

        public Hafta08_Odev03a()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Gürültü %", 80); nudOran = AddNumeric(1, 40, 10, 65);
            AddButton("Tuz-Biber Ekle", (s, e) => Ekle(), 140);
            AddLabel("Tekrar", 55); nudTekrar = AddNumeric(1, 5, 1, 55);
            AddButton("Şablonlarla Temizle", (s, e) => Temizle(), 180);
            TableLayoutPanel t = Izgara(2, 2, 50f, 50f);
            t.Controls.Add(Kart("Tuz-biber gürültülü resim", picGur, null), 0, 0);
            t.Controls.Add(Kart("9'luk KARE şablonla medyan", picKare, null), 1, 0);
            t.Controls.Add(Kart("5'lik ARTI şablonla medyan", picArti, null), 0, 1);
            t.Controls.Add(Kart("Karşılaştırma", metin, null), 1, 1);
            Build(t);
            Info.Text = "Tuz-biberli bir resim yükleyin (Resimler/tuz_biber_kahve.png) ya da temiz resme \"Tuz-Biber Ekle\" ile gürültü ekleyin.";
        }

        private void ResimYukle()
        {
            byte[] b; int w, h; Bitmap bm = Sec(700, out b, out w, out h);
            if (bm == null) return;
            orj = b; gur = (byte[])b.Clone(); W = w; H = h; eklendi = false; SetImage(picGur, bm);
            SetImage(picKare, null); SetImage(picArti, null);
        }

        private void Ekle()
        {
            if (orj == null) { Info.Text = "Önce resim yükleyin."; return; }
            gur = Filtre.TuzBiber(orj, W, H, (double)nudOran.Value, Rnd); eklendi = true;
            SetImage(picGur, ImageTools.FromBytes(gur, W, H));
            Temizle();
        }

        private void Temizle()
        {
            if (gur == null) { Info.Text = "Önce resim yükleyin."; return; }
            byte[] k = gur, a = gur; int n = (int)nudTekrar.Value;
            for (int i = 0; i < n; i++) { k = Nesne.MedyanSablon(k, W, H, 0); a = Nesne.MedyanSablon(a, W, H, 1); }
            SetImage(picKare, ImageTools.FromBytes(k, W, H)); SetImage(picArti, ImageTools.FromBytes(a, W, H));
            int c0 = Nesne.TuzBiberSay(gur, W, H), ck = Nesne.TuzBiberSay(k, W, H), ca = Nesne.TuzBiberSay(a, W, H);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("Şablon uygulama sayısı: {0}", n));
            sb.AppendLine(string.Format("Tuz/biber piksel sayısı:  önce {0}  |  kare {1}  |  artı {2}", c0, ck, ca));
            double pk = 0, pa = 0;
            if (eklendi)
            {
                pk = Filtre.Psnr(orj, k); pa = Filtre.Psnr(orj, a);
                sb.AppendLine(string.Format("PSNR (temiz resme benzerlik, yüksek = iyi):  kare {0:0.0} dB  |  artı {1:0.0} dB", pk, pa));
            }
            bool kareIyi = eklendi ? pk >= pa : ck <= ca;
            sb.AppendLine();
            sb.AppendLine("SONUÇ: " + (kareIyi ? "9'luk KARE şablon" : "5'lik ARTI şablon") + " daha iyi temizledi.");
            sb.AppendLine("Neden: kare şablon 9 komşuya baktığı için art arda gelen tuz/biber noktalarını da çoğunluk oyuyla eler (medyan, en fazla 4 gürültülü komşuya dayanır). Artı şablon 5 komşuya baktığından yoğun gürültüde 2-3 gürültülü piksel medyanı bozabilir, ancak köşeleri ve ince çizgileri biraz daha az bulanıklaştırır.");
            sb.AppendLine("Gürültü seyrekse ikisi de iyidir; yoğun gürültüde kare şablon, ayrıntı korumada artı şablon öne çıkar.");
            metin.Text = sb.ToString();
            Info.Text = kareIyi ? "Kare şablon daha iyi." : "Artı şablon daha iyi.";
        }
    }

    public class Hafta08_Odev03b : Hafta05Taban
    {
        private readonly PixelBox picOrj = new PixelBox(), picOnce = new PixelBox(), picSonra = new PixelBox(), picSon = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private byte[] src; private int W, H;
        private ComboBox cbKaynak, cbIslem, cbSablon;
        private NumericUpDown nudTekrar, rMin, rMax, gMin, gMax, bMin, bMax;

        public Hafta08_Odev03b()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Maske:", 55); cbKaynak = AddCombo2(new[] { "Renk aralığı (R,G,B)", "Kenar haritası (Sobel)" }, 0, 190);
            AddLabel("Şablon:", 60); cbSablon = AddCombo2(Nesne.SablonAd, 0, 190);
            AddLabel("İşlem:", 50); cbIslem = AddCombo2(new[] { "Kapatma (genişlet → daralt)", "Genişletme", "Daraltma", "Açma (daralt → genişlet)" }, 0, 230);
            AddLabel("Tekrar:", 55); nudTekrar = AddNumeric(1, 15, 3, 55);
            AddLabel("R:", 25); rMin = AddNumeric(0, 255, 50, 60); rMax = AddNumeric(0, 255, 120, 60);
            AddLabel("G:", 25); gMin = AddNumeric(0, 255, 0, 60); gMax = AddNumeric(0, 255, 200, 60);
            AddLabel("B:", 25); bMin = AddNumeric(0, 255, 150, 60); bMax = AddNumeric(0, 255, 180, 60);
            EventHandler tetik = (s, e) => Calistir();
            cbKaynak.SelectedIndexChanged += tetik; cbSablon.SelectedIndexChanged += tetik; cbIslem.SelectedIndexChanged += tetik;
            foreach (NumericUpDown n in new[] { nudTekrar, rMin, rMax, gMin, gMax, bMin, bMax }) n.ValueChanged += tetik;

            TableLayoutPanel t = Izgara(2, 2, 50f, 50f);
            t.Controls.Add(Kart("Orijinal", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Maske - önce (boşluklu)", picOnce, null), 1, 0);
            t.Controls.Add(Kart("Maske - sonra (kırmızı = yeni kapanan piksel)", picSonra, null), 0, 1);
            metin.Height = 110;
            t.Controls.Add(Kart("Boşlukları kapatılmış resim", picSon, metin), 1, 1);
            Build(t);
            Info.Text = "Kırık kenarlı bir resim yükleyin (Resimler/kirik_kenarlar.png). Varsayılan renk aralığı: 50<R<120, 0<G<200, 150<B<180.";
        }

        private void ResimYukle()
        {
            byte[] b; int w, h; Bitmap bm = Sec(800, out b, out w, out h);
            if (bm == null) return;
            src = b; W = w; H = h; SetImage(picOrj, bm); Calistir();
        }

        private void Calistir()
        {
            if (src == null) return;
            bool kenarModu = cbKaynak.SelectedIndex == 1;
            bool[] m;
            if (kenarModu) m = Kenar.Ikili(Kenar.Calistir(0, src, W, H));
            else m = Nesne.Aralik(src, W, H, (int)rMin.Value, (int)rMax.Value, (int)gMin.Value, (int)gMax.Value, (int)bMin.Value, (int)bMax.Value);
            int n = (int)nudTekrar.Value;
            bool[] r = Nesne.Uygula(m, W, H, cbIslem.SelectedIndex, cbSablon.SelectedIndex, n);

            byte[] iz = new byte[W * H * 4], son = (byte[])src.Clone();
            Color boya = kenarModu ? Color.Black : Color.FromArgb((int)(rMin.Value + rMax.Value) / 2, (int)(gMin.Value + gMax.Value) / 2, (int)(bMin.Value + bMax.Value) / 2);
            int yeni = 0, silinen = 0;
            for (int i = 0; i < m.Length; i++)
            {
                byte v = (byte)(r[i] ? 255 : 0);
                iz[i * 4] = iz[i * 4 + 1] = iz[i * 4 + 2] = v; iz[i * 4 + 3] = 255;
                if (r[i] && !m[i]) { iz[i * 4] = 0; iz[i * 4 + 1] = 0; iz[i * 4 + 2] = 255; yeni++; son[i * 4] = boya.B; son[i * 4 + 1] = boya.G; son[i * 4 + 2] = boya.R; }
                if (!r[i] && m[i]) { iz[i * 4] = 255; iz[i * 4 + 1] = 128; iz[i * 4 + 2] = 0; silinen++; }
            }
            SetImage(picOnce, Nesne.Bmp(m, W, H));
            SetImage(picSonra, ImageTools.FromBytes(iz, W, H));
            SetImage(picSon, ImageTools.FromBytes(son, W, H));
            int[] e1, e2; int b1 = Nesne.Etiketle(m, W, H, out e1).Count, b2 = Nesne.Etiketle(r, W, H, out e2).Count;
            int p1 = 0, p2 = 0; foreach (bool x in m) if (x) p1++; foreach (bool x in r) if (x) p2++;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("Bağlı parça sayısı:  önce {0}  →  sonra {1}   {2}", b1, b2, b2 < b1 ? "(" + (b1 - b2) + " boşluk kapandı)" : ""));
            sb.AppendLine(string.Format("Maske pikseli:  {0} → {1}   (eklenen {2}, silinen {3})", p1, p2, yeni, silinen));
            sb.AppendLine("Kapatma = n kez genişlet, sonra n kez daralt: boşluk 2n pikselden dar ise kapanır, çizgi kalınlığı değişmez. Çizgi dışındaki yanlış renkli (kırmızı) şerit renk aralığına girmediği için maskeye hiç alınmaz.");
            metin.Text = sb.ToString();
            Info.Text = string.Format("{0} + {1} x{2}: {3} parça → {4} parça.", cbIslem.SelectedItem, cbSablon.SelectedItem, n, b1, b2);
        }
    }

    // ═════════════════════════ HAFTA 8 - ÖDEV 4 (a: PARA SAYMA, b: YAZI / TURA) ═════════════════════════
    public class Hafta08_Odev04 : UserControl
    {
        private readonly Panel icerik = new Panel { Dock = DockStyle.Fill };
        private readonly Button btnA = new Button { Text = "4-a) Para sayma ve toplam tutar", Size = new Size(300, 38), Margin = new Padding(8, 6, 6, 6) };
        private readonly Button btnB = new Button { Text = "4-b) Yazı / Tura tespiti", Size = new Size(260, 38), Margin = new Padding(0, 6, 6, 6) };

        public Hafta08_Odev04()
        {
            BackColor = Theme.Bg;
            FlowLayoutPanel ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, BackColor = Theme.Bg };
            Theme.StylePrimary(btnA); Theme.StylePrimary(btnB);
            btnA.Click += (s, e) => Goster(0); btnB.Click += (s, e) => Goster(1);
            ust.Controls.Add(btnA); ust.Controls.Add(btnB);
            Controls.Add(icerik); Controls.Add(ust);
            Goster(0);
        }

        private void Goster(int k)
        {
            btnA.Enabled = k != 0; btnB.Enabled = k != 1;
            while (icerik.Controls.Count > 0) { Control c = icerik.Controls[0]; icerik.Controls.RemoveAt(0); c.Dispose(); }
            UserControl u = k == 0 ? (UserControl)new Hafta08_Odev04a() : new Hafta08_Odev04b();
            u.Dock = DockStyle.Fill; icerik.Controls.Add(u);
        }
    }

    public abstract class Hafta08ParaTaban : Hafta05Taban
    {
        protected byte[] src; protected int W, H;
        protected List<Madeni> paralar = new List<Madeni>();
        protected bool[] maske; protected int kullanilanEsik;
        protected NumericUpDown nudEsik; protected ComboBox cbBuyuk;
        protected readonly PixelBox picOrj = new PixelBox();
        protected readonly RichTextBox metin = MetinKutusu();

        protected void Ust()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Eşik (0=oto)", 100); nudEsik = AddNumeric(0, 200, 0, 60);
            AddLabel("En büyük para:", 115); cbBuyuk = AddCombo2(new[] { "Otomatik", "1 TL", "50 Kuruş", "25 Kuruş" }, 0, 120);
            nudEsik.ValueChanged += (s, e) => Hesapla(); cbBuyuk.SelectedIndexChanged += (s, e) => Hesapla();
        }

        private void ResimYukle()
        {
            byte[] b; int w, h; Bitmap bm = Sec(1000, out b, out w, out h);
            if (bm == null) return;
            src = b; W = w; H = h; bm.Dispose(); Hesapla();
        }

        protected void Hesapla()
        {
            if (src == null) return;
            int sec = cbBuyuk.SelectedIndex; int enBuyuk = sec == 0 ? -1 : (sec == 1 ? 2 : (sec == 2 ? 1 : 0));
            paralar = Para.Bul(src, W, H, (int)nudEsik.Value, enBuyuk, out kullanilanEsik, out maske);
            Goster();
        }

        protected abstract void Goster();

        protected Bitmap Cizim(Func<Madeni, string> etiket, Func<Madeni, Color> renk)
        {
            Bitmap bm = ImageTools.FromBytes(src, W, H);
            float sc = Math.Max(1f, Math.Min(W, H) / 500f);
            using (Graphics g = Graphics.FromImage(bm))
            using (Font f = new Font("Segoe UI", 9.5f * sc, FontStyle.Bold))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < paralar.Count; i++)
                {
                    Madeni c = paralar[i]; Color col = renk(c);
                    using (Pen p = new Pen(col, 3f * sc)) g.DrawEllipse(p, (float)(c.Cx - c.R), (float)(c.Cy - c.R), (float)(2 * c.R), (float)(2 * c.R));
                    string t = etiket(c); SizeF z = g.MeasureString(t, f);
                    using (SolidBrush bg = new SolidBrush(col)) g.FillRectangle(bg, (float)(c.Cx - z.Width / 2), (float)(c.Cy + c.R + 2), z.Width, z.Height);
                    g.DrawString(t, f, Brushes.White, (float)(c.Cx - z.Width / 2), (float)(c.Cy + c.R + 2));
                }
            }
            return bm;
        }
    }

    public class Hafta08_Odev04a : Hafta08ParaTaban
    {
        private readonly PixelBox picSon = new PixelBox(), picMaske = new PixelBox();

        public Hafta08_Odev04a()
        {
            Ust();
            TableLayoutPanel t = Izgara(2, 2, 58f, 42f);
            t.Controls.Add(Kart("Orijinal fotoğraf", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Bulunan paralar", picSon, null), 1, 0);
            t.Controls.Add(Kart("Maske (kağıt ve gölge atıldı)", picMaske, null), 0, 1);
            t.Controls.Add(Kart("Sayım sonucu", metin, null), 1, 1);
            Build(t);
            Info.Text = "Beyaz kağıt üzerinde 25 kuruş, 50 kuruş ve 1 TL'lik paraların fotoğrafını yükleyin (Resimler/paralar_1.png, paralar_2.png).";
            metin.Text = "YÖNTEM: kağıt rengi (kenar piksellerinin ortancası) çıkarılır, Otsu eşiğiyle paralar ayrılır, delikler doldurulur. Bağlı bileşenlerin sınır kutusundan (x1,x2,y1,y2) çap = (genişlik+yükseklik)/2 bulunur. Gerçek çaplar 25 kr = 20,5 mm, 50 kr = 23,85 mm, 1 TL = 26,15 mm olduğundan çap oranlarıyla tür belirlenir.";
        }

        protected override void Goster()
        {
            SetImage(picOrj, ImageTools.FromBytes(src, W, H));
            SetImage(picMaske, Nesne.Bmp(maske, W, H));
            Color[] renk = { Color.FromArgb(124, 58, 237), Color.FromArgb(234, 88, 12), Color.FromArgb(22, 163, 74) };
            SetImage(picSon, Cizim(c => Para.Kisa[c.Tip], c => renk[c.Tip]));
            int[] n = new int[3]; double top = 0;
            foreach (Madeni c in paralar) { n[c.Tip]++; top += Para.Deger[c.Tip]; }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("TOPLAM {0} PARA,  {1:0.00} TL", paralar.Count, top));
            for (int i = 0; i < 3; i++) sb.AppendLine(string.Format("  {0}: {1} adet x {2:0.00} = {3:0.00} TL", Para.Ad[i], n[i], Para.Deger[i], n[i] * Para.Deger[i]));
            sb.AppendLine();
            sb.AppendLine("Ölçülen çaplar (piksel):");
            for (int i = 0; i < paralar.Count; i++) sb.AppendLine(string.Format("  #{0}: {1:0.0} px  → {2}", i + 1, paralar[i].Cap, Para.Ad[paralar[i].Tip]));
            sb.AppendLine(string.Format("Kullanılan eşik: {0}", kullanilanEsik));
            sb.AppendLine("Not: paralar birbirine değmemeli. Tür tanıma çap oranlarına dayanır; yalnızca tek tür para varsa \"En büyük para\" seçeneğini elle belirleyin.");
            metin.Text = sb.ToString();
            Info.Text = string.Format("{0} para bulundu, toplam {1:0.00} TL.", paralar.Count, top);
        }
    }

    public class Hafta08_Odev04b : Hafta08ParaTaban
    {
        private readonly PixelBox picHist = new PixelBox();
        private bool yaziAzDetay = false;

        public Hafta08_Odev04b()
        {
            Ust();
            AddButton("Yazı ↔ Tura Değiştir", (s, e) => { yaziAzDetay = !yaziAzDetay; Hesapla(); }, 190);
            picOrj.MouseClick += Tikla;
            TableLayoutPanel t = Izgara(2, 2, 58f, 42f);
            t.Controls.Add(Kart("Paralar (mavi = YAZI, kırmızı = TURA) - bir paraya tıklayıp \"yazı\" olduğunu söyleyebilirsiniz", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Paraların histogramları (iç bölge, 16 aralık)", picHist, null), 1, 0);
            Panel p = Kart("Sonuç", metin, null); t.Controls.Add(p, 0, 1); t.SetColumnSpan(p, 2);
            Build(t);
            Info.Text = "Para fotoğrafını yükleyin (Resimler/paralar_1.png). Aynı değerdeki paralar iç bölge histogramlarına göre iki gruba ayrılır.";
            metin.Text = "YÖNTEM: her paranın iç bölgesi (yarıçapın %70'i, kenar yazıları dışarıda) gri seviye histogramına (16 aralık) çevrilir. Aynı değerdeki paralar histogram benzerliğine göre (L1 uzaklık, k-means) iki kümeye ayrılır: aynı yüz benzer histogram verir. Değer rakamı ve yazılarla dolu yüz (yazı) daha çok kenar/ayrıntı içerdiği için ayrıntısı fazla olan küme YAZI sayılır; fotoğrafınızda tersi çıkarsa bir paraya tıklayın ya da \"Yazı ↔ Tura Değiştir\"e basın.";
        }

        private void Tikla(object s, MouseEventArgs e)
        {
            int x, y; if (src == null || !picOrj.TryGetImagePoint(e.Location, out x, out y)) return;
            for (int i = 0; i < paralar.Count; i++)
            {
                Madeni c = paralar[i]; double dx = x - c.Cx, dy = y - c.Cy;
                if (dx * dx + dy * dy <= c.R * c.R)
                {
                    if (c.Yuz != 0) yaziAzDetay = !yaziAzDetay;       // tıklanan para yazı olsun
                    Hesapla(); Info.Text = string.Format("#{0} yazı olarak işaretlendi; diğer paralar buna göre yeniden değerlendirildi.", i + 1);
                    return;
                }
            }
        }

        protected override void Goster()
        {
            Para.YuzBul(paralar, yaziAzDetay);
            Color mavi = Color.FromArgb(37, 99, 235), kirmizi = Color.FromArgb(220, 38, 38);
            SetImage(picOrj, Cizim(c => Para.Kisa[c.Tip] + (c.Yuz == 0 ? " YAZI" : " TURA"), c => c.Yuz == 0 ? mavi : kirmizi));
            SetImage(picHist, Para.HistSayfa(paralar));
            int[,] n = new int[3, 2]; int y0 = 0, t0 = 0;
            foreach (Madeni c in paralar) { n[c.Tip, c.Yuz]++; if (c.Yuz == 0) y0++; else t0++; }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("TOPLAM:  {0} YAZI,  {1} TURA   ({2} para)", y0, t0, paralar.Count));
            for (int i = 0; i < 3; i++) if (n[i, 0] + n[i, 1] > 0) sb.AppendLine(string.Format("  {0}: {1} yazı, {2} tura", Para.Ad[i], n[i, 0], n[i, 1]));
            sb.AppendLine("Kural: " + (yaziAzDetay ? "daha düzgün (az ayrıntılı) yüz = yazı" : "daha çok kenar/ayrıntılı yüz (rakam ve yazılar) = yazı") + ". Grup ayrımı histogramlara dayanır, adlandırma tıklamayla düzeltilebilir.");
            metin.Text = sb.ToString();
            Info.Text = string.Format("{0} yazı, {1} tura.", y0, t0);
        }
    }
}
