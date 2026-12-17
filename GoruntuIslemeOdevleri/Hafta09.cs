#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ ARİTMETİK OPERATÖRLER KÜTÜPHANESİ ═════════════════════════
    // Piksel dizisi: B, G, R, A  (her piksel 4 bayt). n = piksel sayısı (w*h).
    public static class Aritmetik
    {
        public static byte K(double v) { return v < 0 ? (byte)0 : (v > 255 ? (byte)255 : (byte)(v + 0.5)); }

        public static double Ort(byte[] s, int n)
        {
            long t = 0; for (int i = 0; i < n; i++) t += s[i * 4] + s[i * 4 + 1] + s[i * 4 + 2];
            return t / (3.0 * n);
        }

        /// <summary>Ödev 1-a: her kanala sabit değer eklenir, 255'i aşan değerler 255'e sabitlenir.</summary>
        public static byte[] SabitEkle(byte[] s, int n, int d)
        {
            byte[] o = new byte[s.Length];
            Parallel.For(0, n, i => { o[i * 4] = K(s[i * 4] + d); o[i * 4 + 1] = K(s[i * 4 + 1] + d); o[i * 4 + 2] = K(s[i * 4 + 2] + d); o[i * 4 + 3] = 255; });
            return o;
        }

        public static void MinMax(byte[] s, int n, bool dayanikli, out int mn, out int mx)
        {
            int[] h = new int[256]; for (int i = 0; i < n; i++) { h[s[i * 4]]++; h[s[i * 4 + 1]]++; h[s[i * 4 + 2]]++; }
            long toplam = 3L * n, kes = dayanikli ? (long)(toplam * 0.005) : 0, c = 0;
            mn = 0; mx = 255;
            for (int v = 0; v < 256; v++) { c += h[v]; if (c > kes) { mn = v; break; } }
            c = 0; for (int v = 255; v >= 0; v--) { c += h[v]; if (c > kes) { mx = v; break; } }
        }

        /// <summary>Ödev 1-b: en küçük değer → alt, en büyük değer → 255 olacak şekilde doğrusal normalizasyon.</summary>
        public static byte[] Normalize(byte[] s, int n, int alt, bool dayanikli, out int mn, out int mx)
        {
            MinMax(s, n, dayanikli, out mn, out mx);
            double a = mx > mn ? (255.0 - alt) / (mx - mn) : 0; int mn2 = mn;
            byte[] o = new byte[s.Length];
            Parallel.For(0, n, i => { for (int c = 0; c < 3; c++) o[i * 4 + c] = K(alt + (s[i * 4 + c] - mn2) * a); o[i * 4 + 3] = 255; });
            return o;
        }

        public static byte[] Boyutla(byte[] s, int w, int h, int nw, int nh)
        {
            if (w == nw && h == nh) return (byte[])s.Clone();
            byte[] o = new byte[nw * nh * 4];
            Parallel.For(0, nh, y =>
            {
                double fy = (y + 0.5) * h / nh - 0.5; int y0 = (int)Math.Floor(fy); double ty = fy - y0; int ya = Math.Max(0, Math.Min(h - 1, y0)), yb = Math.Max(0, Math.Min(h - 1, y0 + 1));
                for (int x = 0; x < nw; x++)
                {
                    double fx = (x + 0.5) * w / nw - 0.5; int x0 = (int)Math.Floor(fx); double tx = fx - x0; int xa = Math.Max(0, Math.Min(w - 1, x0)), xb = Math.Max(0, Math.Min(w - 1, x0 + 1));
                    for (int c = 0; c < 3; c++)
                    {
                        double v = (s[(ya * w + xa) * 4 + c] * (1 - tx) + s[(ya * w + xb) * 4 + c] * tx) * (1 - ty) + (s[(yb * w + xa) * 4 + c] * (1 - tx) + s[(yb * w + xb) * 4 + c] * tx) * ty;
                        o[(y * nw + x) * 4 + c] = K(v);
                    }
                    o[(y * nw + x) * 4 + 3] = 255;
                }
            });
            return o;
        }

        /// <summary>Ödev 3: a·ka + b·kb (255'i aşan değerler kırpılır).</summary>
        public static byte[] Topla(byte[] a, byte[] b, int n, double ka, double kb)
        {
            byte[] o = new byte[a.Length];
            Parallel.For(0, n, i => { for (int c = 0; c < 3; c++) o[i * 4 + c] = K(a[i * 4 + c] * ka + b[i * 4 + c] * kb); o[i * 4 + 3] = 255; });
            return o;
        }

        /// <summary>Ödev 3-c: iki resim kendi değerleriyle toplanır (taşma olabilir), sonra Normalizasyon ile 0-255'e sıkıştırılır.</summary>
        public static byte[] ToplaNormalize(byte[] a, byte[] b, int n, out int mn, out int mx)
        {
            int[] t = new int[n * 3]; mn = int.MaxValue; mx = int.MinValue;
            for (int i = 0; i < n; i++) for (int c = 0; c < 3; c++) { int v = a[i * 4 + c] + b[i * 4 + c]; t[i * 3 + c] = v; if (v < mn) mn = v; if (v > mx) mx = v; }
            double k = mx > mn ? 255.0 / (mx - mn) : 0; int mn2 = mn;
            byte[] o = new byte[a.Length];
            for (int i = 0; i < n; i++) { for (int c = 0; c < 3; c++) o[i * 4 + c] = K((t[i * 3 + c] - mn2) * k); o[i * 4 + 3] = 255; }
            return o;
        }

        public static double Doygun(byte[] s, int n) { long c = 0; for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) if (s[i * 4 + k] >= 255) c++; return 100.0 * c / (3.0 * n); }

        public static double Kontrast(byte[] s, int n)
        {
            double m = 0, q = 0;
            for (int i = 0; i < n; i++) { double g = 0.299 * s[i * 4 + 2] + 0.587 * s[i * 4 + 1] + 0.114 * s[i * 4]; m += g; q += g * g; }
            m /= n; return Math.Sqrt(Math.Max(0, q / n - m * m));
        }

        public static byte[] Gri(byte[] s, int n)
        {
            byte[] g = new byte[n];
            for (int i = 0; i < n; i++) g[i] = K(0.299 * s[i * 4 + 2] + 0.587 * s[i * 4 + 1] + 0.114 * s[i * 4]);
            return g;
        }

        public static byte[] GridenRenkli(byte[] g, int n)
        {
            byte[] o = new byte[n * 4]; for (int i = 0; i < n; i++) { o[i * 4] = o[i * 4 + 1] = o[i * 4 + 2] = g[i]; o[i * 4 + 3] = 255; }
            return o;
        }

        public static byte[] BoolRenkli(bool[] m, int n, bool trueSiyah)
        {
            byte[] o = new byte[n * 4];
            for (int i = 0; i < n; i++) { byte v = (byte)((m[i] ^ trueSiyah) ? 255 : 0); o[i * 4] = o[i * 4 + 1] = o[i * 4 + 2] = v; o[i * 4 + 3] = 255; }
            return o;
        }

        // ───────── Kutu bulanıklığı (integral görüntü) ─────────
        public static float[] Kutu(float[] a, int w, int h, int r)
        {
            double[] I = new double[(w + 1) * (h + 1)];
            for (int y = 0; y < h; y++) { double sat = 0; for (int x = 0; x < w; x++) { sat += a[y * w + x]; I[(y + 1) * (w + 1) + x + 1] = I[y * (w + 1) + x + 1] + sat; } }
            float[] o = new float[a.Length];
            Parallel.For(0, h, y =>
            {
                int y0 = Math.Max(0, y - r), y1 = Math.Min(h - 1, y + r);
                for (int x = 0; x < w; x++)
                {
                    int x0 = Math.Max(0, x - r), x1 = Math.Min(w - 1, x + r);
                    double t = I[(y1 + 1) * (w + 1) + x1 + 1] - I[y0 * (w + 1) + x1 + 1] - I[(y1 + 1) * (w + 1) + x0] + I[y0 * (w + 1) + x0];
                    o[y * w + x] = (float)(t / ((x1 - x0 + 1) * (y1 - y0 + 1)));
                }
            });
            return o;
        }

        // ───────── Zemin (ışık) tahmini: gri maksimum filtre + bulanıklık ─────────
        /// <summary>Kağıdın boş hâlinin parlaklığı tahmin edilir: yazı çizgileri koyu olduğu için yerel en büyük değer kağıt rengini verir.</summary>
        public static float[] ZeminTahmin(byte[] g, int w, int h, int r)
        {
            float[] t = new float[w * h], m = new float[w * h];
            Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { int mx = 0; for (int i = Math.Max(0, x - r); i <= Math.Min(w - 1, x + r); i++) mx = Math.Max(mx, g[y * w + i]); t[y * w + x] = mx; } });
            Parallel.For(0, h, y => { int y0 = Math.Max(0, y - r), y1 = Math.Min(h - 1, y + r); for (int x = 0; x < w; x++) { float mx = 0; for (int j = y0; j <= y1; j++) mx = Math.Max(mx, t[j * w + x]); m[y * w + x] = mx; } });
            m = Kutu(m, w, h, Math.Max(1, r / 2)); m = Kutu(m, w, h, Math.Max(1, r / 2));
            return m;
        }

        public static byte[] Bol(byte[] g, float[] bg, int n)
        {
            byte[] o = new byte[n];
            for (int i = 0; i < n; i++) o[i] = K(g[i] / Math.Max(1f, bg[i]) * 255.0);
            return o;
        }

        public static byte[] Cikar(byte[] g, float[] bg, int n)
        {
            byte[] o = new byte[n];
            for (int i = 0; i < n; i++) o[i] = K(g[i] - bg[i] + 255.0);          // kağıt beyaz kalır, yazı koyulaşır
            return o;
        }

        public static byte[] Gamma(byte[] g, double gm)
        {
            byte[] lut = new byte[256]; for (int i = 0; i < 256; i++) lut[i] = K(255.0 * Math.Pow(i / 255.0, gm));
            byte[] o = new byte[g.Length]; for (int i = 0; i < g.Length; i++) o[i] = lut[g[i]];
            return o;
        }

        /// <summary>Sauvola yerel eşik: T = m·(1 + k·(s/128 − 1)). Gri değer T'den küçükse piksel yazıdır (true).</summary>
        public static bool[] Sauvola(byte[] g, int w, int h, int pencere, double k)
        {
            int r = Math.Max(1, pencere / 2);
            double[] I = new double[(w + 1) * (h + 1)], Q = new double[(w + 1) * (h + 1)];
            for (int y = 0; y < h; y++) { double s = 0, q = 0; for (int x = 0; x < w; x++) { double v = g[y * w + x]; s += v; q += v * v; I[(y + 1) * (w + 1) + x + 1] = I[y * (w + 1) + x + 1] + s; Q[(y + 1) * (w + 1) + x + 1] = Q[y * (w + 1) + x + 1] + q; } }
            bool[] o = new bool[w * h];
            Parallel.For(0, h, y =>
            {
                int y0 = Math.Max(0, y - r), y1 = Math.Min(h - 1, y + r);
                for (int x = 0; x < w; x++)
                {
                    int x0 = Math.Max(0, x - r), x1 = Math.Min(w - 1, x + r); double cnt = (x1 - x0 + 1) * (y1 - y0 + 1);
                    double s = I[(y1 + 1) * (w + 1) + x1 + 1] - I[y0 * (w + 1) + x1 + 1] - I[(y1 + 1) * (w + 1) + x0] + I[y0 * (w + 1) + x0];
                    double q = Q[(y1 + 1) * (w + 1) + x1 + 1] - Q[y0 * (w + 1) + x1 + 1] - Q[(y1 + 1) * (w + 1) + x0] + Q[y0 * (w + 1) + x0];
                    double m = s / cnt, sd = Math.Sqrt(Math.Max(0, q / cnt - m * m));
                    o[y * w + x] = g[y * w + x] < m * (1 + k * (sd / 128.0 - 1));
                }
            });
            return o;
        }

        /// <summary>Gri resmi Otsu eşiğiyle yazı maskesine çevirir (koyu = yazı).</summary>
        public static bool[] OtsuYazi(byte[] g, out int esik)
        {
            esik = Nesne.OtsuEsik(g); int e = esik;
            bool[] m = new bool[g.Length]; for (int i = 0; i < m.Length; i++) m[i] = g[i] <= e; return m;
        }

        public static bool[] KucukTemizle(bool[] m, int w, int h, int minAlan)
        {
            int[] et; List<Blob> L = Nesne.Etiketle(m, w, h, out et);
            bool[] tut = new bool[L.Count + 1]; foreach (Blob b in L) tut[b.Id] = b.Alan >= minAlan;
            bool[] o = new bool[m.Length]; for (int i = 0; i < o.Length; i++) o[i] = et[i] > 0 && tut[et[i]];
            return o;
        }

        /// <summary>Otsu ayrışma ölçüsü η = σ²_sınıflararası / σ²_toplam (0-1, yüksek = iki sınıf net ayrılıyor).</summary>
        public static double Ayrisma(byte[] g)
        {
            int[] h = new int[256]; foreach (byte b in g) h[b]++;
            double top = g.Length, sum = 0, mt; for (int i = 0; i < 256; i++) sum += i * h[i]; mt = sum / top;
            double vt = 0; for (int i = 0; i < 256; i++) vt += h[i] * (i - mt) * (i - mt); vt /= top;
            double wB = 0, sB = 0, best = 0;
            for (int t = 0; t < 255; t++)
            {
                wB += h[t]; sB += t * h[t]; if (wB == 0 || wB == top) continue;
                double mB = sB / wB, mF = (sum - sB) / (top - wB), v = (wB / top) * ((top - wB) / top) * (mB - mF) * (mB - mF);
                if (v > best) best = v;
            }
            return vt > 0 ? best / vt : 0;
        }
    }

    // ═════════════════════════ ARKA PLAN ÇIKARMA (IŞIĞA DAYANIKLI) ═════════════════════════
    public static class Arka
    {
        /// <summary>
        /// Arka plan (boş bant) ile anlık kare karşılaştırılır. Işık değişince tüm piksellerin parlaklığı ORANSAL değişir; bu yüzden
        /// fark yerine ORAN r = kare / arka plan kullanılır. Genel ışık kazancı (ortanca) ve yerel ışık alanı (ürün dışındaki
        /// piksellerden bulanıklıkla) bulunup oran bunlara bölünür; geriye yalnız ürünün oluşturduğu sapma kalır.
        /// </summary>
        public static bool[] Cikar(byte[] bg, byte[] cur, int w, int h, double oranEsik, int mutlak, bool yerel, out float[] isik, out double kazanc)
        {
            int n = w * h; byte[] gb = Aritmetik.Gri(bg, n), gc = Aritmetik.Gri(cur, n);
            float[] r = new float[n]; int[] hist = new int[512];
            for (int i = 0; i < n; i++) { r[i] = (gc[i] + 6f) / (gb[i] + 6f); hist[Math.Min(511, (int)(r[i] * 100))]++; }
            int acc = 0, med = 100; for (int i = 0; i < 512; i++) { acc += hist[i]; if (acc >= n / 2) { med = i; break; } }
            kazanc = med / 100.0; if (kazanc < 0.01) kazanc = 0.01;
            isik = new float[n]; for (int i = 0; i < n; i++) isik[i] = (float)kazanc;
            if (yerel)
            {
                // Işık değişimi yavaş ve düzgündür: log(oran) bir DÜZLEMLE (a + b·x + c·y) modellenir. Düzlem, ürün pikselleri (aykırı değerler)
                // dışlanarak yinelemeli en küçük kareler ile bulunur; böylece ürün büyük olsa da ışık tahmini bozulmaz.
                float[] lr = new float[n]; for (int i = 0; i < n; i++) lr[i] = (float)Math.Log(r[i]);
                double[] P = { Math.Log(kazanc), 0, 0 }; double tol = 0.5;
                for (int it = 0; it < 8; it++)
                {
                    double[,] A = new double[3, 4];
                    for (int y = 0; y < h; y += 2)
                        for (int x = 0; x < w; x += 2)
                        {
                            int i = y * w + x; double px = 2.0 * x / w - 1, py = 2.0 * y / h - 1, res = lr[i] - (P[0] + P[1] * px + P[2] * py);
                            if (Math.Abs(res) > tol) continue;
                            double[] v = { 1, px, py };
                            for (int a1 = 0; a1 < 3; a1++) { for (int b1 = 0; b1 < 3; b1++) A[a1, b1] += v[a1] * v[b1]; A[a1, 3] += v[a1] * lr[i]; }
                        }
                    double[] q = Coz3(A); if (q != null) P = q;
                    tol = Math.Max(oranEsik * 0.8, tol * 0.6);
                }
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) isik[y * w + x] = (float)Math.Exp(P[0] + P[1] * (2.0 * x / w - 1) + P[2] * (2.0 * y / h - 1));
            }
            bool[] m = new bool[n];
            for (int i = 0; i < n; i++) m[i] = Math.Abs(r[i] / isik[i] - 1) > oranEsik && Math.Abs(gc[i] - isik[i] * gb[i]) > mutlak;
            m = Nesne.Asindir(m, w, h, 0); m = Nesne.Genislet(m, w, h, 0);
            m = Nesne.Genislet(m, w, h, 0); m = Nesne.Asindir(m, w, h, 0);
            return m;
        }

        private static double[] Coz3(double[,] A)
        {
            for (int c = 0; c < 3; c++)
            {
                int p = c; for (int r = c + 1; r < 3; r++) if (Math.Abs(A[r, c]) > Math.Abs(A[p, c])) p = r;
                if (Math.Abs(A[p, c]) < 1e-12) return null;
                for (int k = 0; k < 4; k++) { double t = A[c, k]; A[c, k] = A[p, k]; A[p, k] = t; }
                for (int r = 0; r < 3; r++) { if (r == c) continue; double f = A[r, c] / A[c, c]; for (int k = c; k < 4; k++) A[r, k] -= f * A[c, k]; }
            }
            return new[] { A[0, 3] / A[0, 0], A[1, 3] / A[1, 1], A[2, 3] / A[2, 2] };
        }

        /// <summary>Karşılaştırma için basit çıkarma: |kare − arka plan| > eşik (ışık değişince bozulur).</summary>
        public static bool[] Basit(byte[] bg, byte[] cur, int w, int h, int esik)
        {
            int n = w * h; byte[] gb = Aritmetik.Gri(bg, n), gc = Aritmetik.Gri(cur, n); bool[] m = new bool[n];
            for (int i = 0; i < n; i++) m[i] = Math.Abs(gc[i] - gb[i]) > esik;
            m = Nesne.Asindir(m, w, h, 0); m = Nesne.Genislet(m, w, h, 0); return m;
        }

        /// <summary>Hareket algılama: iki gri kare arasındaki fark.</summary>
        public static bool[] Fark(byte[] a, byte[] b, int w, int h, int esik, int acma)
        {
            bool[] m = new bool[w * h]; for (int i = 0; i < m.Length; i++) m[i] = Math.Abs(a[i] - b[i]) > esik;
            for (int k = 0; k < acma; k++) m = Nesne.Asindir(m, w, h, 0);
            for (int k = 0; k < acma; k++) m = Nesne.Genislet(m, w, h, 0);
            return m;
        }
    }

    // ═════════════════════════ DEMO SAHNE (kamera olmadan deney ortamı) ═════════════════════════
    public class DemoSahne
    {
        public const int W = 320, H = 240;
        public int Mod;                          // 0 dış mekan, 1 üretim bandı, 2 gece, 3 yazılı kağıt
        public bool Insan = true, Arac, Sinek, Agac = true, Nesne;
        public double Isik = 1.0, Gurultu;
        public bool IsikDegisir;
        private byte[][] taban = new byte[4][];
        private readonly List<int[]> yaprak = new List<int[]>();

        public DemoSahne()
        {
            Random r = new Random(5);
            for (int i = 0; i < 90; i++) { double a = r.NextDouble() * Math.PI * 2, d = Math.Sqrt(r.NextDouble()); yaprak.Add(new[] { (int)(Math.Cos(a) * d * 40), (int)(Math.Sin(a) * d * 30), r.Next(3, 6) }); }
        }

        private static void Dik(byte[] f, int x, int y, int w, int h, int R, int G, int B)
        {
            for (int j = Math.Max(0, y); j < Math.Min(H, y + h); j++) for (int i = Math.Max(0, x); i < Math.Min(W, x + w); i++) { int p = (j * W + i) * 4; f[p] = (byte)B; f[p + 1] = (byte)G; f[p + 2] = (byte)R; f[p + 3] = 255; }
        }

        private static void Daire(byte[] f, int cx, int cy, int rr, int R, int G, int B)
        {
            for (int j = cy - rr; j <= cy + rr; j++) for (int i = cx - rr; i <= cx + rr; i++)
                {
                    if (i < 0 || j < 0 || i >= W || j >= H || (i - cx) * (i - cx) + (j - cy) * (j - cy) > rr * rr) continue;
                    int p = (j * W + i) * 4; f[p] = (byte)B; f[p + 1] = (byte)G; f[p + 2] = (byte)R; f[p + 3] = 255;
                }
        }

        private byte[] Taban(int m)
        {
            if (taban[m] != null) return taban[m];
            byte[] f = new byte[W * H * 4]; Random r = new Random(11 + m);
            if (m == 1)           // bant
            {
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int v = 138 + (int)(5 * Math.Sin(x / 6.0)) + (int)(3 * Math.Sin(y / 4.0)); int p = (y * W + x) * 4; f[p] = (byte)(v - 6); f[p + 1] = (byte)(v - 2); f[p + 2] = (byte)v; f[p + 3] = 255; }
            }
            else if (m == 3)      // kağıt
            {
                Dik(f, 0, 0, W, H, 228, 228, 222);
                for (int satir = 0; satir < 11; satir++)
                {
                    int x = 22, y = 20 + satir * 19;
                    while (x < W - 40) { int len = r.Next(14, 46); Dik(f, x, y, len, 6, 45, 45, 50); x += len + 7; }
                }
            }
            else                  // dış mekan / gece
            {
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                    {
                        int R, G, B;
                        if (y < 110) { double t = y / 110.0; R = (int)(135 + 65 * t); G = (int)(190 + 35 * t); B = (int)(235 + 5 * t); }
                        else if (y < 150) { R = 95; G = 145; B = 75; }
                        else if (y < 205) { R = 112; G = 112; B = 118; }
                        else { R = 88; G = 138; B = 70; }
                        int nz = r.Next(-4, 5); int p = (y * W + x) * 4; f[p] = (byte)Math.Max(0, Math.Min(255, B + nz)); f[p + 1] = (byte)Math.Max(0, Math.Min(255, G + nz)); f[p + 2] = (byte)Math.Max(0, Math.Min(255, R + nz)); f[p + 3] = 255;
                    }
                Dik(f, 215, 60, 85, 60, 165, 152, 140);
                for (int a = 0; a < 3; a++) for (int b = 0; b < 2; b++) Dik(f, 225 + a * 26, 70 + b * 26, 14, 16, 70, 100, 140);
            }
            taban[m] = f; return f;
        }

        public byte[] Uret(int t)
        {
            byte[] f = (byte[])Taban(Mod).Clone(); Random r = new Random(t * 7919 + 3);
            if (Mod == 0 || Mod == 2)
            {
                if (Agac)
                {
                    Dik(f, 52, 105, 10, 50, 101, 67, 33);
                    foreach (int[] l in yaprak) Daire(f, 57 + l[0] + r.Next(-3, 4), 90 + l[1] + r.Next(-3, 4), l[2], 34, 120 + (l[0] & 15), 40);
                }
                if (Sinek) for (int k = 0; k < 6; k++) { int x = (int)(130 + k * 25 + 12 * Math.Sin(t * 0.7 + k * 2) + r.Next(-2, 3)), y = (int)(60 + k * 12 + 10 * Math.Cos(t * 0.9 + k) + r.Next(-2, 3)); Dik(f, x, y, 2, 2, 25, 25, 25); }
                if (Arac) { int cx = W + 60 - ((t * 3) % 520); Dik(f, cx, 172, 58, 20, 200, 40, 40); Dik(f, cx + 12, 160, 32, 14, 190, 215, 235); Daire(f, cx + 12, 192, 6, 25, 25, 25); Daire(f, cx + 46, 192, 6, 25, 25, 25); }
                if (Insan)
                {
                    int px = (t * 2) % 400 - 40, sw = (int)(5 * Math.Sin(t * 0.5));
                    Daire(f, px + 7, 150, 7, 235, 190, 160); Dik(f, px, 157, 14, 24, 40, 70, 180);
                    Dik(f, px + 1 + sw, 181, 5, 18, 50, 50, 70); Dik(f, px + 8 - sw, 181, 5, 18, 50, 50, 70);
                }
            }
            else if (Mod == 1 && Nesne)
            {
                int ox = (int)(14 * Math.Sin(t / 25.0)), sh = 6;
                Daire(f, 100 + ox + sh, 110 + sh, 24, 100, 100, 100); Dik(f, 124 + ox + sh, 108 + sh, 100, 6, 100, 100, 100);
                Daire(f, 100 + ox, 110, 24, 225, 70, 45); Dik(f, 124 + ox, 108, 100, 6, 225, 70, 45);
                Dik(f, 180 + ox + sh, 170 + sh, 50, 36, 100, 100, 100); Dik(f, 180 + ox, 170, 50, 36, 40, 120, 220);
            }
            // ışık: genel kazanç + yerel (yatay/dikey) gölge + gürültü
            double gain = Isik * (IsikDegisir ? 1.0 + 0.45 * Math.Sin(t * 0.06) : 1.0), gx = IsikDegisir ? 0.5 * Math.Sin(t * 0.04) : (Mod == 1 || Mod == 3 ? -0.35 : 0);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double L = gain * (1 + gx * (x / (double)W - 0.5) - 0.2 * (y / (double)H - 0.5)); int p = (y * W + x) * 4;
                    double nz = Gurultu > 0 ? (r.NextDouble() + r.NextDouble() + r.NextDouble() - 1.5) * Gurultu * 2 : 0;
                    for (int c = 0; c < 3; c++) f[p + c] = Aritmetik.K(f[p + c] * L + nz);
                }
            return f;
        }
    }

    // ═════════════════════════ KAMERA KAYNAKLARI ═════════════════════════
    // USB / dahili kamera: avicap32 (Windows'ta ek paket gerektirmez). Telefon: IP Webcam / DroidCam gibi uygulamaların http adresi.
    public class WebKamera : IDisposable
    {
        [DllImport("avicap32.dll", EntryPoint = "capCreateCaptureWindowA")]
        private static extern IntPtr capCreateCaptureWindowA(string ad, int stil, int x, int y, int w, int h, IntPtr ebeveyn, int id);
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h, int msg, int wp, int lp);
        [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr h);
        private IntPtr cap = IntPtr.Zero;

        public bool Ac(Control ebeveyn)
        {
            try
            {
                cap = capCreateCaptureWindowA("kamera", 0x40000000, 0, 0, 320, 240, ebeveyn.Handle, 0);       // WS_CHILD (görünmez)
                if (cap == IntPtr.Zero) return false;
                if (SendMessage(cap, 0x40A, 0, 0) == IntPtr.Zero) { DestroyWindow(cap); cap = IntPtr.Zero; return false; }   // WM_CAP_DRIVER_CONNECT
                return true;
            }
            catch (Exception) { cap = IntPtr.Zero; return false; }
        }

        public Bitmap Al()
        {
            if (cap == IntPtr.Zero) return null;
            SendMessage(cap, 0x43D, 0, 0);          // WM_CAP_GRAB_FRAME_NOSTOP
            SendMessage(cap, 0x41E, 0, 0);          // WM_CAP_EDIT_COPY (panoya)
            IDataObject d = Clipboard.GetDataObject();
            if (d == null || !d.GetDataPresent(DataFormats.Bitmap)) return null;
            return d.GetData(DataFormats.Bitmap) as Bitmap;
        }

        public void Dispose()
        {
            try { if (cap != IntPtr.Zero) { SendMessage(cap, 0x40B, 0, 0); DestroyWindow(cap); } } catch (Exception) { }
            cap = IntPtr.Zero;
        }
    }

    public static class Telefon
    {
        public static Bitmap Al(string url)
        {
            HttpWebRequest rq = (HttpWebRequest)WebRequest.Create(url); rq.Timeout = 2500; rq.ReadWriteTimeout = 2500;
            using (WebResponse rs = rq.GetResponse())
            using (Stream st = rs.GetResponseStream())
            using (MemoryStream ms = new MemoryStream())
            {
                st.CopyTo(ms); ms.Position = 0;
                using (Bitmap b = new Bitmap(ms)) return new Bitmap(b);
            }
        }
    }

    // ═════════════════════════ FFT (Araştırma 2) ═════════════════════════
    public static class Fft
    {
        public static void Bir(double[] re, double[] im, bool ters)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++) { int bit = n >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit; if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; } }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = 2 * Math.PI / len * (ters ? 1 : -1), wr = Math.Cos(ang), wi = Math.Sin(ang);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1, ci = 0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = i + k + len / 2; double tr = re[b] * cr - im[b] * ci, ti = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - tr; im[b] = im[a] - ti; re[a] += tr; im[a] += ti;
                        double nr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = nr;
                    }
                }
            }
            if (ters) for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
        }

        /// <summary>n x n (2'nin kuvveti) karmaşık dizi üzerinde 2 boyutlu FFT (önce satırlar, sonra sütunlar).</summary>
        public static void Iki(double[] re, double[] im, int n, bool ters)
        {
            double[] r = new double[n], m = new double[n];
            for (int y = 0; y < n; y++) { Array.Copy(re, y * n, r, 0, n); Array.Copy(im, y * n, m, 0, n); Bir(r, m, ters); Array.Copy(r, 0, re, y * n, n); Array.Copy(m, 0, im, y * n, n); }
            for (int x = 0; x < n; x++)
            {
                for (int y = 0; y < n; y++) { r[y] = re[y * n + x]; m[y] = im[y * n + x]; }
                Bir(r, m, ters);
                for (int y = 0; y < n; y++) { re[y * n + x] = r[y]; im[y * n + x] = m[y]; }
            }
        }

        public static void Kaydir(double[] a, int n)           // fftshift: sıfır frekans merkeze
        {
            for (int y = 0; y < n / 2; y++) for (int x = 0; x < n; x++)
                {
                    int x2 = (x + n / 2) % n, y2 = y + n / 2; double t = a[y * n + x]; a[y * n + x] = a[y2 * n + x2]; a[y2 * n + x2] = t;
                }
        }
    }

    // ═════════════════════════ SÜRGÜ SATIRI (Trackbar + etiket) ═════════════════════════
    public class SurguSatir : Panel
    {
        public readonly TrackBar Tb = new TrackBar();
        private readonly Label lb = new Label();
        private readonly string ad; private readonly double bol; private readonly string ek;
        public event EventHandler Degisti;

        public SurguSatir(string ad, int min, int max, int deger, double bol, string ek)
        {
            this.ad = ad; this.bol = bol; this.ek = ek;
            Height = 38; Dock = DockStyle.Top; BackColor = Color.White;
            lb.Dock = DockStyle.Left; lb.Width = 230; lb.TextAlign = ContentAlignment.MiddleLeft; lb.Font = Theme.F(10f, FontStyle.Bold); lb.ForeColor = Theme.Text;
            Tb.Dock = DockStyle.Fill; Tb.Minimum = min; Tb.Maximum = max; Tb.Value = Math.Max(min, Math.Min(max, deger)); Tb.TickStyle = TickStyle.None; Tb.AutoSize = false; Tb.Height = 30;
            Tb.ValueChanged += (s, e) => { Etiket(); if (Degisti != null) Degisti(this, EventArgs.Empty); };
            Controls.Add(Tb); Controls.Add(lb); Etiket();
        }

        public SurguSatir(string ad, int min, int max, int deger) : this(ad, min, max, deger, 1, "") { }
        private void Etiket() { lb.Text = ad + ": " + (Tb.Value / bol).ToString(bol == 1 ? "0" : "0.0#") + ek; }
        public static Panel Kutu(params SurguSatir[] r)
        {
            Panel p = new Panel { Height = 38 * r.Length, BackColor = Color.White };
            for (int i = r.Length - 1; i >= 0; i--) p.Controls.Add(r[i]);
            return p;
        }

        public int Deger { get { return Tb.Value; } set { Tb.Value = Math.Max(Tb.Minimum, Math.Min(Tb.Maximum, value)); } }
        public double Oran { get { return Tb.Value / bol; } }
    }

    // ═════════════════════════ VİDEO / KAMERA TABANI ═════════════════════════
    // Kaynaklar: 0 Demo sahne (kamera gerektirmez), 1 Kamera (USB/dahili), 2 Telefon (http adresi), 3 Resim dosyaları.
    public abstract class Hafta09Video : Hafta05Taban
    {
        protected byte[] Kare; protected int W, H, Sira;
        protected readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer { Interval = 70 };
        protected ComboBox cbKaynak; protected TextBox txtUrl; protected Button btnBasla;
        protected readonly DemoSahne Demo = new DemoSahne();
        private WebKamera kam; private readonly List<byte[]> dosya = new List<byte[]>(); private int dw, dh, dsira;
        protected bool Dogrudan;      // kaynak değişince otomatik başlat
        protected int Kaynak { get { return cbKaynak == null ? 0 : cbKaynak.SelectedIndex; } }

        protected void KaynakKur(int demoMod, int varsayilan)
        {
            Demo.Mod = demoMod;
            AddLabel("Kaynak:", 62);
            cbKaynak = AddCombo2(new[] { "Demo sahne", "Kamera (USB/dahili)", "Telefon (IP adresi)", "Resim dosyaları" }, varsayilan, 175);
            txtUrl = new TextBox { Width = 230, Font = Theme.F(10.5f), Text = "http://192.168.1.20:8080/shot.jpg", Margin = new Padding(0, 10, 10, 6), Visible = false };
            Bar.Controls.Add(txtUrl);
            AddButton("Dosya Seç", (s, e) => DosyaSec(), 105);
            btnBasla = AddButton("Durdur", (s, e) => { if (tm.Enabled) Durdur(); else Baslat(); }, 95);
            tm.Tick += (s, e) => Tik();
            cbKaynak.SelectedIndexChanged += (s, e) => { txtUrl.Visible = cbKaynak.SelectedIndex == 2; Durdur(); KaynakDegisti(); if (cbKaynak.SelectedIndex == 3 && dosya.Count == 0) DosyaSec(); else Baslat(); };
        }

        protected virtual void KaynakDegisti() { Sira = 0; Kare = null; }
        protected virtual void Isle(byte[] s) { }

        protected void Baslat()
        {
            if (cbKaynak.SelectedIndex == 1 && kam == null)
            {
                kam = new WebKamera();
                if (!kam.Ac(this)) { kam.Dispose(); kam = null; Info.Text = "Kamera açılamadı (sürücü yok ya da başka program kullanıyor). Demo sahne, Telefon veya Resim dosyaları kaynağını deneyin."; return; }
            }
            btnBasla.Text = "Durdur"; tm.Start();
        }

        protected void Durdur() { tm.Stop(); if (btnBasla != null) btnBasla.Text = "Başlat"; if (kam != null && cbKaynak.SelectedIndex != 1) { kam.Dispose(); kam = null; } }

        private void DosyaSec()
        {
            using (OpenFileDialog d = new OpenFileDialog { Multiselect = true, Filter = "Resimler|*.png;*.jpg;*.jpeg;*.bmp", Title = "Resim(ler) seçin (sıralı kare gibi oynatılır)" })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                Durdur(); dosya.Clear(); dsira = 0;
                foreach (string yol in d.FileNames)
                {
                    using (Bitmap b = Nesne.Oku(yol, 640))
                    {
                        int w, h; byte[] s = ImageTools.GetBytes(b, out w, out h);
                        if (dosya.Count == 0) { dw = w; dh = h; } else s = Aritmetik.Boyutla(s, w, h, dw, dh);
                        dosya.Add(s);
                    }
                }
                cbKaynak.SelectedIndex = 3; KaynakDegisti(); Baslat();
            }
        }

        private void Tik()
        {
            try
            {
                byte[] f; int w, h;
                switch (Kaynak)
                {
                    case 0:
                        Demo.Mod = DemoModu; f = Demo.Uret(Sira); w = DemoSahne.W; h = DemoSahne.H; break;
                    case 1:
                        using (Bitmap b = kam == null ? null : kam.Al())
                        {
                            if (b == null) { Info.Text = "Kameradan kare alınamadı."; return; }
                            int bw, bh; byte[] s = ImageTools.GetBytes(b, out bw, out bh); w = 320; h = 240; f = Aritmetik.Boyutla(s, bw, bh, w, h);
                        }
                        break;
                    case 2:
                        using (Bitmap b = Telefon.Al(txtUrl.Text))
                        {
                            int bw, bh; byte[] s = ImageTools.GetBytes(b, out bw, out bh);
                            double sc = Math.Min(1.0, 480.0 / Math.Max(bw, bh)); w = Math.Max(1, (int)(bw * sc)); h = Math.Max(1, (int)(bh * sc)); f = Aritmetik.Boyutla(s, bw, bh, w, h);
                        }
                        break;
                    default:
                        if (dosya.Count == 0) { Durdur(); return; }
                        f = (byte[])dosya[dsira].Clone(); w = dw; h = dh;
                        dsira++; if (dsira >= dosya.Count) { dsira = 0; if (dosya.Count <= 2) { tm.Stop(); btnBasla.Text = "Başlat"; } }
                        else if (dosya.Count == 1) { tm.Stop(); btnBasla.Text = "Başlat"; }
                        break;
                }
                Kare = f; W = w; H = h;
                Isle(f); Sira++;
            }
            catch (Exception ex) { Durdur(); Info.Text = "Kaynak hatası: " + ex.Message; }
        }

        protected virtual int DemoModu { get { return Demo.Mod; } }

        protected void Yenile() { if (Kare != null) Isle(Kare); }
        protected byte[] Yakala() { return Kare == null ? null : (byte[])Kare.Clone(); }

        protected static void Goster(PixelBox pb, byte[] s, int w, int h) { SetImage(pb, ImageTools.FromBytes(s, w, h)); }

        protected static Panel SurguKutu(params SurguSatir[] r)
        {
            Panel p = new Panel { Height = 38 * r.Length, BackColor = Color.White };
            for (int i = r.Length - 1; i >= 0; i--) p.Controls.Add(r[i]);
            return p;
        }

        protected static void Arti(Graphics g, double x, double y, Color c, float boyut, float kalin)
        {
            using (Pen p = new Pen(c, kalin)) { g.DrawLine(p, (float)(x - boyut), (float)y, (float)(x + boyut), (float)y); g.DrawLine(p, (float)x, (float)(y - boyut), (float)x, (float)(y + boyut)); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { tm.Stop(); tm.Dispose(); if (kam != null) kam.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // ═════════════════════════ HAFTA 9 - ÖDEV 1 (GECE GÖRÜŞ KAMERASI: a) SABİT DEĞER EKLE, b) NORMALİZE) ═════════════════════════
    public class Hafta09_Odev01 : Hafta09Video
    {
        private readonly PixelBox picK = new PixelBox(), picS = new PixelBox();
        private readonly ComboBox cbMod; private readonly CheckBox chDay;
        private readonly SurguSatir srDeger = new SurguSatir("a) Eklenecek değer", 0, 200, 70), srAlt = new SurguSatir("b) En küçük değer → ", 0, 200, 100);
        private readonly RichTextBox metin = MetinKutusu();

        public Hafta09_Odev01()
        {
            KaynakKur(2, 0);
            Demo.Isik = 0.12; Demo.Gurultu = 6; Demo.Insan = true; Demo.Agac = true;
            AddLabel("Yöntem:", 65);
            cbMod = AddCombo2(new[] { "a) Sabit değer ekle", "b) Normalize: en küçük → alt, en büyük → 255" }, 0, 330);
            chDay = new CheckBox { Text = "Gürültüye dayanıklı (uçların %0,5'i yok say)", AutoSize = true, Font = Theme.F(10f), Margin = new Padding(0, 14, 10, 6) };
            Bar.Controls.Add(chDay);
            cbMod.SelectedIndexChanged += (s, e) => Yenile(); chDay.CheckedChanged += (s, e) => Yenile();
            srDeger.Degisti += (s, e) => Yenile(); srAlt.Degisti += (s, e) => Yenile();

            TableLayoutPanel t = Izgara(2, 2, 60f, 40f);
            t.Controls.Add(Kart("Kaynak: karanlık ortam (gece görüntüsü)", picK, null), 0, 0);
            t.Controls.Add(Kart("Sonuç: gece görüş kamerası", picS, SurguKutu(srDeger, srAlt)), 1, 0);
            Panel acik = Kart("Açıklama", metin, null); t.Controls.Add(acik, 0, 1); t.SetColumnSpan(acik, 2);
            Build(t);
            metin.Text = "a) Her piksel değerine (B, G, R) sürgüyle seçilen sabit değer eklenir; 255'i aşan değer 255'e sabitlenir. Değer büyüdükçe görüntü aydınlanır ama gürültü de parlar.\nb) Normalizasyon: karedeki EN KÜÇÜK değer sürgüdeki değere (örn. 100), EN BÜYÜK değer 255'e gelecek şekilde tüm değerler doğrusal olarak yeniden dağıtılır: yeni = alt + (eski − min) · (255 − alt) / (max − min).\n\nBu bir termal/kızılötesi kamera değildir: ortamda hiç ışık yoksa bilgi de yoktur. Yöntem, az ışıklı ama sıfır olmayan görüntüleri \"gündüz gibi\" göstermeye yarar. Kare başına işlem süresi Bilgi satırında gösterilir (gerçek zamanlı çalışma için yeterince hızlıdır).\n\nKaynak: Demo sahne (sentetik gece), Kamera (balkondan gece sokak görüntüsü ya da ışığı kapatılmış oda), Telefon ve Resim dosyaları (Resimler/gece_goruntusu.jpg).";
            Baslat();
        }

        protected override void Isle(byte[] s)
        {
            int n = W * H; Stopwatch sw = Stopwatch.StartNew(); byte[] o; string ek;
            if (cbMod.SelectedIndex == 0) { o = Aritmetik.SabitEkle(s, n, srDeger.Deger); ek = "+" + srDeger.Deger; }
            else { int mn, mx; o = Aritmetik.Normalize(s, n, srAlt.Deger, chDay.Checked, out mn, out mx); ek = string.Format("min {0} → {1}, max {2} → 255", mn, srAlt.Deger, mx); }
            sw.Stop();
            Goster(picK, s, W, H); Goster(picS, o, W, H);
            Info.Text = string.Format("Ortalama parlaklık: {0:0.0} → {1:0.0}   |   {2}   |   işlem süresi {3} ms ({4})", Aritmetik.Ort(s, n), Aritmetik.Ort(o, n), cbMod.SelectedItem, sw.ElapsedMilliseconds, ek);
        }
    }

    // ═════════════════════════ HAFTA 9 - ÖDEV 2 (ARKA PLAN ÇIKARARAK YAZI OKUMA) ═════════════════════════
    public class Hafta09_Odev02 : Hafta09Video
    {
        private readonly PixelBox picBg = new PixelBox(), picKaynak = new PixelBox(), picD = new PixelBox(), picS = new PixelBox();
        private readonly ComboBox cbYontem; private readonly CheckBox chOtsu, chBuyuk;
        private readonly SurguSatir srEsik = new SurguSatir("Eşik", 0, 255, 170);
        private byte[] bg; private int bw, bh; private Button btnYakala;
        private readonly RichTextBox metin = MetinKutusu();

        protected override void KaynakDegisti() { base.KaynakDegisti(); if (btnYakala != null) btnYakala.Visible = Kaynak != 3; if (btnBasla != null) btnBasla.Visible = Kaynak != 3; }

        public Hafta09_Odev02()
        {
            KaynakKur(3, 3);
            btnYakala = AddButton("Arka Planı Yakala", (s, e) => { byte[] y = Yakala(); if (y == null) { Info.Text = "Önce bir kaynak seçin."; return; } bg = y; bw = W; bh = H; Yenile(); }, 160);
            btnYakala.Visible = btnBasla.Visible = Kaynak != 3;          // yalnız canlı kaynakta (kamera/telefon/demo) gerekir; resim dosyasında "Arka Plan Dosyası" kullanılır
            AddButton("Arka Plan Dosyası", (s, e) => ArkaDosya(), 150);
            AddButton("Arka Planı Temizle", (s, e) => { bg = null; Yenile(); }, 160);
            AddLabel("Yöntem:", 65);
            cbYontem = AddCombo2(new[] { "Zemini çıkar (resim − zemin)", "Zemine böl (resim / zemin)" }, 1, 220);
            chOtsu = new CheckBox { Text = "Otsu ile otomatik eşik", Checked = true, AutoSize = true, Font = Theme.F(10f), Margin = new Padding(0, 14, 10, 6) };
            Bar.Controls.Add(chOtsu);
            chBuyuk = new CheckBox { Text = "Masa/zemin de görünüyorsa: 2 kademeli Otsu", Checked = true, AutoSize = true, Font = Theme.F(10f), Margin = new Padding(0, 14, 10, 6) };
            Bar.Controls.Add(chBuyuk);
            cbYontem.SelectedIndexChanged += (s, e) => Yenile(); chOtsu.CheckedChanged += (s, e) => Yenile(); chBuyuk.CheckedChanged += (s, e) => Yenile(); srEsik.Degisti += (s, e) => Yenile();

            TableLayoutPanel t = Izgara(3, 2, 55f, 45f);
            t.Controls.Add(Kart("Arka plan (yazısız, gölgeli kağıt)", picBg, null), 0, 0);
            t.Controls.Add(Kart("Yazılı kağıt (gölgeli)", picKaynak, null), 1, 0);
            t.Controls.Add(Kart("Arka plan çıkarılmış / bölünmüş", picD, null), 2, 0);
            t.Controls.Add(Kart("Okunaklı sonuç (siyah-beyaz)", picS, SurguKutu(srEsik)), 0, 1);
            Panel acik = Kart("Telefon kamerasını bilgisayara aktarma yolları", metin, null); t.Controls.Add(acik, 1, 1); t.SetColumnSpan(acik, 2);
            Build(t);
            metin.Text = "YÖNTEM: önce gölgeli BOŞ kağıt (arka plan), sonra aynı yerde yazılı kağıt fotoğraflanır (kamera sabit). Zemin çıkarılırsa gölge kalkar, yazı kalır: resim − zemin + 255 ya da resim / zemin × 255. Sonra eşikleme ile siyah-beyaz yazı elde edilir. Boş kağıt yoksa zemin, yerel en büyük değerlerden tahmin edilir.\n\nTELEFON KAMERASI BİLGİSAYARA NASIL AKTARILIR?\n• USB: telefonu kabloyla bağlayıp \"Dosya aktarımı (MTP)\" ile fotoğrafları kopyalayın → \"Resim dosyaları\" kaynağı. Ya da DroidCam / Iriun Webcam / Camo uygulamasıyla telefon USB üzerinden web kamerası olur → \"Kamera\" kaynağı.\n• Wi-Fi (en kolay canlı yol): telefona \"IP Webcam\" (Android) kurun, bilgisayarla aynı ağa bağlayıp uygulamanın gösterdiği adresi (http://IP:8080/shot.jpg) \"Telefon\" kaynağına yazın.\n• Bluetooth: \"Bluetooth ile dosya gönder\" (OBEX) ile tek tek fotoğraf yollanır; canlı video için fazla yavaştır, tek kare için yeterlidir.\n\nDeneme: Resimler/golgeli_zemin.png (arka plan) ve golgeli_yazi.png (yazılı kağıt).";
            Baslat();
        }

        /// <summary>Gerçek boş zemin resmi varsa bölme/çıkarma sonrası kağıt ve masa beyaza (~255) gider, yazı ince ve açık gri kalır. Otsu bu dengesiz histogramda fazla düşük çıkabildiği için eşik, kağıt seviyesinin (medyan) %90'ından aşağı düşmez.</summary>
        private static int GercekZeminEsik(byte[] d)
        {
            int[] h = new int[256]; foreach (byte v in d) h[v]++;
            long c = 0, yarim = d.Length / 2; int med = 255;
            for (int v = 0; v < 256; v++) { c += h[v]; if (c >= yarim) { med = v; break; } }
            return Math.Min(254, Math.Max(Nesne.OtsuEsik(d), (int)(med * 0.90)));
        }

        /// <summary>Otsu: kağıt / geri kalan ayrımı. Resimde koyu masa da varsa (3 sınıf: yazı, masa, kağıt) ikinci kez, yalnız koyu piksellere Otsu uygulanır; böylece eşik masa ile yazı arasına düşer.</summary>
        private static int IkiKademe(byte[] d, bool iki)
        {
            int e1 = Nesne.OtsuEsik(d);
            if (!iki) return e1;
            int say = 0; foreach (byte v in d) if (v <= e1) say++;
            if (say < 100) return e1;
            byte[] koyu = new byte[say]; int k = 0; foreach (byte v in d) if (v <= e1) koyu[k++] = v;
            int e2 = Nesne.OtsuEsik(koyu);
            return Math.Min(e1, e2);
        }

        private void ArkaDosya()
        {
            using (OpenFileDialog d = new OpenFileDialog { Filter = "Resimler|*.png;*.jpg;*.jpeg;*.bmp" })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                using (Bitmap b = Nesne.Oku(d.FileName, 640)) bg = ImageTools.GetBytes(b, out bw, out bh);
                Yenile();
            }
        }

        protected override void Isle(byte[] s)
        {
            int n = W * H; byte[] g = Aritmetik.Gri(s, n); float[] zf; bool tahmin = bg == null;
            if (tahmin) zf = Aritmetik.ZeminTahmin(g, W, H, Math.Max(7, W / 40));
            else { byte[] b2 = Aritmetik.Boyutla(bg, bw, bh, W, H); byte[] bgg = Aritmetik.Gri(b2, n); zf = new float[n]; for (int i = 0; i < n; i++) zf[i] = bgg[i]; }
            byte[] d = cbYontem.SelectedIndex == 0 ? Aritmetik.Cikar(g, zf, n) : Aritmetik.Bol(g, zf, n);
            int es; bool[] m;
            if (chOtsu.Checked) { es = tahmin ? IkiKademe(d, chBuyuk.Checked) : GercekZeminEsik(d); m = new bool[n]; for (int i = 0; i < n; i++) m[i] = d[i] <= es; } else { es = srEsik.Deger; m = new bool[n]; for (int i = 0; i < n; i++) m[i] = d[i] <= es; }
            byte[] zb = new byte[n]; for (int i = 0; i < n; i++) zb[i] = Aritmetik.K(zf[i]);
            Goster(picBg, Aritmetik.GridenRenkli(zb, n), W, H); Goster(picKaynak, s, W, H);
            Goster(picD, Aritmetik.GridenRenkli(d, n), W, H); Goster(picS, Aritmetik.BoolRenkli(m, n, true), W, H);
            Info.Text = string.Format("{0}  |  eşik {1}{2}", tahmin ? "Arka plan resmi yok: zemin tahmin edildi" : "Arka plan resmi kullanıldı", es, chOtsu.Checked ? " (Otsu)" : "");
        }
    }

    // ═════════════════════════ HAFTA 9 - ÖDEV 3 (İKİ RESMİ ÖLÇEKLEYEREK TOPLAMA: a, b, c, d) ═════════════════════════
    public class Hafta09_Odev03 : Hafta05Taban
    {
        private readonly PixelBox p1 = new PixelBox(), p2 = new PixelBox(), pA = new PixelBox(), pB = new PixelBox(), pC = new PixelBox();
        private readonly SurguSatir k1 = new SurguSatir("Resim 1 ölçeği", 0, 400, 200, 100, "x"), k2 = new SurguSatir("Resim 2 ölçeği", 0, 400, 100, 100, "x");
        private readonly RichTextBox metin = MetinKutusu();
        private byte[] r1, r2; private int w1, h1, w2, h2;

        public Hafta09_Odev03()
        {
            AddButton("Resim 1 Yükle (koyu)", (s, e) => Yukle(1), 190);
            AddButton("Resim 2 Yükle (açık)", (s, e) => Yukle(2), 190);
            k1.Degisti += (s, e) => Hesapla(); k2.Degisti += (s, e) => Hesapla();
            TableLayoutPanel t = Izgara(3, 2, 50f, 50f);
            t.Controls.Add(Kart("Resim 1", p1, null), 0, 0);
            t.Controls.Add(Kart("Resim 2", p2, null), 1, 0);
            Panel pa = new Panel { Height = 76, BackColor = Color.White }; pa.Controls.Add(k2); pa.Controls.Add(k1);
            t.Controls.Add(Kart("a) Elle ölçekli toplama (sürgülerle)", pA, pa), 2, 0);
            t.Controls.Add(Kart("b) Otomatik ölçekli toplama (ortalamaya göre)", pB, null), 0, 1);
            t.Controls.Add(Kart("c) Ölçeksiz toplama + Normalizasyon", pC, null), 1, 1);
            t.Controls.Add(Kart("d) Karşılaştırma ve yorum", metin, null), 2, 1);
            Build(t);
            Info.Text = "İki resim yükleyin: biri koyu, biri açık olsun (Resimler/gece_goruntusu.jpg ve manzara.jpg gibi).";
            metin.Text = "a) Her resim farklı ölçekle çarpılıp toplanır; sürgülerle elle ayarlanır.\nb) Her resmin ortalama renk düzeyi bulunur (tüm R,G,B değerlerinin ortalaması). Ölçek = hedef / ortalama olur; böylece iki resim toplamda eşit ağırlıkla katılır (örn. ortalamalar 65 ve 130 ise ölçekler 2 ve 1 → 130 + 130).\nc) Resimler hiç ölçeklenmeden toplanır; 255'i aşan değerler oluşur, sonra tüm sonuç Normalizasyon ile 0-255'e sıkıştırılır.";
        }

        private void Yukle(int no)
        {
            byte[] b; int w, h; Bitmap bm = Sec(500, out b, out w, out h);
            if (bm == null) return;
            if (no == 1) { r1 = b; w1 = w; h1 = h; SetImage(p1, bm); } else { r2 = b; w2 = w; h2 = h; SetImage(p2, bm); }
            Hesapla();
        }

        private static string Ozet(string ad, byte[] s, int n)
        {
            return string.Format("{0}: ortalama {1:0.0}, kontrast {2:0.0}, beyazlaşan {3:0.0}%", ad, Aritmetik.Ort(s, n), Aritmetik.Kontrast(s, n), Aritmetik.Doygun(s, n));
        }

        private void Hesapla()
        {
            if (r1 == null || r2 == null) return;
            int W = w1, H = h1, n = W * H; byte[] a = r1, b = Aritmetik.Boyutla(r2, w2, h2, W, H);
            byte[] A = Aritmetik.Topla(a, b, n, k1.Oran, k2.Oran);
            double m1 = Aritmetik.Ort(a, n), m2 = Aritmetik.Ort(b, n), hedef = 127.5, o1 = hedef / Math.Max(1, m1), o2 = hedef / Math.Max(1, m2);
            byte[] B = Aritmetik.Topla(a, b, n, o1, o2);
            int mn, mx; byte[] C = Aritmetik.ToplaNormalize(a, b, n, out mn, out mx);
            SetImage(pA, ImageTools.FromBytes(A, W, H)); SetImage(pB, ImageTools.FromBytes(B, W, H)); SetImage(pC, ImageTools.FromBytes(C, W, H));

            double[] skor = new double[3]; byte[][] R = { A, B, C };
            for (int i = 0; i < 3; i++) skor[i] = Aritmetik.Kontrast(R[i], n) * (1 - Aritmetik.Doygun(R[i], n) / 100.0);
            int en = 0; for (int i = 1; i < 3; i++) if (skor[i] > skor[en]) en = i;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("Resim 1 ortalaması {0:0.0}, Resim 2 ortalaması {1:0.0}", m1, m2));
            sb.AppendLine(string.Format("Otomatik ölçekler: Resim 1 × {0:0.00},  Resim 2 × {1:0.00}", o1, o2));
            sb.AppendLine(string.Format("Ölçeksiz toplamın aralığı: {0} .. {1} (255 üstü = taşma)", mn, mx));
            sb.AppendLine();
            sb.AppendLine(Ozet("a) Elle", A, n)); sb.AppendLine(Ozet("b) Otomatik", B, n)); sb.AppendLine(Ozet("c) Normalize", C, n));
            sb.AppendLine();
            sb.AppendLine("YORUM (d): " + new[] { "a) elle ölçekleme", "b) otomatik ölçekleme", "c) ölçeksiz toplam + normalizasyon" }[en] + " bu iki resimde en dengeli sonucu verdi (kontrast yüksek, beyazlaşma az).");
            sb.AppendLine("• a) Doğru ayar için sürgüyle deneme gerekir; iyi ayarlanırsa en iyisi olabilir ama resim değişince yeniden ayar ister.");
            sb.AppendLine("• b) Ayar gerektirmez, iki resmi eşit ağırlıkla karıştırır; ancak ölçekler büyük (koyu resim) olursa parlak pikseller yine de 255'e takılır.");
            sb.AppendLine("• c) Hiçbir bilgiyi kırpmaz (taşma sonradan ölçeklenir) ve beyazlaşma olmaz; fakat toplam parlak olduğundan görüntü genel olarak soluk/düşük kontrastlı çıkabilir.");
            metin.Text = sb.ToString();
            Info.Text = "Ölçekler: manuel " + k1.Oran.ToString("0.00") + " / " + k2.Oran.ToString("0.00") + "   |   otomatik " + o1.ToString("0.00") + " / " + o2.ToString("0.00");
        }
    }

    // ═════════════════════════ ÜRETİM BANDI (Ödev 4 ve Ödev 7 ortak gövdesi) ═════════════════════════
    public class Hafta09Bant : Hafta09Video
    {
        private readonly bool isikOdagi;
        private readonly PixelBox p1 = new PixelBox(), p2 = new PixelBox(), p3 = new PixelBox(), p4 = new PixelBox();
        private readonly SurguSatir srEsik = new SurguSatir("Oran eşiği", 5, 80, 22, 100, ""), srIsik = new SurguSatir("Demo ışık düzeyi", 20, 220, 100, 100, "x");
        private readonly CheckBox chBasit, chBeyaz, chNesne, chOto;
        private byte[] bg; private int bgW, bgH; private bool bgDosya;
        private Button btnYakalaB, btnArkaDosya;
        private readonly RichTextBox metin = MetinKutusu();

        public Hafta09Bant(bool isikOdagi)
        {
            this.isikOdagi = isikOdagi;
            KaynakKur(1, 0);
            Demo.IsikDegisir = isikOdagi;
            btnArkaDosya = AddButton("Arka Plan Dosyası (boş kağıt/bant)", (s, e) => ArkaDosya(), 290);
            btnYakalaB = AddButton("Arka Planı Yakala (boş bant)", (s, e) => { byte[] y = Yakala(); if (y != null) { bg = y; bgW = W; bgH = H; bgDosya = false; Yenile(); } }, 230);
            chNesne = Onay("Bant üzerine ürün koy", false, 220); chNesne.CheckedChanged += (s, e) => { Demo.Nesne = chNesne.Checked; };
            chBasit = Onay("Basit çıkarma (karşılaştırma)", false, 250);
            chBeyaz = Onay("Ürün beyaz", false, 140);
            chOto = Onay("Işık kendiliğinden değişsin", isikOdagi, 250); chOto.CheckedChanged += (s, e) => { Demo.IsikDegisir = chOto.Checked; };
            srEsik.Degisti += (s, e) => Yenile(); srIsik.Degisti += (s, e) => { Demo.Isik = srIsik.Oran; Yenile(); };
            chBasit.CheckedChanged += (s, e) => Yenile(); chBeyaz.CheckedChanged += (s, e) => Yenile();

            TableLayoutPanel t = Izgara(2, 3, 38f, 38f, 24f);
            t.Controls.Add(Kart(isikOdagi ? "Ham kare (ışık sürekli değişiyor)" : "Arka plan (boş bant)", p1, null), 0, 0);
            t.Controls.Add(Kart(isikOdagi ? "Işık telafili kare" : "Anlık kare (ürünlü)", p2, null), 1, 0);
            t.Controls.Add(Kart(isikOdagi ? "Siyah-beyaz çıktı" : "Fark (oran sapması)", p3, SurguKutu(srEsik, srIsik)), 0, 1);
            t.Controls.Add(Kart(isikOdagi ? "Zeminden ayrılan ürün (renkli)" : "YSA'ya gidecek siyah-beyaz çıktı", p4, null), 1, 1);
            Panel acik = Kart("Açıklama", metin, null); t.Controls.Add(acik, 0, 2); t.SetColumnSpan(acik, 2);
            Build(t);
            metin.Text = isikOdagi
                ? "Fabrikada ışık değişse de ürün net ayrılmalı. Her kare, arka planla ORANLANIR (r = kare / arka plan). Genel ışık kazancı (ortanca oran) ve yerel ışık alanı (ürün dışı piksellerden) bulunup bölünür; geriye yalnız ürünün sapması kalır. Işık sürekli değiştiği için arka plan sabit kalsa da sonuç bozulmaz. \"Basit çıkarma\"yı işaretleyerek eski yöntemin ışık değişince nasıl çöktüğünü görebilirsiniz."
                : "Bant üzerinden akan ürünler YSA'ya yalnız siyah-beyaz (2 renk) gönderilmeli; ışık yavaşça değişiyor. Boş banttan arka plan alınır, her karede ORAN (kare / arka plan) hesaplanır; genel kazanç ve yerel gölge (ürün dışı piksellerden bulanıklıkla) bölünerek ışık etkisi silinir, eşiklenen sapma ikili çıktıdır. \"Basit çıkarma\" işaretlenirse sabit eşikli fark yönteminin gölge/ışık değişiminde nasıl bozulduğu görülür.\n\nKullanım: Demo'da banttaki ürün \"Bant üzerine ürün koy\" ile eklenir; kendi deneyiniz için boş kağıt/bant fotoğrafını \"Arka Planı Yakala\" ile alın, sonra üzerine cisim (kaşık vb.) koyun. Resim dosyaları kaynağıyla Resimler/bant_arka.png, bant_urun_1.png, bant_urun_2.png denenebilir (önce arka planı seçip \"Arka Planı Yakala\" demek için ilk dosya olarak bant_arka.png seçin).";
            GorunurAyarla();
            Baslat();
        }

        private void GorunurAyarla()
        {
            bool dosya = Kaynak == 3;
            btnYakalaB.Visible = !dosya; btnBasla.Visible = !dosya; chNesne.Visible = Kaynak == 0; btnArkaDosya.Visible = dosya;
        }

        private void ArkaDosya()
        {
            using (OpenFileDialog d = new OpenFileDialog { Filter = "Resimler|*.png;*.jpg;*.jpeg;*.bmp", Title = "Boş kağıt / bant resmini seçin (ürün yok)" })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                using (Bitmap b = Nesne.Oku(d.FileName, 640)) bg = ImageTools.GetBytes(b, out bgW, out bgH);
                bgDosya = true; Yenile();
            }
        }

        private CheckBox Onay(string ad, bool v, int w)
        {
            CheckBox c = new CheckBox { Text = ad, Checked = v, AutoSize = true, Font = Theme.F(10f), Margin = new Padding(0, 14, 10, 6) };
            Bar.Controls.Add(c); return c;
        }

        protected override void KaynakDegisti() { base.KaynakDegisti(); if (!(bgDosya && Kaynak == 3)) bg = null; if (btnYakalaB != null) GorunurAyarla(); }

        protected override void Isle(byte[] s)
        {
            int n = W * H;
            if (bg != null && bgDosya && (bgW != W || bgH != H)) { bg = Aritmetik.Boyutla(bg, bgW, bgH, W, H); bgW = W; bgH = H; }
            if (bg == null || bgW != W || bgH != H)
            {
                if (Kaynak == 0 && !Demo.Nesne && Sira > 0) { bg = (byte[])s.Clone(); bgW = W; bgH = H; }
                else { Goster(p2, s, W, H); Goster(p1, s, W, H); Info.Text = Kaynak == 3 ? "Önce \"Arka Plan Dosyası\" ile boş kağıt/bant resmini (ürün yok) seçin; \"Dosya Seç\" ile ürünlü resmi seçin." : "Önce boş bantın görüntüsünü alın: \"Arka Planı Yakala\" (Demo'da ürün koymadan otomatik alınır)."; return; }
            }
            Stopwatch sw = Stopwatch.StartNew(); bool[] m; float[] isik = null; double kz = 1;
            if (chBasit.Checked) m = Arka.Basit(bg, s, W, H, 25);
            else m = Arka.Cikar(bg, s, W, H, srEsik.Oran, 10, true, out isik, out kz);
            sw.Stop();
            byte[] bw = Aritmetik.BoolRenkli(m, n, !chBeyaz.Checked);       // ürün siyah (varsayılan), zemin beyaz
            byte[] dev = new byte[n * 4];
            byte[] gb = Aritmetik.Gri(bg, n), gc = Aritmetik.Gri(s, n);
            for (int i = 0; i < n; i++)
            {
                double iz = isik != null ? isik[i] : 1.0, r = (gc[i] + 6.0) / (gb[i] + 6.0) / iz;
                byte v = Aritmetik.K(Math.Abs(r - 1) * 4 * 255); dev[i * 4] = dev[i * 4 + 1] = dev[i * 4 + 2] = v; dev[i * 4 + 3] = 255;
            }
            if (!isikOdagi)
            {
                Goster(p1, bg, W, H); Goster(p2, s, W, H); Goster(p3, dev, W, H); Goster(p4, bw, W, H);
            }
            else
            {
                byte[] comp = new byte[s.Length], urun = new byte[s.Length];
                for (int i = 0; i < n; i++)
                    for (int c = 0; c < 3; c++)
                    {
                        comp[i * 4 + c] = Aritmetik.K(s[i * 4 + c] / (isik != null ? isik[i] : kz)); urun[i * 4 + c] = m[i] ? comp[i * 4 + c] : (byte)255;
                    }
                for (int i = 0; i < n; i++) { comp[i * 4 + 3] = 255; urun[i * 4 + 3] = 255; }
                Goster(p1, s, W, H); Goster(p2, comp, W, H); Goster(p3, bw, W, H); Goster(p4, urun, W, H);
            }
            int say = 0; foreach (bool b in m) if (b) say++;
            Info.Text = string.Format("Genel ışık kazancı: x{0:0.00}  |  ürün pikseli: {1} (%{2:0.0})  |  {3}  |  {4} ms", kz, say, 100.0 * say / n, chBasit.Checked ? "BASİT çıkarma" : "oran + yerel ışık telafisi", sw.ElapsedMilliseconds);
        }
    }

    public class Hafta09_Odev04 : Hafta09Bant { public Hafta09_Odev04() : base(false) { } }
    public class Hafta09_Odev07 : Hafta09Bant { public Hafta09_Odev07() : base(true) { } }

    // ═════════════════════════ HAFTA 9 - ÖDEV 5 (HAREKET SENSÖRÜ: CİSMİN MERKEZİ VE KAMERA EKSENİ) ═════════════════════════
    public class Hafta09_Odev05 : Hafta09Video
    {
        private readonly PixelBox picK = new PixelBox(), picM = new PixelBox();
        private readonly NumericUpDown nudYatay, nudDikey;
        private readonly SurguSatir srEsik = new SurguSatir("Hareket eşiği", 8, 80, 28);
        private float[] arka;
        private readonly RichTextBox metin = MetinKutusu();

        public Hafta09_Odev05()
        {
            KaynakKur(0, 0); Demo.Agac = false; Demo.Insan = true;
            AddLabel("Yatay görüş açısı°:", 140); nudYatay = AddNumeric(10, 170, 60, 65);
            AddLabel("Dikey görüş açısı°:", 140); nudDikey = AddNumeric(10, 170, 45, 65);
            srEsik.Degisti += (s, e) => Yenile();
            TableLayoutPanel t = Izgara(2, 2, 66f, 34f);
            t.Controls.Add(Kart("Canlı görüntü: kırmızı artı = kamera/silah ekseni, yeşil artı = hareketli cisim", picK, null), 0, 0);
            t.Controls.Add(Kart("Hareket maskesi (beyaz = hareket eden pikseller)", picM, SurguKutu(srEsik)), 1, 0);
            Panel acik = Kart("Hesap", metin, null); t.Controls.Add(acik, 0, 1); t.SetColumnSpan(acik, 2);
            Build(t);
            metin.Text = "1) Arka plan, hareketsiz pikseller için yavaşça güncellenen bir ortalamadır. 2) Gri kare − arka plan farkı eşiği aşan pikseller HAREKET piksellerini verir (3x3 açma ile gürültü temizlenir). 3) En büyük hareketli bölgenin ağırlık merkezi (x̄, ȳ) bulunur (koordinatların ortalaması). 4) Merkezin görüntü ortasından sapması (dx, dy), kameranın görüş açısına (FOV) göre açıya çevrilir:\n     yatay açı = atan( dx / (W/2) · tan(FOVyatay / 2) ),   dikey açı = atan( dy / (H/2) · tan(FOVdikey / 2) )\n5) Kamera (silah) ekseni bu kadar yatayda ve dikeyde çevrilirse hedef görüntünün tam ortasına gelir.";
            Baslat();
        }

        protected override void KaynakDegisti() { base.KaynakDegisti(); arka = null; }

        protected override void Isle(byte[] s)
        {
            int n = W * H; byte[] g = Aritmetik.Gri(s, n);
            if (arka == null || arka.Length != n) { arka = new float[n]; for (int i = 0; i < n; i++) arka[i] = g[i]; }
            byte[] ab = new byte[n]; for (int i = 0; i < n; i++) ab[i] = (byte)arka[i];
            bool[] m = Arka.Fark(g, ab, W, H, srEsik.Deger, 1);
            int[] et; List<Blob> L = Nesne.Etiketle(m, W, H, out et);
            Blob b = null; foreach (Blob k in L) if (k.Alan >= 30 && (b == null || k.Alan > b.Alan)) b = k;
            for (int i = 0; i < n; i++) arka[i] = arka[i] * (m[i] ? 0.995f : 0.95f) + g[i] * (m[i] ? 0.005f : 0.05f);

            Bitmap k1 = ImageTools.FromBytes(s, W, H), k2 = ImageTools.FromBytes(Aritmetik.BoolRenkli(m, n, false), W, H);
            string yazi;
            using (Graphics g1 = Graphics.FromImage(k1))
            using (Graphics g2 = Graphics.FromImage(k2))
            {
                Arti(g1, W / 2.0, H / 2.0, Color.Red, 16, 2f); Arti(g2, W / 2.0, H / 2.0, Color.Red, 16, 2f);
                g1.DrawEllipse(Pens.Red, W / 2 - 10, H / 2 - 10, 20, 20);
                if (b != null)
                {
                    Arti(g1, b.Cx, b.Cy, Color.Lime, 12, 3f); Arti(g2, b.Cx, b.Cy, Color.Lime, 12, 3f);
                    using (Pen p = new Pen(Color.Yellow, 1.5f)) g1.DrawLine(p, W / 2f, H / 2f, (float)b.Cx, (float)b.Cy);
                    double dx = b.Cx - W / 2.0, dy = H / 2.0 - b.Cy;
                    double yaw = Math.Atan(dx / (W / 2.0) * Math.Tan((double)nudYatay.Value * Math.PI / 360)) * 180 / Math.PI;
                    double pit = Math.Atan(dy / (H / 2.0) * Math.Tan((double)nudDikey.Value * Math.PI / 360)) * 180 / Math.PI;
                    yazi = string.Format("Cisim merkezi: ({0:0}, {1:0})  |  kamera ekseni {2:0.0}° {3}, {4:0.0}° {5} çevrilmeli", b.Cx, b.Cy, Math.Abs(yaw), yaw >= 0 ? "SAĞA" : "SOLA", Math.Abs(pit), pit >= 0 ? "YUKARI" : "AŞAĞI");
                }
                else yazi = "Hareket yok (cisim bekleniyor).";
            }
            SetImage(picK, k1); SetImage(picM, k2); Info.Text = yazi;
        }
    }

    // ═════════════════════════ HAFTA 9 - ÖDEV 6 (HAREKETTE AĞAÇ İLE İNSANI AYIRMA) ═════════════════════════
    public class Hafta09_Odev06 : Hafta09Video
    {
        private readonly PixelBox picK = new PixelBox(), picM = new PixelBox(), picA = new PixelBox();
        private readonly SurguSatir srEsik = new SurguSatir("Hareket eşiği", 8, 80, 30), srBolge = new SurguSatir("Ağaç bölgesi eşiği", 4, 40, 14);
        private float[] arka, akt;
        private const int Ogrenme = 70;
        private readonly RichTextBox metin = MetinKutusu();

        public Hafta09_Odev06()
        {
            KaynakKur(0, 0); Demo.Agac = true; Demo.Insan = true;
            AddButton("Öğrenmeyi Sıfırla", (s, e) => { arka = null; akt = null; Sira = 0; }, 160);
            srEsik.Degisti += (s, e) => Yenile();
            TableLayoutPanel t = Izgara(3, 2, 62f, 38f);
            t.Controls.Add(Kart("Canlı: yeşil artı = İNSAN, turuncu kutu = AĞAÇ", picK, null), 0, 0);
            t.Controls.Add(Kart("Hareket maskesi", picM, null), 1, 0);
            t.Controls.Add(Kart("Etkinlik haritası (aynı yerde sürekli hareket)", picA, SurguKutu(srEsik, srBolge)), 2, 0);
            Panel acik = Kart("Algoritma", metin, null); t.Controls.Add(acik, 0, 1); t.SetColumnSpan(acik, 3);
            Build(t);
            metin.Text = "ALGORİTMA: İnsan yer değiştirir; ağacın yaprakları ise AYNI BÖLGEDE sürekli titrer.\n1) Hareket maskesi (kare − arka plan ortalaması) çıkarılır.\n2) Etkinlik haritası: etkinlik = 0,98 · etkinlik + hareket (0/1). Bir pikselde hareket tekrar tekrar olursa değer büyür; insan oradan geçip gittiği için küçük kalır.\n3) Etkinliği eşiği aşan pikseller AĞAÇ BÖLGESİ sayılır (ilk 70 kare öğrenme süresidir).\n4) Hareketli her bölgenin piksellerinin yarıdan fazlası ağaç bölgesindeyse AĞAÇ (turuncu kutu), değilse İNSAN → merkezine artı (+) işareti konur ve cisim hareket ettikçe işaret onu takip eder.";
            Baslat();
        }

        protected override void KaynakDegisti() { base.KaynakDegisti(); arka = null; akt = null; }

        protected override void Isle(byte[] s)
        {
            int n = W * H; byte[] g = Aritmetik.Gri(s, n);
            if (arka == null || arka.Length != n) { arka = new float[n]; akt = new float[n]; for (int i = 0; i < n; i++) arka[i] = g[i]; }
            byte[] ab = new byte[n]; for (int i = 0; i < n; i++) ab[i] = (byte)arka[i];
            bool[] ham = Arka.Fark(g, ab, W, H, srEsik.Deger, 0);
            bool[] m = Nesne.Genislet(Nesne.Genislet(Arka.Fark(g, ab, W, H, srEsik.Deger, 1), W, H, 0), W, H, 0);
            for (int i = 0; i < n; i++) { akt[i] = akt[i] * 0.98f + (ham[i] ? 1f : 0f); arka[i] = arka[i] * 0.96f + g[i] * 0.04f; }
            bool[] bolge = new bool[n]; for (int i = 0; i < n; i++) bolge[i] = akt[i] > srBolge.Deger;
            bolge = Nesne.Genislet(Nesne.Genislet(bolge, W, H, 0), W, H, 0);
            int[] et; List<Blob> L = Nesne.Etiketle(m, W, H, out et);
            int[] bolgeSay = new int[L.Count + 1]; for (int i = 0; i < n; i++) if (et[i] > 0 && bolge[i]) bolgeSay[et[i]]++;

            Bitmap k1 = ImageTools.FromBytes(s, W, H);
            byte[] hm = new byte[n]; for (int i = 0; i < n; i++) hm[i] = Aritmetik.K(akt[i] / 30.0 * 255);
            Bitmap k3 = ImageTools.FromBytes(Aritmetik.GridenRenkli(hm, n), W, H);
            int insan = 0, agac = 0; bool ogren = Sira < Ogrenme;
            using (Graphics g1 = Graphics.FromImage(k1)) using (Graphics g3 = Graphics.FromImage(k3))
            {
                for (int i = 0; i < n; i++) { }
                foreach (Blob b in L)
                {
                    if (b.Alan < 70) continue;
                    if (ogren) { g1.DrawRectangle(Pens.Gray, b.X0, b.Y0, b.Gen, b.Yuk); continue; }
                    bool ag = bolgeSay[b.Id] >= 0.5 * b.Alan;
                    if (ag) { agac++; using (Pen p = new Pen(Color.Orange, 2)) g1.DrawRectangle(p, b.X0, b.Y0, b.Gen, b.Yuk); g1.DrawString("Ağaç", new Font("Segoe UI", 8f, FontStyle.Bold), Brushes.Orange, b.X0, Math.Max(0, b.Y0 - 14)); }
                    else { insan++; Arti(g1, b.Cx, b.Cy, Color.Lime, 14, 3f); g1.DrawString("İnsan", new Font("Segoe UI", 8f, FontStyle.Bold), Brushes.Lime, b.X0, Math.Max(0, b.Y0 - 14)); }
                }
            }
            SetImage(picK, k1); SetImage(picM, ImageTools.FromBytes(Aritmetik.BoolRenkli(m, n, false), W, H)); SetImage(picA, k3);
            Info.Text = ogren ? string.Format("Ağaç bölgesi öğreniliyor... ({0}/{1})", Sira, Ogrenme) : string.Format("{0} insan, {1} ağaç bölgesi", insan, agac);
        }
    }

    // ═════════════════════════ HAFTA 9 - ÖDEV 8 (GÖRÜNTÜ ÜZERİNE ÇAPRAZ VE SAYDAM YAZI) ═════════════════════════
    public class Hafta09_Odev08 : Hafta05Taban
    {
        private readonly PixelBox picOrj = new PixelBox(), picSon = new PixelBox();
        private readonly TextBox txt = new TextBox { Text = "GİZLİ - ÖRNEK", Width = 260, Font = Theme.F(11f), Margin = new Padding(0, 10, 10, 6) };
        private readonly ComboBox cbMod;
        private readonly SurguSatir srBoyut = new SurguSatir("Yazı boyutu", 10, 400, 90), srAci = new SurguSatir("Açı (çapraz)", -90, 90, -35, 1, "°"), srSay = new SurguSatir("Saydamlık (opaklık)", 0, 100, 40, 1, " %");
        private Color renk = Color.White; private Bitmap kaynak, sonBmp; private PointF merkez = new PointF(-1, -1);

        public Hafta09_Odev08()
        {
            AddButton("Resim Yükle", (s, e) => ResimAc(), 120);
            AddLabel("Yazı:", 40); Bar.Controls.Add(txt);
            AddButton("Yazı Rengi", (s, e) => { using (ColorDialog d = new ColorDialog { Color = renk }) if (d.ShowDialog() == DialogResult.OK) { renk = d.Color; Ciz(); } }, 110);
            cbMod = AddCombo2(new[] { "Tek yazı (tıklanan yere)", "Karo: tüm resme tekrarlı" }, 0, 230);
            AddButton("Kaydet", (s, e) => Kaydet(), 90);
            txt.TextChanged += (s, e) => Ciz(); cbMod.SelectedIndexChanged += (s, e) => Ciz();
            srBoyut.Degisti += (s, e) => Ciz(); srAci.Degisti += (s, e) => Ciz(); srSay.Degisti += (s, e) => Ciz();
            picOrj.MouseClick += (s, e) => { int x, y; if (kaynak != null && picOrj.TryGetImagePoint(e.Location, out x, out y)) { merkez = new PointF(x, y); Ciz(); } };
            picSon.MouseClick += (s, e) => { int x, y; if (kaynak != null && picSon.TryGetImagePoint(e.Location, out x, out y)) { merkez = new PointF(x, y); Ciz(); } };
            TableLayoutPanel t = Izgara(2, 1, 100f);
            t.Controls.Add(Kart("Orijinal (yazının yerini seçmek için tıklayın)", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Üzerine çapraz, saydam yazı eklenmiş", picSon, SurguSatir.Kutu(srBoyut, srAci, srSay)), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin; yazıyı, boyutu, açıyı ve saydamlığı değiştirin. Tek yazı modunda resme tıklayarak konumunu seçin.";
        }

        private void ResimAc()
        {
            Bitmap b = Kanal.Yukle(1000);
            if (b == null) return;
            if (kaynak != null) kaynak.Dispose();
            kaynak = b; merkez = new PointF(b.Width / 2f, b.Height / 2f); SetImage(picOrj, (Bitmap)b.Clone()); Ciz();
        }

        private void Ciz()
        {
            if (kaynak == null) return;
            Bitmap bm = new Bitmap(kaynak.Width, kaynak.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bm))
            {
                g.DrawImage(kaynak, 0, 0, kaynak.Width, kaynak.Height);
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                float px = srBoyut.Deger * kaynak.Width / 800f; int alfa = (int)(255 * srSay.Deger / 100.0);
                using (Font f = new Font("Segoe UI", Math.Max(6f, px), FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush br = new SolidBrush(Color.FromArgb(alfa, renk)))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    SizeF z = g.MeasureString(txt.Text, f);
                    if (cbMod.SelectedIndex == 0)
                    {
                        g.TranslateTransform(merkez.X, merkez.Y); g.RotateTransform(srAci.Deger);
                        g.DrawString(txt.Text, f, br, 0, 0, sf);
                    }
                    else
                    {
                        float cx = kaynak.Width / 2f, cy = kaynak.Height / 2f, uz = (float)Math.Sqrt(cx * cx + cy * cy) + z.Width;
                        g.TranslateTransform(cx, cy); g.RotateTransform(srAci.Deger);
                        float adimX = z.Width * 1.25f, adimY = z.Height * 2.6f; int k = 0;
                        for (float y = -uz; y <= uz; y += adimY, k++)
                            for (float x = -uz + (k % 2) * adimX / 2; x <= uz; x += adimX) g.DrawString(txt.Text, f, br, x, y, sf);
                    }
                }
            }
            if (sonBmp != null) sonBmp.Dispose(); sonBmp = (Bitmap)bm.Clone();
            SetImage(picSon, bm);
        }

        private void Kaydet()
        {
            if (sonBmp == null) { MessageBox.Show("Önce resim yükleyin."); return; }
            using (SaveFileDialog d = new SaveFileDialog { Filter = "PNG|*.png", FileName = "yazili_resim.png" })
                if (d.ShowDialog() == DialogResult.OK) sonBmp.Save(d.FileName, ImageFormat.Png);
        }
    }

    // ═════════════════════════ YAZI OKUMA YÖNTEMLERİ (Ödev 9 ve Araştırma 1) ═════════════════════════
    public static class YaziOku
    {
        public static readonly string[] Adlar =
        {
            "Orijinal (gri)", "1) Sabit eşik (slayttaki kod)", "2) Zemini çıkar + Otsu", "3) Zemine böl + Otsu",
            "4) Yerel eşik (Sauvola)", "5) Tahmini zemine böl + Otsu", "★ Gelişmiş: zemine böl + (Otsu ∧ Sauvola) + temizlik"
        };

        /// <summary>Zemin: arka plan resmi varsa onun gri hâli, yoksa yazı çizgilerini atlayan yerel en büyük değer tahmini.</summary>
        public static float[] Zemin(byte[] g, int w, int h, byte[] bgGri, bool zorlaTahmin)
        {
            if (bgGri != null && !zorlaTahmin) { float[] f = new float[g.Length]; for (int i = 0; i < f.Length; i++) f[i] = bgGri[i]; return f; }
            return Aritmetik.ZeminTahmin(g, w, h, Math.Max(9, w / 38));
        }

        public static List<bool[]> Hepsi(byte[] g, int w, int h, byte[] bgGri, int esik, int pencere, double k)
        {
            int n = w * h; List<bool[]> L = new List<bool[]>(); int e; bool[] m;
            L.Add(null);
            m = new bool[n]; for (int i = 0; i < n; i++) m[i] = g[i] <= esik; L.Add(m);
            float[] z = Zemin(g, w, h, bgGri, false);
            L.Add(Aritmetik.OtsuYazi(Aritmetik.Cikar(g, z, n), out e));
            L.Add(Aritmetik.OtsuYazi(Aritmetik.Bol(g, z, n), out e));
            L.Add(Aritmetik.Sauvola(g, w, h, pencere, k));
            float[] zt = Zemin(g, w, h, null, true);
            L.Add(Aritmetik.OtsuYazi(Aritmetik.Bol(g, zt, n), out e));
            L.Add(Gelismis(g, w, h, z, pencere, k));
            return L;
        }

        /// <summary>Zemine böl → ışık düzgünleşir. Bir piksel ancak hem GLOBAL (Otsu) hem YEREL (Sauvola) ölçüte göre koyuysa yazıdır; böylece kağıt dokusu,
        /// gürültü ve gölge kenarları yazı sayılmaz. Son olarak küçük lekeler temizlenir.</summary>
        public static bool[] Gelismis(byte[] g, int w, int h, float[] zemin, int pencere, double k)
        {
            int n = w * h; byte[] r = Aritmetik.Bol(g, zemin, n);
            int e; bool[] otsu = Aritmetik.OtsuYazi(r, out e);
            bool[] yerel = Aritmetik.Sauvola(r, w, h, Math.Max(9, pencere / 2), k);
            bool[] m = new bool[n]; for (int i = 0; i < n; i++) m[i] = otsu[i] && yerel[i];
            return Aritmetik.KucukTemizle(m, w, h, 4);
        }
    }

    // ═════════════════════════ HAFTA 9 - ÖDEV 9 (GÖLGELİ YAZI GÖRÜNTÜSÜNÜ OKUNAKLI YAPMA) ═════════════════════════
    public class Hafta09_Odev09 : Hafta05Taban
    {
        private readonly PixelBox picSheet = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly SurguSatir srEsik = new SurguSatir("Sabit eşik", 0, 255, 128), srPen = new SurguSatir("Pencere", 9, 151, 41), srK = new SurguSatir("Sauvola k", 5, 70, 34, 100, "");
        private byte[] src, bg; private int W, H, bw, bh;
        private ComboBox cbGor; private List<bool[]> sonL;

        public Hafta09_Odev09()
        {
            AddButton("Yazılı Resim Yükle", (s, e) => Yukle(false), 180);
            AddButton("Zemin Resmi Yükle (isteğe bağlı)", (s, e) => Yukle(true), 260);
            AddLabel("Görünüm:", 75);
            List<string> gor = new List<string> { "Orijinal | Sabit eşik | ★ Gelişmiş (yan yana, büyük)", "Hepsi (küçük)" };
            foreach (string a in YaziOku.Adlar) gor.Add("Tek büyük: " + a);
            cbGor = AddCombo2(gor.ToArray(), 0, 430);
            cbGor.SelectedIndexChanged += (s, e) => Goster();
            srEsik.Degisti += (s, e) => Hesapla(); srPen.Degisti += (s, e) => Hesapla(); srK.Degisti += (s, e) => Hesapla();
            TableLayoutPanel t = Izgara(1, 2, 80f, 20f);
            Panel ust = Kart("Yöntemlerin karşılaştırması", picSheet, SurguSatir.Kutu(srEsik, srPen, srK)); t.Controls.Add(ust, 0, 0);
            t.Controls.Add(Kart("Yorum", metin, null), 0, 1);
            Build(t);
            Info.Text = "Gölgeli yazılı resmi yükleyin (Resimler/golgeli_yazi.png); varsa aynı gölgeli boş zemini de (golgeli_zemin.png).";
            metin.Text = "SORUN: Işık eşit olmadığından tek bir sabit eşik ya koyu bölgede yazıyı kaybettirir ya da açık bölgede harf aralarını doldurur. Zemin resmini çıkarmak da tam çözmez: farkın büyüklüğü bölgenin parlaklığına bağlıdır.\n\nÇÖZÜM (★): 1) Zemin (varsa zemin resmi, yoksa yerel en büyük değerlerden tahmin) ile resmi BÖLERİZ: kağıt her yerde ≈255 olur, ışık farkı kalkar. 2) Bir piksel hem genel (Otsu) hem yerel (Sauvola: her pikselin kendi komşuluğunun ortalama ve sapmasına göre eşik) ölçüte göre koyuysa yazı sayılır; kağıt dokusu ve gürültü elenir. 3) Küçük lekeler temizlenir. Zemin resmi olmasa bile çalışır (5. ve ★ yöntemler tahmin kullanır).";
        }

        private void Yukle(bool zemin)
        {
            byte[] b; int w, h; Bitmap bm = Sec(900, out b, out w, out h);
            if (bm == null) return; bm.Dispose();
            if (zemin) { bg = b; bw = w; bh = h; } else { src = b; W = w; H = h; }
            Hesapla();
        }

        private void Hesapla()
        {
            if (src == null) return;
            int n = W * H; byte[] g = Aritmetik.Gri(src, n); byte[] bgg = null;
            if (bg != null) bgg = Aritmetik.Gri(Aritmetik.Boyutla(bg, bw, bh, W, H), n);
            int pen = srPen.Deger | 1;
            Cursor.Current = Cursors.WaitCursor;
            sonL = YaziOku.Hepsi(g, W, H, bgg, srEsik.Deger, pen, srK.Oran);
            Cursor.Current = Cursors.Default;
            Goster();
            Info.Text = bg == null ? "Zemin resmi yok: 2-3. yöntemler tahmini zeminle çalıştı." : "Zemin resmi kullanıldı.";
        }

        private void Goster()
        {
            if (sonL == null || src == null) return;
            int n = W * H; byte[] g = Aritmetik.Gri(src, n);
            int[] sec; int gv = cbGor.SelectedIndex;
            if (gv == 0) sec = new[] { 0, 1, 6 }; else if (gv == 1) sec = new[] { 0, 1, 2, 3, 4, 5, 6 }; else sec = new[] { gv - 2 };
            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            foreach (int i in sec)
            {
                byte[] o = i == 0 ? Aritmetik.GridenRenkli(g, n) : Aritmetik.BoolRenkli(sonL[i], n, true);
                string ad = YaziOku.Adlar[i]; if (bg == null && (i == 2 || i == 3)) ad += " (zemin tahmini)";
                items.Add(new KeyValuePair<string, Bitmap>(ad, ImageTools.FromBytes(o, W, H)));
            }
            Bitmap sheet = SheetDuzen.Fit(items, 330, picSheet);
            foreach (var kv in items) kv.Value.Dispose();
            SetImage(picSheet, sheet);
        }
    }

    // ═════════════════════════ HAFTA 9 - ARAŞTIRMA 1 (GAMMA DÜZELTMESİYLE YAZI OKUMA) ═════════════════════════
    public class Hafta09_Arastirma01 : Hafta05Taban
    {
        private readonly PixelBox picA = new PixelBox(), picB = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly SurguSatir srG = new SurguSatir("Gamma (γ)", 2, 80, 10, 10, "");
        private byte[] src; private int W, H;

        public Hafta09_Arastirma01()
        {
            AddButton("Yazılı Resim Yükle", (s, e) => ResimAc(), 180);
            AddButton("Otomatik γ Bul", (s, e) => Otomatik(), 160);
            srG.Degisti += (s, e) => Hesapla();
            TableLayoutPanel t = Izgara(2, 2, 66f, 34f);
            t.Controls.Add(Kart("Orijinal | zemine bölünmüş | γ uygulanmış | sonuç", picA, SurguSatir.Kutu(srG)), 0, 0);
            t.Controls.Add(Kart("γ taraması (0,4 … 3,0) - hangi γ daha iyi?", picB, null), 1, 0);
            Panel p = Kart("Araştırma notu: gamma düzeltmesi", metin, null); t.Controls.Add(p, 0, 1); t.SetColumnSpan(p, 2);
            Build(t);
            metin.Text = "GAMMA DÜZELTMESİ: çıkış = 255 · (giriş / 255)^γ.  γ < 1 koyu bölgeleri açar (soluk yazıları görünür yapar), γ > 1 orta tonları koyulaştırır (harf aralarındaki gri dolguyu bastırır, yazıyı keskinleştirir). Doğrusal olmayan bir işlemdir; ışık sensörlerinin ve ekranların doğrusal olmayan tepkisini (≈2,2) düzeltmek için de kullanılır.\n\nBu uygulamada: resim zemine bölünür (ışık düzgünleşir), sonra gamma uygulanır, Otsu ile siyah-beyaz yapılır. Sağdaki tarama farklı γ değerlerinin sonucunu gösterir; \"Otomatik γ\" iki sınıfın (yazı/kağıt) en iyi ayrıştığı γ'yı (Otsu ayrışma ölçüsü η) seçer. Yalnız gamma yeterli değildir: zemine bölme + yerel eşik (Ödev 9 ★) ile birlikte kullanıldığında en iyi sonuç alınır.";
            Info.Text = "Gölgeli yazılı resmi yükleyin (Resimler/golgeli_yazi.png).";
        }

        private void ResimAc()
        {
            byte[] b; int w, h; Bitmap bm = Sec(720, out b, out w, out h);
            if (bm == null) return; bm.Dispose(); src = b; W = w; H = h; Hesapla();
        }

        private byte[] Duzelt(double gm, out byte[] bolunmus, out bool[] m)
        {
            int n = W * H; byte[] g = Aritmetik.Gri(src, n); float[] z = Aritmetik.ZeminTahmin(g, W, H, Math.Max(9, W / 38));
            bolunmus = Aritmetik.Bol(g, z, n); byte[] ga = Aritmetik.Gamma(bolunmus, gm); int e; m = Aritmetik.OtsuYazi(ga, out e); return ga;
        }

        private void Hesapla()
        {
            if (src == null) return;
            int n = W * H; byte[] bol; bool[] m; byte[] ga = Duzelt(srG.Oran, out bol, out m);
            List<KeyValuePair<string, Bitmap>> a = new List<KeyValuePair<string, Bitmap>>();
            a.Add(new KeyValuePair<string, Bitmap>("Orijinal", ImageTools.FromBytes(src, W, H)));
            a.Add(new KeyValuePair<string, Bitmap>("Zemine bölünmüş (γ=1)", ImageTools.FromBytes(Aritmetik.GridenRenkli(bol, n), W, H)));
            a.Add(new KeyValuePair<string, Bitmap>("γ = " + srG.Oran.ToString("0.0"), ImageTools.FromBytes(Aritmetik.GridenRenkli(ga, n), W, H)));
            a.Add(new KeyValuePair<string, Bitmap>("Sonuç (Otsu)", ImageTools.FromBytes(Aritmetik.BoolRenkli(m, n, true), W, H)));
            Bitmap s1 = ImageTools.MakeSheet(a, 2, 330); foreach (var kv in a) kv.Value.Dispose(); SetImage(picA, s1);
            List<KeyValuePair<string, Bitmap>> b = new List<KeyValuePair<string, Bitmap>>();
            foreach (double gm in new[] { 0.4, 0.7, 1.0, 1.5, 2.0, 3.0 })
            {
                byte[] bb; bool[] mm; byte[] gg = Duzelt(gm, out bb, out mm);
                b.Add(new KeyValuePair<string, Bitmap>(string.Format("γ={0:0.0}  η={1:0.00}", gm, Aritmetik.Ayrisma(gg)), ImageTools.FromBytes(Aritmetik.BoolRenkli(mm, n, true), W, H)));
            }
            Bitmap s2 = ImageTools.MakeSheet(b, 3, 230); foreach (var kv in b) kv.Value.Dispose(); SetImage(picB, s2);
            Info.Text = string.Format("γ = {0:0.0}  |  ayrışma ölçüsü η = {1:0.000}", srG.Oran, Aritmetik.Ayrisma(ga));
        }

        private void Otomatik()
        {
            if (src == null) { Info.Text = "Önce resim yükleyin."; return; }
            double en = 1, ev = -1;
            for (double gm = 0.3; gm <= 4.0; gm += 0.1)
            {
                byte[] bb; bool[] mm; byte[] gg = Duzelt(gm, out bb, out mm); double v = Aritmetik.Ayrisma(gg);
                if (v > ev) { ev = v; en = gm; }
            }
            srG.Deger = (int)Math.Round(en * 10); Info.Text = string.Format("Otomatik γ = {0:0.0} (η = {1:0.000})", en, ev);
        }
    }

    // ═════════════════════════ HAFTA 9 - ÖDEV 10 (FOTO KAPAN: HAREKET ALGILAMA, ÇERÇEVE VE ZOOM) ═════════════════════════
    public class Hafta09_Odev10 : Hafta09Video
    {
        private readonly PixelBox picK = new PixelBox(), picM = new PixelBox(), picZ = new PixelBox();
        private readonly SurguSatir srEsik = new SurguSatir("Hareket eşiği", 8, 80, 30), srMin = new SurguSatir("En küçük hareket alanı (px)", 10, 800, 60);
        private readonly CheckBox chCisim, chFoto;
        private byte[] bos; private DateTime sonFoto = DateTime.MinValue; private int fotoSay;
        private readonly RichTextBox metin = MetinKutusu();

        public Hafta09_Odev10()
        {
            KaynakKur(0, 0); Demo.Agac = false; Demo.Insan = true; Demo.Arac = true;
            AddButton("Boş Sahneyi Al", (s, e) => { if (Kaynak == 0) { bos = null; Yenile(); return; } byte[] y = Yakala(); if (y != null) { bos = Aritmetik.Gri(y, W * H); } }, 150);
            chCisim = new CheckBox { Text = "Demo: cisim sahneye girsin", Checked = true, AutoSize = true, Font = Theme.F(10f), Margin = new Padding(0, 14, 10, 6) };
            chCisim.CheckedChanged += (s, e) => { Demo.Insan = chCisim.Checked; Demo.Arac = chCisim.Checked; };
            chFoto = new CheckBox { Text = "Hareket olunca fotoğraf çek (Resimler\\FotoKapan)", AutoSize = true, Font = Theme.F(10f), Margin = new Padding(0, 14, 10, 6) };
            Bar.Controls.Add(chCisim); Bar.Controls.Add(chFoto);
            srEsik.Degisti += (s, e) => Yenile(); srMin.Degisti += (s, e) => Yenile();
            TableLayoutPanel t = Izgara(3, 2, 64f, 36f);
            t.Controls.Add(Kart("Canlı: kırmızı çerçeve = hareket eden cisim, yeşil artı = merkezi", picK, null), 0, 0);
            t.Controls.Add(Kart("Hareket maskesi (kare − boş sahne)", picM, SurguKutu(srEsik, srMin)), 1, 0);
            t.Controls.Add(Kart("Otomatik ZOOM: hareket eden bölge", picZ, null), 2, 0);
            Panel p = Kart("Algoritma", metin, null); t.Controls.Add(p, 0, 1); t.SetColumnSpan(p, 3);
            Build(t);
            metin.Text = "FOTO KAPAN: 1) Sahne boşken görüntü alınır (\"Boş Sahneyi Al\"; Demo'da cisim yokken otomatik). 2) Döngüde her kare boş sahneyle çıkarılır; fark eşiği aşan pikseller \"hareket\" sayılır. 3) Hareket eden piksellerin x koordinatları kendi arasında, y koordinatları kendi arasında toplanıp piksel sayısına bölünür → nesnenin merkezi (x̄, ȳ); bu noktaya artı (+) konur. 4) Hareketli piksellerin en küçük/en büyük x ve y değerleri çerçeveyi verir. 5) Çerçevenin içi kırpılıp büyütülerek sağ panelde otomatik zoomlanır. İsterseniz hareket olduğunda fotoğraf otomatik kaydedilir.\n\nKendi deneyiniz: kamerayı sabitleyin, boş sahneyi alın, sonra cisim sahneye girsin.";
            Baslat();
        }

        protected override void KaynakDegisti() { base.KaynakDegisti(); bos = null; }

        protected override void Isle(byte[] s)
        {
            int n = W * H; byte[] g = Aritmetik.Gri(s, n);
            if (bos == null || bos.Length != n)
            {
                if (Kaynak == 0)          // demo: boş sahne, cisimler kapalıyken üretilen kare
                {
                    bool i0 = Demo.Insan, a0 = Demo.Arac; Demo.Insan = false; Demo.Arac = false;
                    byte[] e0 = Demo.Uret(Sira); Demo.Insan = i0; Demo.Arac = a0;
                    bos = Aritmetik.Gri(e0, n);
                }
                else { Goster(picK, s, W, H); Info.Text = "Önce sahne boşken \"Boş Sahneyi Al\" düğmesine basın."; return; }
            }
            bool[] m = Arka.Fark(g, bos, W, H, srEsik.Deger, 1);
            int[] et; List<Blob> L = Nesne.Etiketle(m, W, H, out et);
            bool[] tut = new bool[L.Count + 1]; foreach (Blob b in L) tut[b.Id] = b.Alan >= srMin.Deger;
            double sx = 0, sy = 0; int say = 0, x0 = W, y0 = H, x1 = -1, y1 = -1; bool[] f = new bool[n];
            for (int i = 0; i < n; i++) if (et[i] > 0 && tut[et[i]]) { f[i] = true; int x = i % W, y = i / W; sx += x; sy += y; say++; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            Bitmap k1 = ImageTools.FromBytes(s, W, H);
            if (say > 0)
            {
                double cx = sx / say, cy = sy / say;
                using (Graphics gr = Graphics.FromImage(k1)) { using (Pen p = new Pen(Color.Red, 2)) gr.DrawRectangle(p, x0, y0, x1 - x0 + 1, y1 - y0 + 1); Arti(gr, cx, cy, Color.Lime, 12, 3f); }
                int mx = Math.Max(8, (x1 - x0) / 6), my = Math.Max(8, (y1 - y0) / 6);
                int zx0 = Math.Max(0, x0 - mx), zy0 = Math.Max(0, y0 - my), zx1 = Math.Min(W - 1, x1 + mx), zy1 = Math.Min(H - 1, y1 + my), zw = zx1 - zx0 + 1, zh = zy1 - zy0 + 1;
                byte[] z = new byte[zw * zh * 4];
                for (int y = 0; y < zh; y++) Buffer.BlockCopy(s, ((zy0 + y) * W + zx0) * 4, z, y * zw * 4, zw * 4);
                int sc = Math.Max(1, Math.Min(6, 360 / Math.Max(zw, zh)));
                SetImage(picZ, ImageTools.FromBytes(Aritmetik.Boyutla(z, zw, zh, zw * sc, zh * sc), zw * sc, zh * sc));
                Info.Text = string.Format("HAREKET VAR: merkez ({0:0}, {1:0}), çerçeve {2}x{3} piksel, {4} hareketli piksel", cx, cy, x1 - x0 + 1, y1 - y0 + 1, say);
                if (chFoto.Checked && (DateTime.Now - sonFoto).TotalSeconds >= 2)
                {
                    try
                    {
                        string klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "FotoKapan"); Directory.CreateDirectory(klasor);
                        using (Bitmap kayit = ImageTools.FromBytes(s, W, H)) kayit.Save(Path.Combine(klasor, "foto_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png"), ImageFormat.Png);
                        sonFoto = DateTime.Now; fotoSay++; Info.Text += string.Format("  |  fotoğraf kaydedildi ({0})", fotoSay);
                    }
                    catch (Exception ex) { Info.Text += "  |  kayıt hatası: " + ex.Message; }
                }
            }
            else { SetImage(picZ, null); Info.Text = "Hareket yok."; }
            SetImage(picK, k1); Goster(picM, Aritmetik.BoolRenkli(f, n, false), W, H);
        }
    }

    // ═════════════════════════ HAFTA 9 - ÖDEV 11 (ARKA PLAN RESMİ DÜZELTME: CAM YANSIMASINI KALDIRMA) ═════════════════════════
    public class Hafta09_Odev11 : Hafta05Taban
    {
        private readonly PixelBox picK = new PixelBox(), picA = new PixelBox(), picM = new PixelBox(), picS = new PixelBox();
        private readonly ComboBox cbMod;
        private readonly SurguSatir srEsik = new SurguSatir("Oda/cam ayırma oranı (açık / kapalı)", 110, 600, 200, 100, "x");
        private byte[] kapali, acik; private int W, H, kw, kh; private Point? n1, n2;
        private readonly RichTextBox metin = MetinKutusu();

        public Hafta09_Odev11()
        {
            AddButton("Işık KAPALI (dışarısı)", (s, e) => Yukle(true), 200);
            AddButton("Işık AÇIK (oda + yansıma)", (s, e) => Yukle(false), 220);
            AddLabel("Cam bölgesi:", 100); cbMod = AddCombo2(new[] { "Otomatik (iki resmin farkından)", "Elle dikdörtgen (2 tık)" }, 0, 250);
            cbMod.SelectedIndexChanged += (s, e) => { n1 = n2 = null; Hesapla(); }; srEsik.Degisti += (s, e) => Hesapla();
            picA.MouseClick += (s, e) => { int x, y; if (acik == null || cbMod.SelectedIndex != 1 || !picA.TryGetImagePoint(e.Location, out x, out y)) return; if (n1 == null || n2 != null) { n1 = new Point(x, y); n2 = null; } else n2 = new Point(x, y); Hesapla(); };
            TableLayoutPanel t = Izgara(2, 3, 38f, 38f, 24f);
            t.Controls.Add(Kart("Işık KAPALI: yalnız dışarısı (yansıma yok)", picK, null), 0, 0);
            t.Controls.Add(Kart("Işık AÇIK: oda aydınlık ama camda yansıma var" , picA, null), 1, 0);
            t.Controls.Add(Kart("Cam bölgesi (beyaz) - ışık kapalı resimden alınır", picM, SurguSatir.Kutu(srEsik)), 0, 1);
            t.Controls.Add(Kart("SONUÇ: oda aydınlık + camda yansımasız manzara", picS, null), 1, 1);
            Panel p = Kart("Yöntem", metin, null); t.Controls.Add(p, 0, 2); t.SetColumnSpan(p, 2);
            Build(t);
            metin.Text = "YÖNTEM: İki fotoğraf aynı yerden (sabit kamera) çekilir: 1) oda ışığı kapalı: cam yansıma yapmaz, dışarısı net, oda karanlık; 2) oda ışığı açık: oda aydınlık ama camda odanın yansıması da var. İki resim çıkarılınca (açık − kapalı) oda bölgelerinde fark büyük, camda küçüktür (dışarısı iki resimde de aynı, yalnız yansıma kadar fark). Her pikselde açık/kapalı parlaklık ORANI eşiklenerek (cam ≈ 1-2 kat, oda birkaç kat parlar) CAM BÖLGESİ bulunur (ya da fareyle dikdörtgen çizilir). Sonuç: cam bölgesi ışık kapalı resimden (yansımasız manzara), geri kalan her yer ışık açık resimden (aydınlık oda) alınır; geçiş kenarı yumuşatılır.";
            Info.Text = "Resimler/cam_isik_kapali.png ve cam_isik_acik.png ile deneyin.";
        }

        private void Yukle(bool k)
        {
            byte[] b; int w, h; Bitmap bm = Sec(640, out b, out w, out h);
            if (bm == null) return;
            if (k) { kapali = b; kw = w; kh = h; SetImage(picK, bm); } else { acik = b; W = w; H = h; SetImage(picA, bm); }
            Hesapla();
        }

        private void Hesapla()
        {
            if (kapali == null || acik == null) return;
            int n = W * H; byte[] k = Aritmetik.Boyutla(kapali, kw, kh, W, H); byte[] gk = Aritmetik.Gri(k, n), ga = Aritmetik.Gri(acik, n);
            bool[] cam = new bool[n];
            if (cbMod.SelectedIndex == 0)
            {
                for (int i = 0; i < n; i++) cam[i] = (ga[i] + 8.0) / (gk[i] + 8.0) <= srEsik.Oran;       // ışık açılınca parlaklık çok artmadıysa = cam / dışarısı (oda bölgeleri birkaç kat parlar)
                cam = Nesne.Genislet(Nesne.Genislet(cam, W, H, 0), W, H, 0); cam = Nesne.Asindir(Nesne.Asindir(cam, W, H, 0), W, H, 0);
                cam = Nesne.Asindir(Nesne.Asindir(cam, W, H, 0), W, H, 0); cam = Nesne.Genislet(Nesne.Genislet(cam, W, H, 0), W, H, 0);
                cam = Aritmetik.KucukTemizle(cam, W, H, n / 600);
            }
            else if (n1 != null && n2 != null)
            {
                int x0 = Math.Min(n1.Value.X, n2.Value.X), x1 = Math.Max(n1.Value.X, n2.Value.X), y0 = Math.Min(n1.Value.Y, n2.Value.Y), y1 = Math.Max(n1.Value.Y, n2.Value.Y);
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) cam[y * W + x] = true;
            }
            float[] a = new float[n]; for (int i = 0; i < n; i++) a[i] = cam[i] ? 1f : 0f; a = Aritmetik.Kutu(a, W, H, 2);
            byte[] o = new byte[acik.Length];
            for (int i = 0; i < n; i++) { for (int c = 0; c < 3; c++) o[i * 4 + c] = Aritmetik.K(k[i * 4 + c] * a[i] + acik[i * 4 + c] * (1 - a[i])); o[i * 4 + 3] = 255; }
            Goster(picM, Aritmetik.BoolRenkli(cam, n, false)); Goster(picS, o);
            int say = 0; foreach (bool b in cam) if (b) say++;
            Info.Text = string.Format("Cam bölgesi: {0} piksel (%{1:0.0})", say, 100.0 * say / n);
        }

        private void Goster(PixelBox pb, byte[] s) { SetImage(pb, ImageTools.FromBytes(s, W, H)); }
    }

    // ═════════════════════════ HAFTA 9 - ÖDEV 12 (HAREKET ALGILAMA: KÜÇÜK HAREKETLERİ ELEYEN ALGORİTMA) ═════════════════════════
    public class Hafta09_Odev12 : Hafta09Video
    {
        private readonly PixelBox picH = new PixelBox(), picS = new PixelBox();
        private readonly ComboBox cbRef; private readonly CheckBox chTit;
        private readonly SurguSatir srEsik = new SurguSatir("Hareket eşiği", 8, 80, 30), srMin = new SurguSatir("En küçük cisim alanı (px)", 10, 2000, 200), srAc = new SurguSatir("Açma (gürültü) tekrarı", 0, 4, 1);
        private byte[] onceki, bos; private float[] arka, akt;
        private readonly RichTextBox metin = MetinKutusu();

        public Hafta09_Odev12()
        {
            KaynakKur(0, 0); Demo.Agac = true; Demo.Insan = true; Demo.Arac = true; Demo.Sinek = true;
            AddButton("Boş Sahneyi Al", (s, e) => { byte[] y = Yakala(); if (y != null) bos = Aritmetik.Gri(y, W * H); }, 150);
            AddLabel("Referans:", 70); cbRef = AddCombo2(new[] { "Hareketli ortalama arka plan", "Önceki kare", "Boş sahne (sabit)" }, 0, 230);
            chTit = new CheckBox { Text = "Titreşen bölgeleri (yaprak) ele", Checked = true, AutoSize = true, Font = Theme.F(10f), Margin = new Padding(0, 14, 10, 6) };
            Bar.Controls.Add(chTit);
            srEsik.Degisti += (s, e) => Yenile(); srMin.Degisti += (s, e) => Yenile(); srAc.Degisti += (s, e) => Yenile();
            TableLayoutPanel t = Izgara(2, 2, 62f, 38f);
            t.Controls.Add(Kart("Basit çıkarma: yaprak, sinek, gölge de hareket görünür", picH, SurguSatir.Kutu(srEsik, srMin, srAc)), 0, 0);
            t.Controls.Add(Kart("Filtrelenmiş: yalnız büyük cisimler (artı = ağırlık merkezi)", picS, null), 1, 0);
            Panel p = Kart("Algoritma", metin, null); t.Controls.Add(p, 0, 1); t.SetColumnSpan(p, 2);
            Build(t);
            metin.Text = "SORUN: İki resmi çıkarınca yaprakların oynaması, sinekler, küçük gölgeler de hareket görünür. İnsan/araba gibi BÜYÜK cisimler algılanmalı.\nALGORİTMA: 1) |kare − referans| > eşik. 2) Açma (aşındır + genişlet): 1-2 piksellik gürültü, sinek ve tek tük yaprak noktaları silinir. 3) Parçalar birleştirilir (genişletme), bağlı bileşenler (8 komşuluk) etiketlenir. 4) Alanı \"en küçük cisim alanı\"ndan küçük bölgeler elenir. 5) Aynı yerde sürekli titreşen bölgeler (yaprak, ağaç) bir etkinlik haritasıyla öğrenilir (etkinlik = 0,98·etkinlik + hareket); bölgesinin çoğu titreşim bölgesindeyse cisim elenir. 6) Kalan cisimlerin AĞIRLIK merkezi, piksellerin fark şiddetiyle ağırlıklandırılarak bulunur ve artı (+) konur.\nReferans: hareketli ortalama arka plan (önerilen, ışık yavaş değişse de çalışır), önceki kare (durağan cisim kaybolur, hareketli cismin yalnız kenarları görünür) ya da boş sahne.";
            Baslat();
        }

        protected override void KaynakDegisti() { base.KaynakDegisti(); onceki = null; bos = null; arka = null; akt = null; }

        protected override void Isle(byte[] s)
        {
            int n = W * H; byte[] g = Aritmetik.Gri(s, n);
            if (arka == null || arka.Length != n) { arka = new float[n]; akt = new float[n]; for (int i = 0; i < n; i++) arka[i] = g[i]; }
            byte[] r = null;
            if (cbRef.SelectedIndex == 0) { r = new byte[n]; for (int i = 0; i < n; i++) r[i] = (byte)arka[i]; }
            else if (cbRef.SelectedIndex == 1) r = onceki; else r = bos;
            onceki = g;
            if (r == null || r.Length != n) { Goster(picH, s, W, H); Goster(picS, s, W, H); Info.Text = cbRef.SelectedIndex == 2 ? "Önce \"Boş Sahneyi Al\"." : "İlk kare alındı."; return; }
            bool[] ham = new bool[n]; for (int i = 0; i < n; i++) ham[i] = Math.Abs(g[i] - r[i]) > srEsik.Deger;
            bool[] m = Arka.Fark(g, r, W, H, srEsik.Deger, srAc.Deger);
            for (int i = 0; i < n; i++) { akt[i] = akt[i] * 0.98f + (m[i] ? 1f : 0f); if (cbRef.SelectedIndex == 0) arka[i] = arka[i] * 0.96f + g[i] * 0.04f; }
            bool[] bolge = new bool[n]; for (int i = 0; i < n; i++) bolge[i] = akt[i] > 14;
            bolge = Nesne.Genislet(Nesne.Genislet(bolge, W, H, 0), W, H, 0);
            bool[] bir = Nesne.Genislet(Nesne.Genislet(Nesne.Genislet(m, W, H, 0), W, H, 0), W, H, 0);
            int[] et; List<Blob> L = Nesne.Etiketle(bir, W, H, out et);
            int[] sayi = new int[L.Count + 1], bsay = new int[L.Count + 1];
            double[] sx = new double[L.Count + 1], sy = new double[L.Count + 1], sw = new double[L.Count + 1];
            for (int i = 0; i < n; i++)
            {
                if (et[i] == 0) continue;
                if (bolge[i]) bsay[et[i]]++;
                if (m[i]) { sayi[et[i]]++; double wgt = Math.Abs(g[i] - r[i]); sx[et[i]] += wgt * (i % W); sy[et[i]] += wgt * (i / W); sw[et[i]] += wgt; }
            }
            Bitmap k1 = ImageTools.FromBytes(Aritmetik.BoolRenkli(ham, n, false), W, H), k2 = ImageTools.FromBytes(s, W, H);
            int kabul = 0, elenen = 0; bool ogren = Sira < 70 && chTit.Checked;
            using (Graphics g2 = Graphics.FromImage(k2))
            {
                foreach (Blob b in L)
                {
                    bool tit = chTit.Checked && !ogren && bsay[b.Id] >= 0.5 * b.Alan;
                    if (sayi[b.Id] >= srMin.Deger && !tit)
                    {
                        kabul++; using (Pen p = new Pen(Color.Lime, 2)) g2.DrawRectangle(p, b.X0, b.Y0, b.Gen, b.Yuk);
                        if (sw[b.Id] > 0) Arti(g2, sx[b.Id] / sw[b.Id], sy[b.Id] / sw[b.Id], Color.Red, 11, 3f);
                    }
                    else { elenen++; g2.DrawRectangle(Pens.Gray, b.X0, b.Y0, b.Gen, b.Yuk); }
                }
            }
            SetImage(picH, k1); SetImage(picS, k2);
            Info.Text = (ogren ? "Titreşim bölgeleri öğreniliyor...  |  " : "") + string.Format("{0} büyük cisim algılandı, {1} küçük/titreşen hareket elendi (yaprak, sinek, gürültü)", kabul, elenen);
        }
    }

    // ═════════════════════════ HAFTA 9 - ARAŞTIRMA 2 (FOURIER, LOGARİTMA, HİSTOGRAM EŞİTLEME, FREKANS FİLTRESİ) ═════════════════════════
    public class Hafta09_Arastirma02 : Hafta05Taban
    {
        private const int N = 256;
        private readonly TabControl tab = new TabControl { Dock = DockStyle.Fill, Font = Theme.F(10.5f, FontStyle.Bold) };
        private byte[] src; private int W, H;
        private double[] gri, fr, fi;                       // 256x256 gri (0-255) ve FFT (merkezlenmemiş)
        private readonly PixelBox[] f = new PixelBox[3], l = new PixelBox[4], hq = new PixelBox[4], ff = new PixelBox[4];
        private readonly SurguSatir srC = new SurguSatir("Log sabiti c", 20, 400, 100, 100, "x"), srD = new SurguSatir("Kesim yarıçapı D0", 1, 120, 30), srB = new SurguSatir("Bant genişliği", 2, 80, 20);
        private ComboBox cbTur, cbSekil;

        public Hafta09_Arastirma02()
        {
            AddButton("Resim Yükle", (s, e) => ResimAc(), 130);
            for (int i = 0; i < 3; i++) f[i] = new PixelBox(); for (int i = 0; i < 4; i++) { l[i] = new PixelBox(); hq[i] = new PixelBox(); ff[i] = new PixelBox(); }
            srC.Degisti += (s, e) => LogGoster(); srD.Degisti += (s, e) => FiltreGoster(); srB.Degisti += (s, e) => FiltreGoster();

            Sayfa("1) Fourier Dönüşümü", new[] { "Orijinal (256x256 gri)", "Genlik spektrumu  log(1+|F|)  (merkez = düşük frekans)", "Ters Fourier dönüşümü (geri kazanılan resim)" }, f, null, FourierMetni);
            Sayfa("2) Logaritma Operatörü", new[] { "Orijinal (gri)", "Log operatörü sonucu", "Fourier genliği - doğrusal ölçek (neredeyse siyah)", "Fourier genliği - log operatörlü" }, l, SurguSatir.Kutu(srC), LogMetni);
            Sayfa("3) Histogram Eşitleme", new[] { "Orijinal (gri)", "Eşitlenmiş (gri)", "Eşitlenmiş (renkli: yalnız parlaklık kanalı)", "Histogramlar: önce (mavi) / sonra (kırmızı)" }, hq, null, HistMetni);
            cbTur = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Font = Theme.F(10.5f), Dock = DockStyle.Top };
            cbTur.Items.AddRange(new object[] { "Alçak geçiren", "Yüksek geçiren", "Bant geçiren", "Bant durduran" }); cbTur.SelectedIndex = 0;
            cbSekil = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Font = Theme.F(10.5f), Dock = DockStyle.Top };
            cbSekil.Items.AddRange(new object[] { "İdeal", "Gauss", "Butterworth (n=2)" }); cbSekil.SelectedIndex = 1;
            cbTur.SelectedIndexChanged += (s, e) => FiltreGoster(); cbSekil.SelectedIndexChanged += (s, e) => FiltreGoster();
            Panel kontrol = new Panel { Height = 38 * 2 + 62, BackColor = Color.White };
            kontrol.Controls.Add(srB); kontrol.Controls.Add(srD); kontrol.Controls.Add(cbSekil); kontrol.Controls.Add(cbTur);
            Sayfa("4) Frekans Filtresi", new[] { "Orijinal (gri)", "Filtre H(u,v) (beyaz = geçen frekans)", "Filtrelenmiş spektrum", "Sonuç (ters dönüşüm)" }, ff, kontrol, FiltreMetni);
            Build(tab);
            Info.Text = "Bir resim yükleyin; dört konunun uygulaması ve Türkçe belgeleri sekmelerde.";
        }

        private void Sayfa(string baslik, string[] basliklar, PixelBox[] pb, Control alt, string metin)
        {
            TabPage tp = new TabPage(baslik) { BackColor = Theme.Bg };
            TableLayoutPanel t = Izgara(pb.Length, 2, 56f, 44f);
            for (int i = 0; i < pb.Length; i++) t.Controls.Add(Kart(basliklar[i], pb[i], i == pb.Length - 1 ? alt : null), i, 0);
            RichTextBox r = MetinKutusu(); r.Text = metin; r.Font = Theme.F(10f);
            Panel p = Kart("Türkçe belge", r, null); t.Controls.Add(p, 0, 1); t.SetColumnSpan(p, pb.Length);
            tp.Controls.Add(t); tab.TabPages.Add(tp);
        }

        private void ResimAc()
        {
            byte[] b; int w, h; Bitmap bm = Sec(512, out b, out w, out h);
            if (bm == null) return; bm.Dispose(); src = b; W = w; H = h;
            byte[] k = Aritmetik.Boyutla(b, w, h, N, N), g = Aritmetik.Gri(k, N * N);
            gri = new double[N * N]; for (int i = 0; i < gri.Length; i++) gri[i] = g[i];
            fr = (double[])gri.Clone(); fi = new double[N * N]; Fft.Iki(fr, fi, N, false);
            FourierGoster(); LogGoster(); HistGoster(); FiltreGoster();
            Info.Text = "256x256 gri resim üzerinde FFT hesaplandı.";
        }

        private static byte[] Gri256(double[] a) { byte[] o = new byte[N * N]; for (int i = 0; i < o.Length; i++) o[i] = Aritmetik.K(a[i]); return Aritmetik.GridenRenkli(o, N * N); }
        private static Bitmap B(byte[] s) { return ImageTools.FromBytes(s, N, N); }

        private double[] Genlik()          // |F| merkezlenmiş
        {
            double[] m = new double[N * N]; for (int i = 0; i < m.Length; i++) m[i] = Math.Sqrt(fr[i] * fr[i] + fi[i] * fi[i]);
            Fft.Kaydir(m, N); return m;
        }

        private static byte[] Olcekle(double[] a, bool log, double c)
        {
            double mx = 0; foreach (double v in a) mx = Math.Max(mx, v); byte[] o = new byte[N * N];
            double c0 = 255.0 / Math.Log(1 + mx);
            for (int i = 0; i < o.Length; i++) o[i] = Aritmetik.K(log ? c * c0 * Math.Log(1 + a[i]) : a[i] / mx * 255.0);
            return Aritmetik.GridenRenkli(o, N * N);
        }

        private void FourierGoster()
        {
            if (gri == null) return;
            SetImage(f[0], B(Gri256(gri))); SetImage(f[1], B(Olcekle(Genlik(), true, 1)));
            double[] r = (double[])fr.Clone(), im = (double[])fi.Clone(); Fft.Iki(r, im, N, true); SetImage(f[2], B(Gri256(r)));
        }

        private void LogGoster()
        {
            if (gri == null) return;
            // görüntüye log operatörü: s = c · c0 · log(1 + r),  c0 = 255 / log(256)
            double c0 = 255.0 / Math.Log(256), c = srC.Oran; byte[] o = new byte[N * N];
            for (int i = 0; i < o.Length; i++) o[i] = Aritmetik.K(c * c0 * Math.Log(1 + gri[i]));
            SetImage(l[0], B(Gri256(gri))); SetImage(l[1], B(Aritmetik.GridenRenkli(o, N * N)));
            double[] g = Genlik(); SetImage(l[2], B(Olcekle(g, false, 1))); SetImage(l[3], B(Olcekle(g, true, c)));
        }

        private static byte[] EsitleLut(byte[] g, int n)
        {
            int[] h = new int[256]; for (int i = 0; i < n; i++) h[g[i]]++;
            int cdfMin = 0; long c = 0; long[] cdf = new long[256]; for (int v = 0; v < 256; v++) { c += h[v]; cdf[v] = c; if (cdfMin == 0 && h[v] > 0) cdfMin = (int)c; }
            byte[] lut = new byte[256]; for (int v = 0; v < 256; v++) lut[v] = n == cdfMin ? (byte)v : Aritmetik.K((cdf[v] - cdfMin) * 255.0 / (n - cdfMin));
            return lut;
        }

        private static Bitmap Histogramlar(byte[] a, byte[] b, int n)
        {
            int[] ha = new int[256], hb = new int[256]; for (int i = 0; i < n; i++) { ha[a[i]]++; hb[b[i]]++; }
            Bitmap bm = new Bitmap(512, 400);
            using (Graphics g = Graphics.FromImage(bm))
            {
                g.Clear(Color.White); int mx = 1; for (int i = 0; i < 256; i++) mx = Math.Max(mx, Math.Max(ha[i], hb[i]));
                using (Pen pa = new Pen(Color.FromArgb(37, 99, 235), 1.6f)) using (Pen pb = new Pen(Color.FromArgb(220, 38, 38), 1.6f))
                    for (int i = 0; i < 256; i++) { g.DrawLine(pa, 10 + i * 2, 190, 10 + i * 2, 190 - ha[i] * 175f / mx); g.DrawLine(pb, 10 + i * 2, 390, 10 + i * 2, 390 - hb[i] * 175f / mx); }
                g.DrawString("Önce", new Font("Segoe UI", 9f, FontStyle.Bold), Brushes.Blue, 8, 4); g.DrawString("Sonra (eşitlenmiş)", new Font("Segoe UI", 9f, FontStyle.Bold), Brushes.Red, 8, 204);
            }
            return bm;
        }

        private void HistGoster()
        {
            if (src == null) return;
            int n = W * H; byte[] g = Aritmetik.Gri(src, n), lut = EsitleLut(g, n), e = new byte[n]; for (int i = 0; i < n; i++) e[i] = lut[g[i]];
            byte[] renk = new byte[src.Length];
            for (int i = 0; i < n; i++)                         // YCbCr: yalnız Y eşitlenir, renk (Cb, Cr) korunur
            {
                double R = src[i * 4 + 2], G = src[i * 4 + 1], Bl = src[i * 4], y = 0.299 * R + 0.587 * G + 0.114 * Bl, cb = Bl - y, cr = R - y, y2 = lut[Aritmetik.K(y)];
                renk[i * 4 + 2] = Aritmetik.K(y2 + cr); renk[i * 4] = Aritmetik.K(y2 + cb); renk[i * 4 + 1] = Aritmetik.K((y2 - 0.299 * (y2 + cr) - 0.114 * (y2 + cb)) / 0.587); renk[i * 4 + 3] = 255;
            }
            SetImage(hq[0], ImageTools.FromBytes(Aritmetik.GridenRenkli(g, n), W, H)); SetImage(hq[1], ImageTools.FromBytes(Aritmetik.GridenRenkli(e, n), W, H));
            SetImage(hq[2], ImageTools.FromBytes(renk, W, H)); SetImage(hq[3], Histogramlar(g, e, n));
        }

        private double Hfn(int u, int v)
        {
            double d = Math.Sqrt((u - N / 2) * (u - N / 2) + (v - N / 2) * (v - N / 2)), d0 = srD.Deger, w = srB.Deger; int tur = cbTur.SelectedIndex, sk = cbSekil.SelectedIndex;
            double alcak = sk == 0 ? (d <= d0 ? 1 : 0) : (sk == 1 ? Math.Exp(-d * d / (2 * d0 * d0)) : 1.0 / (1 + Math.Pow(d / d0, 4)));
            if (tur == 0) return alcak; if (tur == 1) return 1 - alcak;
            double bant;
            if (sk == 0) bant = Math.Abs(d - d0) <= w / 2 ? 1 : 0;
            else if (sk == 1) bant = d < 1e-9 ? 0 : Math.Exp(-Math.Pow((d * d - d0 * d0) / (d * w), 2));
            else bant = d < 1e-9 ? 0 : 1.0 / (1 + Math.Pow(d * w / (Math.Abs(d * d - d0 * d0) + 1e-9), 4));
            return tur == 2 ? bant : 1 - bant;
        }

        private void FiltreGoster()
        {
            if (gri == null) return;
            double[] H0 = new double[N * N]; for (int v = 0; v < N; v++) for (int u = 0; u < N; u++) H0[v * N + u] = Hfn(u, v);
            double[] sr = (double[])fr.Clone(), si = (double[])fi.Clone(); Fft.Kaydir(sr, N); Fft.Kaydir(si, N);
            double[] gen = new double[N * N]; for (int i = 0; i < gen.Length; i++) { sr[i] *= H0[i]; si[i] *= H0[i]; gen[i] = Math.Sqrt(sr[i] * sr[i] + si[i] * si[i]); }
            Fft.Kaydir(sr, N); Fft.Kaydir(si, N); Fft.Iki(sr, si, N, true);
            double[] o = (double[])sr.Clone();
            if (cbTur.SelectedIndex == 1 || cbTur.SelectedIndex == 2)       // yüksek / bant geçiren: negatifler için min-max
            { double mn = double.MaxValue, mx = double.MinValue; foreach (double v in o) { mn = Math.Min(mn, v); mx = Math.Max(mx, v); } for (int i = 0; i < o.Length; i++) o[i] = (o[i] - mn) / Math.Max(1e-9, mx - mn) * 255; }
            double[] hv = new double[N * N]; for (int i = 0; i < hv.Length; i++) hv[i] = H0[i] * 255;
            SetImage(ff[0], B(Gri256(gri))); SetImage(ff[1], B(Gri256(hv))); SetImage(ff[2], B(Olcekle(gen, true, 1))); SetImage(ff[3], B(Gri256(o)));
        }

        private const string FourierMetni =
            "FOURIER DÖNÜŞÜMÜ (Fourier Transform)\n" +
            "• Ne yapar? Görüntüyü uzaysal (piksel) alandan FREKANS alanına taşır. Görüntü, farklı frekans, genlik ve fazdaki sinüs/kosinüs dalgalarının toplamı olarak ifade edilir. Frekans alanındaki her nokta, uzaysal görüntüdeki belli bir sıklık ve yöndeki değişimin ne kadar bulunduğunu söyler.\n" +
            "• İki boyutlu ayrık Fourier dönüşümü (N x N resim): F(k,l) = Σ_i Σ_j f(i,j) · e^( −i2π (k·i/N + l·j/N) ).   Ters dönüşüm: f(a,b) = (1/N²) Σ_k Σ_l F(k,l) · e^( i2π (k·a/N + l·b/N) ). F karmaşık sayıdır: genlik |F| ve faz içerir; resmi tam geri kazanmak için ikisi de gerekir.\n" +
            "• Görüntünün merkezinde DC bileşeni (ortalama parlaklık) vardır; merkeze yakın noktalar düşük frekanslar (yumuşak, yavaş değişen alanlar), uzak noktalar yüksek frekanslar (kenarlar, ince doku, gürültü) demektir. Spektrumdaki parlak çizgiler, resimdeki kenarlara/tekrarlı desenlere dik doğrultudadır.\n" +
            "• Genlik spektrumunun aralığı çok geniş olduğundan görüntülenirken logaritma uygulanır (2. sekmeye bakın).\n" +
            "• Dönüşüm ayrılabilirdir: önce her satıra, sonra her sütuna 1 boyutlu FFT uygulanır (hız N² log N). Bu programda kendi yazdığımız radix-2 FFT kullanılıyor (resim 256x256'ya ölçeklenir).\n" +
            "• Kullanım: frekans alanında filtreleme (4. sekme), evrişimin hızlandırılması, desen/yön analizi, sıkıştırma. Ters dönüşümün (sağdaki resim) orijinalle aynı çıkması dönüşümün doğruluğunu gösterir.";

        private const string LogMetni =
            "LOGARİTMA OPERATÖRÜ (Logarithm Operator)\n" +
            "• Ne yapar? Piksel değerlerinin dinamik aralığını sıkıştırır: Q(i,j) = c · log( 1 + |P(i,j)| ). Burada c ölçekleme sabitidir; çıkışın 0-255 aralığına sığması için c = 255 / log(1 + maksimum değer) seçilir. (+1 değeri log(0)'ı önler.)\n" +
            "• Nasıl çalışır? Logaritma eğrisi koyu (küçük) değerleri güçlü şekilde açar, parlak (büyük) değerleri sıkıştırır. Böylece çok parlak bir noktanın yanında kalan zayıf ayrıntılar görünür olur. Fourier spektrumu gibi, birkaç çok büyük değerin yanında binlerce küçük değer taşıyan veriler logaritma olmadan neredeyse siyah görünür (3. resim); logaritma ile bütün yapı seçilir (4. resim).\n" +
            "• Sürgü c değerini değiştirir: büyük c görüntüyü daha parlak yapar. Sonuç 255'i aşarsa kırpılır.\n" +
            "• Not: logaritmanın tersi üsteldir (exp). Çarpımsal bir ışık etkisini toplamsal hâle getirdiği için homomorfik filtrelemede de kullanılır. Gamma düzeltmesi (γ<1) benzer bir etki verir ama ayarlanabilir şekildedir.";

        private const string HistMetni =
            "HİSTOGRAM EŞİTLEME (Histogram Equalization)\n" +
            "• Ne yapar? Kontrastı otomatik artırır: pikselleri öyle yeniden eşler ki çıkış histogramı yaklaşık DÜZ olur (her gri seviyede benzer sayıda piksel). Değerlerin dar bir aralığa sıkıştığı (soluk, düşük kontrastlı) resimlerde çok etkilidir.\n" +
            "• Nasıl? Girişin histogramından kümülatif dağılım fonksiyonu (CDF) hesaplanır. Yeni değer: s(v) = yuvarla( (L−1) · (CDF(v) − CDFmin) / (N − CDFmin) ), L = 256 seviye, N = piksel sayısı. Çok sık görülen gri seviyeler birbirinden uzaklaştırılır, seyrek olanlar sıkıştırılır.\n" +
            "• Renkli resimlerde her kanalı ayrı eşitlemek renkleri bozar. Bu yüzden resim parlaklık (Y) ve renk (Cb, Cr) bileşenlerine ayrılır, yalnız parlaklık eşitlenir, sonra geri çevrilir (3. resim).\n" +
            "• Sınırlar: işlem ayrık olduğundan histogram tam düz olmaz; gürültüyü de büyütebilir; resmin tamamına tek bir dönüşüm uygular (yerel kontrast için uyarlamalı yöntemler vardır). Dönüşüm tekdüzedir: parlaklık sırası bozulmaz.";

        private const string FiltreMetni =
            "FREKANS FİLTRESİ (Frequency Filter)\n" +
            "• Ne yapar? Filtreleme uzaysal alanda evrişimle yapılabildiği gibi frekans alanında da yapılır: g = F⁻¹{ F{f} · H }. Resmin Fourier dönüşümü alınır, filtre fonksiyonu H(u,v) ile nokta nokta çarpılır, ters dönüşüm alınır. (Evrişim teoremi: uzaysal evrişim = frekansta çarpma; büyük çekirdeklerde frekans alanı daha hızlıdır.)\n" +
            "• Alçak geçiren: yüksek frekansları keser → bulanıklaştırma, gürültü azaltma. Yüksek geçiren: düşük frekansları keser → kenarlar ve ince ayrıntılar, keskinleştirme (H = 1 − alçak geçiren). Bant geçiren: yalnız belli bir frekans halkasını geçirir; bant durduran: o halkayı keser (H = 1 − bant geçiren), örn. periyodik gürültüyü silmek için.\n" +
            "• Filtre şekilleri (D = merkezden uzaklık, D0 = kesim frekansı): İDEAL: D ≤ D0 ise 1, değilse 0 (keskin kesim, görüntüde halka/ringing artefaktı oluşturur). GAUSS: H = exp(−D² / 2D0²) (yumuşak geçiş, halka yok). BUTTERWORTH: H = 1 / (1 + (D/D0)^(2n)) (n derece; n büyüdükçe ideale yaklaşır, küçükken Gauss gibi yumuşaktır).\n" +
            "• Sürgüyle D0 (ve bant filtrelerinde genişlik) değiştirilince sonucun anında nasıl değiştiği gözlenir. İdeal alçak geçirende D0 küçüldükçe görüntü bulanır ve halkalar belirir; Gauss'ta halka oluşmaz.";
    }
}
