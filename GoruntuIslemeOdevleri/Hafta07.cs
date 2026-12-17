#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ MATRİS YAPISI (List<int[,]>) ═════════════════════════
    // Ödev 6'daki örnek programın yapısı: matrisler bir LİSTEDE tutulur, her eleman 3x3'lük bir tamsayı dizisidir.
    // Aynı yapı Ödev 1-5'te de kullanılır (Sobel: 2 matris, Compass: 8 matris).
    public static class Matrisler
    {
        public static readonly string[] CompassAdlari = { "Prewitt (Robinson)", "Sobel", "Kirsch", "Compass (klasik, -2 merkez)" };

        // Halka sırası (saat yönünün tersi, y yukarı): D, KD, K, KB, B, GB, G, GD  (satır, sütun)
        private static readonly int[,] Halka = { { 1, 2 }, { 0, 2 }, { 0, 1 }, { 0, 0 }, { 1, 0 }, { 2, 0 }, { 2, 1 }, { 2, 2 } };

        /// <summary>Doğu yönündeki (gradyan +x'e bakan) taban matris.</summary>
        public static int[,] Taban(int set)
        {
            if (set == 0) return new[,] { { -1, 0, 1 }, { -1, 0, 1 }, { -1, 0, 1 } };
            if (set == 1) return new[,] { { -1, 0, 1 }, { -2, 0, 2 }, { -1, 0, 1 } };
            if (set == 3) return new[,] { { -1, 1, 1 }, { -1, -2, 1 }, { -1, 1, 1 } };      // slayttaki "Compass matrisi" (-1 -1 -1 / 1 -2 1 / 1 1 1) doğu yönüne çevrilmiş hâli
            return new[,] { { -3, -3, 5 }, { -3, 0, 5 }, { -3, -3, 5 } };
        }

        /// <summary>Normalizasyon: pozitif katsayılar toplamı (tepki, gri seviye farkı ölçeğine getirilir).</summary>
        public static double Norm(int set) { return set == 0 ? 3 : (set == 1 ? 4 : (set == 3 ? 5 : 15)); }

        /// <summary>COMPASS: taban matrisin dış halkası 45° adımlarla döndürülerek 8 matris üretilir. k. matris, açısı k·45° olan gradyana en büyük tepkiyi verir.</summary>
        public static List<int[,]> Compass(int set)
        {
            List<int[,]> liste = new List<int[,]>();
            int[,] m = Taban(set);
            for (int k = 0; k < 8; k++)
            {
                liste.Add((int[,])m.Clone());
                int[,] y = (int[,])m.Clone();
                for (int i = 0; i < 8; i++) y[Halka[(i + 1) % 8, 0], Halka[(i + 1) % 8, 1]] = m[Halka[i, 0], Halka[i, 1]];
                m = y;
            }
            return liste;
        }

        /// <summary>Gradyan matris çifti: [0] = Gx (x yönünde artış), [1] = Gy (yukarı yönde artış).</summary>
        public static List<int[,]> Gradyan(int tur)
        {
            List<int[,]> l = new List<int[,]>();
            if (tur == 0) { l.Add(new[,] { { -1, 0, 1 }, { -2, 0, 2 }, { -1, 0, 1 } }); l.Add(new[,] { { 1, 2, 1 }, { 0, 0, 0 }, { -1, -2, -1 } }); }          // Sobel
            else if (tur == 1) { l.Add(new[,] { { -1, 0, 1 }, { -1, 0, 1 }, { -1, 0, 1 } }); l.Add(new[,] { { 1, 1, 1 }, { 0, 0, 0 }, { -1, -1, -1 } }); }    // Prewitt
            else { l.Add(new[,] { { -3, 0, 3 }, { -10, 0, 10 }, { -3, 0, 3 } }); l.Add(new[,] { { 3, 10, 3 }, { 0, 0, 0 }, { -3, -10, -3 } }); }             // Scharr
            return l;
        }

        public static double GradyanNorm(int tur) { return tur == 0 ? 4 : (tur == 1 ? 3 : 16); }

        public static string Yaz(int[,] m)
        {
            StringBuilder sb = new StringBuilder();
            for (int j = 0; j < 3; j++) sb.AppendFormat("   [{0,4}{1,4}{2,4} ]\n", m[j, 0], m[j, 1], m[j, 2]);
            return sb.ToString();
        }
    }

    public class KenarSonuc
    {
        public float[] Mag;     // kenar şiddeti (yaklaşık 0-255 ölçeği)
        public float[] Aci;     // gradyan yönü (derece, 0-360, y yukarı); yoksa null
        public bool Ikili;      // zaten ikili (Canny)
    }

    // ═════════════════════════ KENAR BULMA ALGORİTMALARI ═════════════════════════
    public static class Kenar
    {
        public static readonly string[] Adlar =
        {
            "Sobel", "Prewitt", "Canny", "Bulanıklaştırma ile", "Aşındırma ile",
            "Roberts", "Laplace", "LoG (Laplace of Gauss)", "Scharr",
            "Compass (Kirsch)", "Compass (Sobel)", "Compass (Robinson/Prewitt)",
            "Compass (klasik, -2 merkez)", "Netleştirme farkı", "Sobel |Gx|+|Gy| (hızlı formül)", "Sobel Gx (dikey çizgiler)", "Sobel Gy (yatay çizgiler)"
        };

        public static float[] Gri(byte[] s, int w, int h)
        {
            float[] g = new float[w * h];
            for (int i = 0; i < g.Length; i++) g[i] = 0.299f * s[i * 4 + 2] + 0.587f * s[i * 4 + 1] + 0.114f * s[i * 4];
            return g;
        }

        private static int C(int v, int n) { return v < 0 ? 0 : (v >= n ? n - 1 : v); }

        /// <summary>3x3 korelasyon (matris, piksel komşuluğu üzerinde dolaştırılır, çarpımlar toplanır).</summary>
        public static float[] Korelasyon(float[] g, int w, int h, int[,] K)
        {
            float[] o = new float[w * h];
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    float t = 0;
                    for (int j = 0; j < 3; j++)
                        for (int i = 0; i < 3; i++)
                            if (K[j, i] != 0) t += K[j, i] * g[C(y + j - 1, h) * w + C(x + i - 1, w)];
                    o[y * w + x] = t;
                }
            });
            return o;
        }

        public static float[] GaussGri(float[] g, int w, int h, double sigma)
        {
            int r = (int)Math.Ceiling(3 * sigma), k = 2 * r + 1;
            double[] ker = new double[k]; double top = 0;
            for (int i = 0; i < k; i++) { ker[i] = Math.Exp(-(i - r) * (i - r) / (2 * sigma * sigma)); top += ker[i]; }
            for (int i = 0; i < k; i++) ker[i] /= top;
            float[] t = new float[w * h], o = new float[w * h];
            Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { double a = 0; for (int i = 0; i < k; i++) a += ker[i] * g[y * w + C(x + i - r, w)]; t[y * w + x] = (float)a; } });
            Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { double a = 0; for (int i = 0; i < k; i++) a += ker[i] * t[C(y + i - r, h) * w + x]; o[y * w + x] = (float)a; } });
            return o;
        }

        /// <summary>İki matrisli gradyan (Sobel, Prewitt, Scharr): şiddet = √(gx²+gy²), yön = atan2(gy, gx).</summary>
        public static KenarSonuc Gradyan(float[] g, int w, int h, int tur)
        {
            List<int[,]> M = Matrisler.Gradyan(tur);
            float[] gx = Korelasyon(g, w, h, M[0]), gy = Korelasyon(g, w, h, M[1]);
            double norm = Matrisler.GradyanNorm(tur);
            KenarSonuc r = new KenarSonuc { Mag = new float[w * h], Aci = new float[w * h] };
            for (int i = 0; i < g.Length; i++)
            {
                r.Mag[i] = (float)(Math.Sqrt(gx[i] * gx[i] + gy[i] * gy[i]) / norm);
                double a = Math.Atan2(gy[i], gx[i]) * 180 / Math.PI; if (a < 0) a += 360;
                r.Aci[i] = (float)a;
            }
            return r;
        }

        /// <summary>COMPASS: 8 matrisin her biri uygulanır, en büyük tepkiyi veren matris kenarın yönünü verir. enterpolasyon = komşu iki matrisin tepkisiyle 45°'den daha ince açı.</summary>
        public static KenarSonuc Pusula(float[] g, int w, int h, int set, bool enterpolasyon)
        {
            List<int[,]> M = Matrisler.Compass(set);
            double norm = Matrisler.Norm(set);
            float[][] r = new float[8][];
            for (int k = 0; k < 8; k++) r[k] = Korelasyon(g, w, h, M[k]);
            KenarSonuc s = new KenarSonuc { Mag = new float[w * h], Aci = new float[w * h] };
            for (int i = 0; i < g.Length; i++)
            {
                int en = 0; float v = r[0][i];
                for (int k = 1; k < 8; k++) if (r[k][i] > v) { v = r[k][i]; en = k; }
                s.Mag[i] = (float)(Math.Max(0, v) / norm);
                double a = en * 45.0;
                if (enterpolasyon)
                {
                    double rm = r[(en + 7) % 8][i], r0 = r[en][i], rp = r[(en + 1) % 8][i], den = rm - 2 * r0 + rp;
                    double d = Math.Abs(den) > 1e-9 ? 0.5 * (rm - rp) / den : 0;
                    a += Math.Max(-0.5, Math.Min(0.5, d)) * 45.0;
                }
                a %= 360; if (a < 0) a += 360;
                s.Aci[i] = (float)a;
            }
            return s;
        }

        /// <summary>CANNY: 1) Gauss ile yumuşat  2) Sobel gradyan  3) Maksimum olmayanları bastır (ince kenar)  4) çift eşik  5) histerezis (güçlü kenara bağlı zayıf kenarlar).</summary>
        public static KenarSonuc Canny(float[] g, int w, int h)
        {
            float[] b = GaussGri(g, w, h, 1.4);
            KenarSonuc gr = Gradyan(b, w, h, 0);
            float[] nms = new float[w * h];
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int p = y * w + x;
                    double a = gr.Aci[p] * Math.PI / 180;
                    int dx = (int)Math.Round(Math.Cos(a)), dy = (int)Math.Round(-Math.Sin(a));
                    float m = gr.Mag[p];
                    if (m >= gr.Mag[(y + dy) * w + x + dx] && m >= gr.Mag[(y - dy) * w + x - dx]) nms[p] = m;
                }
            float[] sirali = new float[w * h]; Array.Copy(gr.Mag, sirali, sirali.Length); Array.Sort(sirali);
            double p99 = sirali[(int)(sirali.Length * 0.99)];
            double yuksek = Math.Max(8, 0.35 * p99), dusuk = 0.4 * yuksek;
            byte[] durum = new byte[w * h];          // 0: yok, 1: zayıf, 2: güçlü/kabul
            Stack<int> st = new Stack<int>();
            for (int i = 0; i < nms.Length; i++)
            {
                if (nms[i] >= yuksek) { durum[i] = 2; st.Push(i); }
                else if (nms[i] >= dusuk) durum[i] = 1;
            }
            while (st.Count > 0)
            {
                int p = st.Pop(); int x = p % w, y = p / w;
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        int xx = x + i, yy = y + j;
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                        int q = yy * w + xx;
                        if (durum[q] == 1) { durum[q] = 2; st.Push(q); }
                    }
            }
            KenarSonuc r = new KenarSonuc { Mag = new float[w * h], Aci = gr.Aci, Ikili = true };
            for (int i = 0; i < durum.Length; i++) r.Mag[i] = durum[i] == 2 ? 255 : 0;
            return r;
        }

        public static KenarSonuc Calistir(int algo, byte[] s, int w, int h)
        {
            float[] g = Gri(s, w, h);
            switch (algo)
            {
                case 0: return Gradyan(g, w, h, 0);
                case 1: return Gradyan(g, w, h, 1);
                case 2: return Canny(g, w, h);
                case 3:     // BULANIKLAŞTIRMA İLE: |orijinal - bulanık| (yüksek frekanslar = kenarlar)
                    {
                        float[] b = GaussGri(g, w, h, 1.4); KenarSonuc r = new KenarSonuc { Mag = new float[w * h] };
                        for (int i = 0; i < g.Length; i++) r.Mag[i] = Math.Abs(g[i] - b[i]) * 2f;
                        return r;
                    }
                case 4:     // AŞINDIRMA / GENİŞLETME İLE (Hafta 8 notları): siyah-beyaz yap (eşik 128), siyah bölgeyi 1 piksel genişlet, orijinal siyah-beyazdan çıkar
                    {
                        KenarSonuc r = new KenarSonuc { Mag = new float[w * h], Ikili = true };
                        bool[] beyaz = new bool[w * h];
                        for (int i = 0; i < beyaz.Length; i++) beyaz[i] = g[i] > 128;
                        Parallel.For(0, h, y =>
                        {
                            for (int x = 0; x < w; x++)
                            {
                                if (!beyaz[y * w + x]) continue;                       // yalnızca beyaz pikseller siyaha dönebilir
                                bool komsuSiyah = false;                              // 3x3 komşuluğunda siyah var mı? (genişleyen siyah bölge)
                                for (int j = -1; j <= 1 && !komsuSiyah; j++) for (int i = -1; i <= 1; i++) if (!beyaz[C(y + j, h) * w + C(x + i, w)]) { komsuSiyah = true; break; }
                                if (komsuSiyah) r.Mag[y * w + x] = 255;               // |orijinal - genişletilmiş| = 255
                            }
                        });
                        return r;
                    }
                case 5:     // ROBERTS (2x2 çapraz fark)
                    {
                        KenarSonuc r = new KenarSonuc { Mag = new float[w * h] };
                        for (int y = 0; y < h - 1; y++)
                            for (int x = 0; x < w - 1; x++)
                            {
                                float a = g[y * w + x] - g[(y + 1) * w + x + 1], b = g[y * w + x + 1] - g[(y + 1) * w + x];
                                r.Mag[y * w + x] = (float)Math.Sqrt(a * a + b * b);
                            }
                        return r;
                    }
                case 6: return Laplace(g, w, h);
                case 7: return Laplace(GaussGri(g, w, h, 1.4), w, h);
                case 8: return Gradyan(g, w, h, 2);
                case 9: return Pusula(g, w, h, 2, false);
                case 10: return Pusula(g, w, h, 1, false);
                case 11: return Pusula(g, w, h, 0, false);
                case 12: return Pusula(g, w, h, 3, false);
                case 13:    // NETLEŞTİRME FARKI (Hafta 6): |orijinal - netleştirilmiş|
                    {
                        byte[] net = Netles.Uygula(s, w, h, 0, 3, 1.0, false);
                        float[] gn = Gri(net, w, h); KenarSonuc r = new KenarSonuc { Mag = new float[w * h] };
                        for (int i = 0; i < g.Length; i++) r.Mag[i] = Math.Abs(gn[i] - g[i]);
                        return r;
                    }
                case 14: return SobelTek(g, w, h, 0);
                case 15: return SobelTek(g, w, h, 1);
                default: return SobelTek(g, w, h, 2);
            }
        }

        /// <summary>Sobel'in slayttaki biçimleri: mod 0: G = |Gx| + |Gy| (hızlı formül), 1: yalnız |Gx| (dikey çizgiler), 2: yalnız |Gy| (yatay çizgiler).</summary>
        public static KenarSonuc SobelTek(float[] g, int w, int h, int mod)
        {
            List<int[,]> M = Matrisler.Gradyan(0);
            float[] gx = Korelasyon(g, w, h, M[0]), gy = Korelasyon(g, w, h, M[1]);
            KenarSonuc r = new KenarSonuc { Mag = new float[w * h], Aci = new float[w * h] };
            for (int i = 0; i < g.Length; i++)
            {
                float v = mod == 0 ? Math.Abs(gx[i]) + Math.Abs(gy[i]) : (mod == 1 ? Math.Abs(gx[i]) : Math.Abs(gy[i]));
                r.Mag[i] = v / 4f;
                double a = Math.Atan2(gy[i], gx[i]) * 180 / Math.PI; if (a < 0) a += 360; r.Aci[i] = (float)a;
            }
            return r;
        }

        private static KenarSonuc Laplace(float[] g, int w, int h)
        {
            float[] l = Korelasyon(g, w, h, new[,] { { 0, 1, 0 }, { 1, -4, 1 }, { 0, 1, 0 } });
            KenarSonuc r = new KenarSonuc { Mag = new float[w * h] };
            for (int i = 0; i < l.Length; i++) r.Mag[i] = Math.Abs(l[i]) * 0.5f;
            return r;
        }

        /// <summary>Şiddeti %99'luk dilime göre 0-255'e ölçekler ve Otsu eşiğiyle ikili kenar haritası üretir.</summary>
        public static bool[] Ikili(KenarSonuc s)
        {
            bool[] e = new bool[s.Mag.Length];
            if (s.Ikili) { for (int i = 0; i < e.Length; i++) e[i] = s.Mag[i] > 127; return e; }
            float[] sr = (float[])s.Mag.Clone(); Array.Sort(sr);
            double p99 = Math.Max(1e-3, sr[(int)(sr.Length * 0.99)]);
            int[] hist = new int[256];
            byte[] n = new byte[e.Length];
            for (int i = 0; i < n.Length; i++) { n[i] = (byte)Math.Max(0, Math.Min(255, s.Mag[i] / p99 * 255)); hist[n[i]]++; }
            double top = n.Length, sum = 0; for (int i = 0; i < 256; i++) sum += i * hist[i];
            double sb = 0, wB = 0, mx = -1; int th = 128;
            for (int t = 0; t < 256; t++)
            {
                wB += hist[t]; if (wB == 0) continue;
                double wF = top - wB; if (wF == 0) break;
                sb += t * hist[t];
                double mB = sb / wB, mF = (sum - sb) / wF, v = wB * wF * (mB - mF) * (mB - mF);
                if (v > mx) { mx = v; th = t; }
            }
            for (int i = 0; i < n.Length; i++) e[i] = n[i] > th;
            return e;
        }

        public static Bitmap Bmp(bool[] e, int w, int h)
        {
            byte[] o = new byte[w * h * 4];
            for (int i = 0; i < e.Length; i++) { byte v = (byte)(e[i] ? 255 : 0); o[i * 4] = o[i * 4 + 1] = o[i * 4 + 2] = v; o[i * 4 + 3] = 255; }
            return ImageTools.FromBytes(o, w, h);
        }

        /// <summary>İki kenar haritasının 1 piksel toleranslı F1 skoru (1 = tıpatıp aynı).</summary>
        public static double F1(bool[] a, bool[] b, int w, int h)
        {
            bool[] da = Genislet(a, w, h), db = Genislet(b, w, h);
            int ta = 0, tb = 0, ka = 0, kb = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i]) { ta++; if (db[i]) ka++; }
                if (b[i]) { tb++; if (da[i]) kb++; }
            }
            if (ta == 0 || tb == 0) return 0;
            double pr = (double)ka / ta, rc = (double)kb / tb;
            return pr + rc < 1e-9 ? 0 : 2 * pr * rc / (pr + rc);
        }

        private static bool[] Genislet(bool[] e, int w, int h)
        {
            bool[] o = new bool[e.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!e[y * w + x]) continue;
                    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int xx = x + i, yy = y + j; if (xx >= 0 && yy >= 0 && xx < w && yy < h) o[yy * w + xx] = true; }
                }
            return o;
        }

        public static double Yogunluk(bool[] e) { int n = 0; foreach (bool b in e) if (b) n++; return 100.0 * n / Math.Max(1, e.Length); }
    }

    // ═════════════════════════ GALERİ TABANI (5 RESİM SLOTU, KARŞILAŞTIRMA) ═════════════════════════
    public abstract class Hafta07Galeri : Hafta05Taban
    {
        protected static readonly string[] SlotAd = { "Manzara", "İnsan yüzü", "Yapı / mimari", "Doku (tüy, kumaş)", "Gürültülü resim" };
        protected readonly byte[][] im = new byte[5][];
        protected readonly int[] W = new int[5], H = new int[5];
        protected readonly Bitmap[] kucuk = new Bitmap[5];
        protected bool[][][] kenar;           // [resim][algo]
        protected double[,] f1, yog;
        protected int[] algolar;
        protected readonly PixelBox picSheet = new PixelBox();
        protected readonly RichTextBox metin = MetinKutusu();
        protected ComboBox cbSlot, cbGoster;
        protected bool calisti;

        protected void Kur(int[] algolar, string sheetBaslik, int sheetKolon, int hucre)
        {
            this.algolar = algolar; this.hucre = hucre;
            AddLabel("Slot:", 40);
            cbSlot = AddCombo2(SlotAd, 0, 190);
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddButton("Çalıştır", (s, e) => Calistir(), 100);
            AddLabel("Göster:", 55);
            cbGoster = AddCombo2(SlotAd, 0, 190);
            cbGoster.SelectedIndexChanged += (s, e) => Goster();

            TableLayoutPanel t = Izgara(1, 2, 68f, 32f);
            t.Controls.Add(Kart(sheetBaslik, picSheet, null), 0, 0);
            t.Controls.Add(Kart("Sonuçlar ve yorum", metin, null), 0, 1);
            Build(t);
            Info.Text = "Her slota o tarzda bir resim yükleyin (Resimler klasöründe örnekler var), sonra \"Çalıştır\"a basın.";
        }

        private int hucre;

        private void ResimYukle()
        {
            int i = cbSlot.SelectedIndex;
            byte[] b; int w, h;
            Bitmap bm = Sec(300, out b, out w, out h);
            if (bm == null) return;
            if (i == 4) b = Filtre.GaussGurultu(b, w, h, 20, Rnd);       // gürültülü resim slotu: gürültü programda eklenir
            im[i] = b; W[i] = w; H[i] = h;
            bm.Dispose();
            if (kucuk[i] != null) kucuk[i].Dispose();
            kucuk[i] = Filtre.Bmp(b, w, h);
            cbGoster.SelectedIndex = i;
            calisti = false;
            SetImage(picSheet, (Bitmap)kucuk[i].Clone());
            Info.Text = string.Format("{0} slotuna resim yüklendi ({1} x {2}){3}.", SlotAd[i], w, h, i == 4 ? ", Gauss gürültüsü eklendi" : "");
        }

        protected void Calistir()
        {
            int say = 0; for (int i = 0; i < 5; i++) if (im[i] != null) say++;
            if (say == 0) { MessageBox.Show("Önce en az bir slota resim yükleyin."); return; }
            Cursor.Current = Cursors.WaitCursor;
            int na = algolar.Length;
            kenar = new bool[5][][]; f1 = new double[5, na]; yog = new double[5, na];
            for (int i = 0; i < 5; i++)
            {
                if (im[i] == null) continue;
                byte[] gur = Filtre.GaussGurultu(im[i], W[i], H[i], 12, Rnd);
                kenar[i] = new bool[na][];
                for (int a = 0; a < na; a++)
                {
                    bool[] e0 = Kenar.Ikili(Kenar.Calistir(algolar[a], im[i], W[i], H[i]));
                    bool[] e1 = Kenar.Ikili(Kenar.Calistir(algolar[a], gur, W[i], H[i]));
                    kenar[i][a] = e0; f1[i, a] = Kenar.F1(e0, e1, W[i], H[i]); yog[i, a] = Kenar.Yogunluk(e0);
                    Info.Text = string.Format("Çalışıyor: {0} - {1}...", SlotAd[i], Kenar.Adlar[algolar[a]]); Application.DoEvents();
                }
            }
            calisti = true;
            Cursor.Current = Cursors.Default;
            Goster();
            Info.Text = string.Format("{0} resim x {1} algoritma tamam.", say, na);
        }

        protected int EnIyi(int i)
        {
            int en = 0;
            for (int a = 1; a < algolar.Length; a++) if (f1[i, a] > f1[i, en]) en = a;
            return en;
        }

        protected virtual void Goster()
        {
            int i = cbGoster.SelectedIndex;
            if (im[i] == null) { SetImage(picSheet, null); return; }
            if (!calisti || kenar[i] == null) { SetImage(picSheet, (Bitmap)kucuk[i].Clone()); return; }
            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            Bitmap b0 = Filtre.Bmp(im[i], W[i], H[i]); gecici.Add(b0);
            items.Add(new KeyValuePair<string, Bitmap>("Orijinal (" + SlotAd[i] + ")", b0));
            int en = EnIyi(i);
            for (int a = 0; a < algolar.Length; a++)
            {
                Bitmap b = Kenar.Bmp(kenar[i][a], W[i], H[i]); gecici.Add(b);
                items.Add(new KeyValuePair<string, Bitmap>(Kenar.Adlar[algolar[a]] + (a == en ? "  ★" : ""), b));
            }
            Bitmap sheet = SheetDuzen.Fit(items, hucre, picSheet);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);
            metin.Text = Rapor();
        }

        protected string Tablo()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("TABLO: gürültüye dayanıklılık F1 (0-1, yüksek = kararlı) / kenar yoğunluğu (%)    ★ = o resimde en kararlı");
            sb.Append(string.Format("{0,-20}", ""));
            for (int a = 0; a < algolar.Length; a++) sb.Append(string.Format("{0,16}", Kenar.Adlar[algolar[a]].Length > 14 ? Kenar.Adlar[algolar[a]].Substring(0, 14) : Kenar.Adlar[algolar[a]]));
            sb.AppendLine();
            for (int i = 0; i < 5; i++)
            {
                if (im[i] == null || kenar == null || kenar[i] == null) continue;
                int en = EnIyi(i);
                sb.Append(string.Format("{0,-20}", SlotAd[i]));
                for (int a = 0; a < algolar.Length; a++) sb.Append(string.Format("{0,16}", string.Format("{0:0.00}/{1:0.0}{2}", f1[i, a], yog[i, a], a == en ? "★" : "")));
                sb.AppendLine();
            }
            return sb.ToString();
        }

        protected abstract string Rapor();
    }

    // ═════════════════════════ HAFTA 7 - ÖDEV 1 (5 KENAR BULMA ALGORİTMASI KARŞILAŞTIRMASI) ═════════════════════════
    public class Hafta07_Odev01 : Hafta07Galeri
    {
        public Hafta07_Odev01()
        {
            Kur(new[] { 0, 1, 2, 3, 4 }, "Orijinal | Sobel | Prewitt | Canny | Bulanıklaştırma ile | Aşındırma ile   (★ = en kararlı)", 3, 300);
            metin.Text = Yorum();
        }

        protected override string Rapor() { return Tablo() + "\n" + Yorum(); }

        private string Yorum()
        {
            StringBuilder sb = new StringBuilder();
            if (calisti && kenar != null)
            {
                sb.AppendLine("ÖLÇÜLEN EN İYİLER (gürültü eklenince kenar haritasının ne kadar değişmediğine göre):");
                for (int i = 0; i < 5; i++)
                    if (im[i] != null && kenar[i] != null) sb.AppendLine(string.Format("  • {0}: {1}  (F1 = {2:0.00})", SlotAd[i], Kenar.Adlar[algolar[EnIyi(i)]], f1[i, EnIyi(i)]));
                sb.AppendLine();
            }
            sb.AppendLine("ALGORİTMALAR");
            sb.AppendLine("• SOBEL: 3x3 iki matris (Gx, Gy), merkez satıra/sütuna iki kat ağırlık verir; yumuşatma da yapar. Şiddet = √(Gx²+Gy²). Gürültüye orta dayanıklı, kalın ve sürekli kenar verir.");
            sb.AppendLine("• PREWITT: Sobel'e benzer ama ağırlıklar eşittir (1,1,1); daha az yumuşatır, gürültüye biraz daha duyarlıdır, çapraz kenarlarda biraz zayıf kalır.");
            sb.AppendLine("• CANNY: Gauss ile yumuşatma + Sobel gradyan + maksimum olmayanları bastırma (1 piksel ince kenar) + çift eşik + histerezis. Ders notlarında yoktur; araştırılıp sıfırdan yazıldı. Gürültüde en kararlı, en temiz ve ince kenarı verir.");
            sb.AppendLine("• BULANIKLAŞTIRMA İLE: |orijinal − bulanık| alınır; yalnızca yüksek frekanslar (kenar ve ince doku) kalır. Çok basit ve hızlıdır ama gürültüyü de kenar sayar, kalındır, yönsüzdür.");
            sb.AppendLine("• AŞINDIRMA / GENİŞLETME İLE (Hafta 8 notlarındaki yöntem): resim eşikle (128) siyah-beyaz yapılır, siyah bölge 3x3 şablonla 1 piksel genişletilir (beyaz aşınır) ve genişlemiş resim orijinal siyah-beyazdan çıkarılır; geriye yalnızca 1 piksellik sınır kalır. Eşiğe bağlıdır; renkli resimdeki her kontrastı değil, yalnızca siyah-beyaz bölgelerin sınırını bulur, gürültü varsa o noktaların etrafında da kenar üretir.");
            sb.AppendLine();
            sb.AppendLine("YORUM (genel gözlem; ölçülen sonuçlarla birlikte okuyun)");
            sb.AppendLine("• MANZARA: Geniş, yumuşak geçişli gökyüzü/dağ/ağaç sınırları var. Sobel (ve Canny) iyi çalışır: gökyüzündeki hafif gradyanları kenar saymaz, ufuk çizgisini ve ağaç kenarlarını temiz verir. Aşındırma/bulanıklaştırma çimen dokusunu da kenar sayarak kirli çıkar.");
            sb.AppendLine("• İNSAN YÜZÜ: Saç, kirpik, göz, dudak gibi ince ayrıntılar önemlidir. İnce kenar veren Canny ve ayrıntıyı iyi yakalayan Aşındırma ile kenar bulma yüzü en iyi gösterir; Prewitt/Sobel ayrıntıyı biraz yumuşatır, cilt dokusu ve gürültü Aşındırma/Bulanıklaştırmada fazla kenar üretir.");
            sb.AppendLine("• YAPI / MİMARİ: Düz çizgiler ve köşeler var. Sobel/Prewitt ve Canny net, sürekli çizgiler verir; Canny en inceidir.");
            sb.AppendLine("• DOKU (TÜY/KUMAŞ): Çok sayıda ince tekrar eden kenar vardır. Aşındırma ve Bulanıklaştırma ile yöntemleri dokuyu \"kalabalık\" gösterir; Canny kararlı ana hatları seçer, Sobel dokuyu orta düzeyde verir.");
            sb.AppendLine("• GÜRÜLTÜLÜ RESİM: Gradyan yöntemleri gürültüyü büyütür. Canny (önce Gauss ile yumuşatır, histerezisle zayıf noktaları eler) açık farkla en iyisidir; Sobel ikinci, Prewitt üçüncüdür; Aşındırma ve Bulanıklaştırma ile yöntemleri en kötüsüdür (gürültüyü kenar sayar).");
            sb.AppendLine();
            sb.AppendLine("SONUÇ: Genel amaçlı en iyi yöntem Canny; hızlı ve basit çözüm için Sobel; ince doku ve ayrıntı için Aşındırma ile kenar bulma.");
            return sb.ToString();
        }
    }

    // ═════════════════════════ HAFTA 7 - ÖDEV 3 (TÜM ALGORİTMALAR, HER BİRİNİN EN İYİ SONUCU) ═════════════════════════
    public class Hafta07_Odev03 : Hafta07Galeri
    {
        private static readonly string[] Neden =
        {
            "Sobel: merkeze çift ağırlık verip yumuşattığı için gürültülü ve geniş geçişli doğal resimlerde (manzara) dengeli, sürekli kenar verir.",
            "Prewitt: eşit ağırlıklı ve basit olduğu için kontrastı yüksek, gürültüsüz mimari/yapı resimlerinde yatay-dikey kenarları hızlıca bulur.",
            "Canny: Gauss + ince kenar + histerezis kullandığı için gürültülü ve detaylı resimlerde en temiz, tek piksel kalınlığında kenarı verir.",
            "Bulanıklaştırma ile: yalnızca ince ayrıntıyı yakaladığı için çok net, gürültüsüz doku resimlerinde (kumaş, tüy) ayrıntıyı gösterir.",
            "Aşındırma ile: resmi eşikle siyah-beyaz yapıp bölge sınırını 1 piksel kalınlığında verdiği için, arka planı ve nesnesi net ayrılan resimlerde (yüz, tabela) ana hatları çıkarmada iyidir.",
            "Roberts: 2x2 çapraz fark aldığı için ince ve keskin geçişlerde hızlıdır, ancak gürültüye çok duyarlıdır; temiz yapı resimlerinde işe yarar.",
            "Laplace: ikinci türev kullandığı için ince çizgi ve noktaları vurgular; gürültüsüz, keskin yapı resimlerinde iyidir.",
            "LoG: önce Gauss ile yumuşattığı için Laplace'ın gürültü sorununu azaltır; gürültülü ama keskin hatlı resimlerde daha iyidir.",
            "Scharr: Sobel'den daha doğru dönme simetrisi verdiği için çapraz kenarların çok olduğu yapı/mimari resimlerde daha hassastır.",
            "Compass (Kirsch): 8 yönde güçlü ağırlıklarla bakar; her yöndeki kenarı yakalar, doku ve organik şekillerde (yüz, tüy) kenarı kaçırmaz.",
            "Compass (Sobel): 8 yön, yumuşatmalı; yön bilgisi gereken gürültülü resimlerde kararlıdır.",
            "Compass (Robinson/Prewitt): 8 yön, eşit ağırlık; temiz yapı resimlerinde yönlü kenarları hızlıca ayırır.",
            "Compass (klasik, -2 merkez): slayttaki Compass matrisinin 8 döndürülmüşü; merkezi -2 olduğu için ince çizgileri ve yön farkını belirgin yapar, kontrastlı mimari/çelik yapılarda iyidir.",
            "Netleştirme farkı (Hafta 6): orijinal ile netleştirilmiş resmin farkı yüksek frekansları (kenar ve ince ayrıntı) verir; temiz, ayrıntılı resimlerde hızlı bir kenar haritasıdır.",
            "Sobel |Gx|+|Gy|: karekök yerine mutlak değer toplamı kullandığı için daha hızlıdır ve Sobel ile neredeyse aynı sonucu verir; hız önemli olan, gürültüsüz resimlerde uygundur.",
            "Sobel Gx: yalnızca yatay yönde renk değişimini bulduğu için dikey çizgileri verir; bina, direk gibi dikey kenarların çok olduğu resimlerde işe yarar.",
            "Sobel Gy: yalnızca dikey yönde renk değişimini bulduğu için yatay çizgileri verir; ufuk, kiriş gibi yatay kenarların çok olduğu resimlerde işe yarar."
        };

        public Hafta07_Odev03()
        {
            Kur(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 }, "Orijinal ve 17 algoritmanın sonucu   (★ = bu resimde en kararlı)", 4, 220);
            AddButton("Her Algoritmanın En İyi Resmi", (s, e) => EnIyiler(), 280);
            metin.Text = "Resimleri yükleyin (en az 2-3 farklı tarz) ve \"Çalıştır\"a basın. Her algoritma tüm resimlerde denenir; \"Her Algoritmanın En İyi Resmi\" butonu her algoritmanın en iyi sonuç verdiği örneği yan yana gösterir.\n\nBu programdaki algoritmalar: Sobel (karekök, |Gx|+|Gy|, yalnız Gx, yalnız Gy), Prewitt, Canny, Bulanıklaştırma ile, Aşındırma/Genişletme ile, Netleştirme farkı, Roberts (Robert Cross), Laplace, LoG, Scharr ve dört Compass matris türü (Kirsch, Sobel, Robinson/Prewitt, klasik -2 merkezli). Hepsi bu projede kendi yazdığımız koddur (Kenar sınıfı).";
        }

        protected override string Rapor()
        {
            StringBuilder sb = new StringBuilder(Tablo());
            sb.AppendLine("\nHER ALGORİTMANIN EN İYİ SONUÇ VERDİĞİ RESİM VE NEDENİ (tek cümle):");
            for (int a = 0; a < algolar.Length; a++)
            {
                int en = -1; double v = -1;
                for (int i = 0; i < 5; i++) if (im[i] != null && kenar != null && kenar[i] != null && f1[i, a] > v) { v = f1[i, a]; en = i; }
                sb.AppendLine(string.Format("• {0} → {1} (F1 {2:0.00}).  {3}", Kenar.Adlar[algolar[a]], en < 0 ? "-" : SlotAd[en], v, Neden[a]));
            }
            return sb.ToString();
        }

        private void EnIyiler()
        {
            if (!calisti) { MessageBox.Show("Önce \"Çalıştır\"a basın."); return; }
            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            for (int a = 0; a < algolar.Length; a++)
            {
                int en = -1; double v = -1;
                for (int i = 0; i < 5; i++) if (im[i] != null && kenar[i] != null && f1[i, a] > v) { v = f1[i, a]; en = i; }
                if (en < 0) continue;
                Bitmap b = Kenar.Bmp(kenar[en][a], W[en], H[en]); gecici.Add(b);
                items.Add(new KeyValuePair<string, Bitmap>(Kenar.Adlar[algolar[a]] + "  →  " + SlotAd[en], b));
            }
            Bitmap sheet = SheetDuzen.Fit(items, 220, picSheet);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);
            metin.Text = Rapor();
            Info.Text = "Her algoritmanın kendi en iyi resmindeki sonucu gösteriliyor (başlıkta resmin türü yazıyor).";
        }
    }

    // ═════════════════════════ AÇI RENKLENDİRME TABANI (Ödev 2, 4, 5) ═════════════════════════
    // Her kenar pikseli gradyan açısına göre 10°'lik dilimlere (36 dilim) ayrılır, her dilim ayrı renkle boyanır.
    public abstract class Hafta07Aci : Hafta05Taban
    {
        protected byte[] src; protected int W, H;
        protected KenarSonuc sonuc; protected bool[] kenar;
        protected readonly PixelBox picOrj = new PixelBox(), picRenk = new PixelBox(), picLej = new PixelBox();
        protected readonly RichTextBox metin = MetinKutusu();
        protected ComboBox cbSet, cbYon;
        protected bool ince;                        // parabolik açı enterpolasyonu
        protected Point? p1; protected Point? p2;   // fare ile seçilen bölge köşeleri

        public static Color Renk(int dilim)
        {
            double h = dilim * 10.0 + 5, c = 1, x = 1 - Math.Abs((h / 60) % 2 - 1);
            double r, g, b;
            int s = (int)(h / 60) % 6;
            if (s == 0) { r = c; g = x; b = 0; } else if (s == 1) { r = x; g = c; b = 0; } else if (s == 2) { r = 0; g = c; b = x; }
            else if (s == 3) { r = 0; g = x; b = c; } else if (s == 4) { r = x; g = 0; b = c; } else { r = c; g = 0; b = x; }
            return Color.FromArgb((int)(r * 255), (int)(g * 255), (int)(b * 255));
        }

        public static Bitmap Lejant()
        {
            Bitmap bm = new Bitmap(720, 64);
            using (Graphics g = Graphics.FromImage(bm))
            {
                g.Clear(Color.White);
                for (int i = 0; i < 36; i++)
                {
                    using (SolidBrush sb = new SolidBrush(Renk(i))) g.FillRectangle(sb, i * 20, 0, 20, 36);
                    if (i % 3 == 0) g.DrawString((i * 10) + "°", new Font("Segoe UI", 8f), Brushes.Black, i * 20, 40);
                }
            }
            return bm;
        }

        protected void Kur(string baslik)
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Matris:", 60);
            cbSet = AddCombo2(Matrisler.CompassAdlari, 1, 190);
            cbSet.SelectedIndexChanged += (s, e) => Uygula();
            AddLabel("Yöntem:", 60);
            cbYon = AddCombo2(new[] { "Compass (8 matris)", "Sobel (Gx, Gy)" }, 0, 170);
            cbYon.SelectedIndexChanged += (s, e) => Uygula();
            TableLayoutPanel t = Izgara(2, 2, 50f, 50f);
            t.RowStyles[0].Height = 76; t.RowStyles[1].Height = 24;
            t.Controls.Add(Kart("Orijinal" + (SecimVar ? " (fareyle iki köşe tıklayın)" : ""), picOrj, null), 0, 0);
            t.Controls.Add(Kart(baslik, picRenk, null), 1, 0);
            t.Controls.Add(Kart("Açı renkleri (10° dilim)", picLej, null), 0, 1);
            t.Controls.Add(Kart("Sonuç / yorum", metin, null), 1, 1);
            Build(t);
            SetImage(picLej, Lejant());
            picOrj.MouseClick += OrjTikla;
            Info.Text = "Bir resim yükleyin (Resimler klasöründe celik_kopru.png ve celik_korkuluk.png örnekleri var).";
        }

        protected virtual bool SecimVar { get { return false; } }

        private void ResimYukle()
        {
            byte[] b; int w, h;
            Bitmap bm = Sec(700, out b, out w, out h);
            if (bm == null) return;
            src = b; W = w; H = h; p1 = p2 = null;
            SetImage(picOrj, bm);
            Uygula();
        }

        protected virtual void Uygula()
        {
            if (src == null) return;
            float[] g = Kenar.Gri(src, W, H);
            sonuc = cbYon.SelectedIndex == 1 ? Kenar.Gradyan(g, W, H, 0) : Kenar.Pusula(g, W, H, cbSet.SelectedIndex, ince);
            kenar = Kenar.Ikili(sonuc);
            Boya();
        }

        protected virtual void Boya()
        {
            byte[] o = new byte[W * H * 4];
            int[] say = new int[36];
            for (int i = 0; i < kenar.Length; i++)
            {
                if (!kenar[i]) { o[i * 4] = o[i * 4 + 1] = o[i * 4 + 2] = 255; o[i * 4 + 3] = 255; continue; }
                int d = (int)(sonuc.Aci[i] / 10) % 36; say[d]++;
                Color c = Renk(d);
                o[i * 4] = c.B; o[i * 4 + 1] = c.G; o[i * 4 + 2] = c.R; o[i * 4 + 3] = 255;
            }
            Bitmap bm = ImageTools.FromBytes(o, W, H);
            Cizim(bm);
            SetImage(picRenk, bm);
            Rapor(say);
        }

        protected virtual void Cizim(Bitmap bm) { }
        protected virtual void OrjTikla(object s, MouseEventArgs e) { }

        protected virtual void Rapor(int[] say)
        {
            StringBuilder sb = new StringBuilder();
            int top = 0; foreach (int v in say) top += v;
            sb.AppendLine(string.Format("Kenar pikseli: {0}   |   Yöntem: {1}   |   Açı: {2}", top, cbYon.SelectedIndex == 1 ? "Sobel (Gx, Gy)" : "Compass - " + Matrisler.CompassAdlari[cbSet.SelectedIndex], cbYon.SelectedIndex == 1 ? "sürekli (atan2)" : (ince ? "parabolik enterpolasyon" : "45° adım")));
            sb.AppendLine("Açı = gradyan yönü (kenara dik). 0° = sağa, 90° = yukarı (y yukarı).");
            sb.AppendLine("\nDilim (10°) : piksel sayısı");
            for (int i = 0; i < 36; i++) if (say[i] > 0) sb.AppendLine(string.Format("  {0,3}°-{1,3}° : {2}", i * 10, i * 10 + 10, say[i]));
            metin.Text = sb.ToString();
        }

        /// <summary>Çizgi doğrultusu: açılar 180° periyotlu olduğu için ortalama "çift açı" ile alınır (θ → 2θ), aksi halde 10° ile 170° ortalaması 90° çıkar.</summary>
        public static double Dogrultu(float[] aci, float[] mag, bool[] e, int w, int x0, int y0, int x1, int y1, out double guven)
        {
            double sc = 0, ss = 0, sm = 0;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int p = y * w + x; if (!e[p]) continue;
                    double a = 2 * aci[p] * Math.PI / 180;
                    sc += mag[p] * Math.Cos(a); ss += mag[p] * Math.Sin(a); sm += mag[p];
                }
            guven = sm < 1e-9 ? 0 : Math.Sqrt(sc * sc + ss * ss) / sm;
            double t = 0.5 * Math.Atan2(ss, sc) * 180 / Math.PI;
            return t < 0 ? t + 180 : t;
        }
    }

    // ═════════════════════════ HAFTA 7 - ÖDEV 2 (COMPASS + AÇI RENKLENDİRME) ═════════════════════════
    public class Hafta07_Odev02 : Hafta07Aci
    {
        public Hafta07_Odev02() { ince = false; Kur("Kenarlar - gradyan açısına göre renkli"); }

        protected override void Rapor(int[] say)
        {
            base.Rapor(say);
            metin.AppendText("\nYöntem kutusundan Compass ya da Sobel seçilebilir (ödev ikisini de ister). NOT: 8 compass matrisi 45°'lik adımlarla çalıştığı için yalnızca 0°,45°,90°... yönleri çıkar (Sobel'de açı süreklidir); her renk dilimi bu 8 yönden birine denk gelir. Köprüdeki yatay kirişler ve dikey direkler farklı renk alır.");
        }
    }

    // ═════════════════════════ HAFTA 7 - ÖDEV 4 (BÖLGE SEÇİP KENAR DOĞRULTUSU) ═════════════════════════
    public class Hafta07_Odev04 : Hafta07Aci
    {
        public Hafta07_Odev04() { ince = true; Kur("Kenarlar + seçilen bölge doğrultusu"); }
        protected override bool SecimVar { get { return true; } }

        protected override void OrjTikla(object s, MouseEventArgs e)
        {
            int x, y;
            if (src == null || !picOrj.TryGetImagePoint(e.Location, out x, out y)) return;
            if (p1 == null || p2 != null) { p1 = new Point(x, y); p2 = null; } else p2 = new Point(x, y);
            if (kenar != null) Boya();
        }

        protected override void Cizim(Bitmap bm)
        {
            if (p1 == null) return;
            using (Graphics g = Graphics.FromImage(bm))
            using (Pen pen = new Pen(Color.Black, 2))
            {
                g.DrawEllipse(pen, p1.Value.X - 4, p1.Value.Y - 4, 8, 8);
                if (p2 != null)
                {
                    Rectangle r = Dikdortgen();
                    g.DrawRectangle(pen, r);
                    double gv; double d = Dogrultu(sonuc.Aci, sonuc.Mag, kenar, W, r.Left, r.Top, r.Right - 1, r.Bottom - 1, out gv);
                    double kd = (d + 90) % 180, cx = r.Left + r.Width / 2.0, cy = r.Top + r.Height / 2.0, L = Math.Min(r.Width, r.Height) / 2.0;
                    double rad = kd * Math.PI / 180;
                    using (Pen k = new Pen(Color.Red, 3)) g.DrawLine(k, (float)(cx - L * Math.Cos(rad)), (float)(cy + L * Math.Sin(rad)), (float)(cx + L * Math.Cos(rad)), (float)(cy - L * Math.Sin(rad)));
                }
            }
        }

        private Rectangle Dikdortgen()
        {
            int x0 = Math.Min(p1.Value.X, p2.Value.X), y0 = Math.Min(p1.Value.Y, p2.Value.Y);
            int x1 = Math.Max(p1.Value.X, p2.Value.X), y1 = Math.Max(p1.Value.Y, p2.Value.Y);
            return new Rectangle(x0, y0, Math.Max(2, x1 - x0), Math.Max(2, y1 - y0));
        }

        protected override void Rapor(int[] say)
        {
            base.Rapor(say);
            if (p1 != null && p2 != null)
            {
                Rectangle r = Dikdortgen(); double gv;
                double d = Dogrultu(sonuc.Aci, sonuc.Mag, kenar, W, r.Left, r.Top, r.Right - 1, r.Bottom - 1, out gv);
                metin.AppendText(string.Format("\nSEÇİLEN BÖLGE: gradyan yönü ≈ {0:0.0}°  →  kenar (çizgi) doğrultusu ≈ {1:0.0}°  (güven {2:0.00}; 1 = tüm kenarlar aynı yönde).\nKırmızı çizgi bölgedeki baskın çizgi doğrultusunu gösterir.", d, (d + 90) % 180, gv));
            }
            else metin.AppendText("\nOrijinal resimde iki köşe tıklayarak bölge seçin; baskın kenar doğrultusu hesaplanır.");
        }
    }

    // ═════════════════════════ HAFTA 7 - ÖDEV 5 (DÜZ ÇİZGİNİN AÇISI: SOBEL (2 MATRİS) ve COMPASS (8 MATRİS)) ═════════════════════════
    // Siyah zemine düz çizgi çizilir; çizginin açısı Sobel (Gx, Gy) ve Compass (8 matris) ile bulunup TextBox'lara yazılır.
    // Ardından "dağınık" (yaklaşık düz giden, kısa çubuklardan oluşan) bir resimde ortalama açı bulunur.
    // Açı: çizginin yatayla yaptığı açı, saat yönünün tersine, 0° = yatay, 90° = dikey (0-180°).
    public class Hafta07_Odev05 : Hafta05Taban
    {
        private readonly PixelBox picImg = new PixelBox();
        private readonly TextBox txtGercek = new TextBox { ReadOnly = true, Font = new Font("Segoe UI", 14f, FontStyle.Bold), Dock = DockStyle.Fill };
        private readonly TextBox txtSobel = new TextBox { ReadOnly = true, Font = new Font("Segoe UI", 14f, FontStyle.Bold), Dock = DockStyle.Fill };
        private readonly TextBox txtCompass = new TextBox { ReadOnly = true, Font = new Font("Segoe UI", 14f, FontStyle.Bold), Dock = DockStyle.Fill };
        private readonly TextBox txtInce = new TextBox { ReadOnly = true, Font = new Font("Segoe UI", 14f, FontStyle.Bold), Dock = DockStyle.Fill };
        private readonly RichTextBox metin = MetinKutusu();
        private NumericUpDown nudAci;
        private ComboBox cbSet;
        private readonly Random rnd = new Random();
        private byte[] src; private int W, H;
        private double? gercek;
        private bool dagin;

        public Hafta07_Odev05()
        {
            AddLabel("Çizgi açısı (°):", 110);
            nudAci = AddNumeric(0, 179, 35, 70);
            AddButton("Düz Çizgi Çiz", (s, e) => DuzCiz(), 130);
            AddButton("Dağınık Çizgi Oluştur", (s, e) => DaginikCiz(), 170);
            AddButton("Kendi Resmimi Yükle", (s, e) => ResimYukle(), 160);
            AddLabel("Compass matrisi:", 120);
            cbSet = AddCombo2(Matrisler.CompassAdlari, 1, 190);
            cbSet.SelectedIndexChanged += (s, e) => Hesapla();

            TableLayoutPanel sag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5 };
            sag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f)); sag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            for (int i = 0; i < 4; i++) sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
            sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            sag.Controls.Add(Etiket("Gerçek açı (çizilen):"), 0, 0); sag.Controls.Add(txtGercek, 1, 0);
            sag.Controls.Add(Etiket("Sobel açısı (2 matris: Gx, Gy):"), 0, 1); sag.Controls.Add(txtSobel, 1, 1);
            sag.Controls.Add(Etiket("Compass açısı (8 matris):"), 0, 2); sag.Controls.Add(txtCompass, 1, 2);
            sag.Controls.Add(Etiket("Compass + parabolik enterpolasyon:"), 0, 3); sag.Controls.Add(txtInce, 1, 3);
            metin.Dock = DockStyle.Fill; metin.Height = 100;
            sag.Controls.Add(metin, 0, 4); sag.SetColumnSpan(metin, 2);

            TableLayoutPanel t = Izgara(2, 1, 56f, 44f);
            t.Controls.Add(Kart("Resim (siyah zemin + çizgi)", picImg, null), 0, 0);
            t.Controls.Add(Kart("Açı değerleri (TextBox) ve karşılaştırma", sag, null), 1, 0);
            Build(t);
            metin.Text = "Önce \"Düz Çizgi Çiz\" ile siyah zemine seçtiğiniz açıda düz bir çizgi çizdirin; Sobel ve Compass açıları TextBox'lara yazılır.\n\nSonra \"Dağınık Çizgi Oluştur\" ile yaklaşık düz giden ama dalgalı/dağınık duran kalın bir çizgi üretin; ortalama açı yine iki yöntemle bulunur. İsterseniz kendi resminizi de yükleyebilirsiniz.";
            DuzCiz();
        }

        private static Label Etiket(string s) { return new Label { Text = s, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 10f) }; }

        private void DuzCiz()
        {
            double a = (double)nudAci.Value;
            Bitmap bm = new Bitmap(400, 400);
            using (Graphics g = Graphics.FromImage(bm))
            {
                g.Clear(Color.Black); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                double r = a * Math.PI / 180, L = 170, cx = 200, cy = 200;
                using (Pen p = new Pen(Color.White, 3f)) g.DrawLine(p, (float)(cx - L * Math.Cos(r)), (float)(cy + L * Math.Sin(r)), (float)(cx + L * Math.Cos(r)), (float)(cy - L * Math.Sin(r)));
            }
            Yukle(bm, a, false);
        }

        private void DaginikCiz()
        {
            double a = (double)nudAci.Value;
            Bitmap bm = new Bitmap(400, 400);
            using (Graphics g = Graphics.FromImage(bm))
            {
                g.Clear(Color.Black); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                double ra = a * Math.PI / 180, ux = Math.Cos(ra), uy = -Math.Sin(ra), vx = -uy, vy = ux;     // uy: ekranda y aşağı
                double f1 = 0.02 + rnd.NextDouble() * 0.02, f2 = 0.05 + rnd.NextDouble() * 0.04, p1 = rnd.NextDouble() * 6.28, p2 = rnd.NextDouble() * 6.28;
                List<PointF> yol = new List<PointF>();
                for (double t = -150; t <= 150; t += 3)
                {
                    double o = 14 * Math.Sin(t * f1 + p1) + 7 * Math.Sin(t * f2 + p2);        // eksene dik dalgalanma: düz değil ama yaklaşık düz gider
                    yol.Add(new PointF((float)(200 + t * ux + o * vx), (float)(200 + t * uy + o * vy)));
                }
                using (Pen p = new Pen(Color.White, 9f))
                {
                    p.StartCap = System.Drawing.Drawing2D.LineCap.Round; p.EndCap = System.Drawing.Drawing2D.LineCap.Round; p.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                    g.DrawCurve(p, yol.ToArray());
                }
            }
            Yukle(bm, a, true);
        }

        private void ResimYukle()
        {
            byte[] b; int w, h; Bitmap bm = Sec(500, out b, out w, out h);
            if (bm == null) return;
            src = b; W = w; H = h; gercek = null; dagin = true;
            SetImage(picImg, bm); Hesapla();
        }

        private void Yukle(Bitmap bm, double a, bool dag)
        {
            src = ImageTools.GetBytes(bm, out W, out H); gercek = a; dagin = dag;
            SetImage(picImg, bm); Hesapla();
        }

        /// <summary>Resimdeki baskın çizgi doğrultusu (0-180°). Sobel: Gx/Gy gradyan açısı; Compass: 8 matristen en büyük tepkiyi veren matrisin yönü.</summary>
        public static void Olc(byte[] b, int w, int h, int set, out double sobel, out double compass, out double ince)
        {
            float[] g = Kenar.Gri(b, w, h);
            sobel = Dogrultu(Kenar.Gradyan(g, w, h, 0), w, h);
            compass = Dogrultu(Kenar.Pusula(g, w, h, set, false), w, h);
            ince = Dogrultu(Kenar.Pusula(g, w, h, set, true), w, h);
        }

        private static double Dogrultu(KenarSonuc s, int w, int h)
        {
            bool[] e = Kenar.Ikili(s); double gv;
            double d = Hafta07Aci.Dogrultu(s.Aci, s.Mag, e, w, 0, 0, w - 1, h - 1, out gv);      // gradyan yönü (çift açı ortalaması)
            double l = (d + 90) % 180; return l > 179.95 ? 0 : l;                                  // çizgi, gradyana dik
        }

        private static double Fark(double a, double b) { double d = Math.Abs(a - b) % 180; return d > 90 ? 180 - d : d; }

        private void Hesapla()
        {
            if (src == null) return;
            double s, c, n; Olc(src, W, H, cbSet.SelectedIndex, out s, out c, out n);
            txtGercek.Text = gercek == null ? "-" : gercek.Value.ToString("0.0") + "°";
            txtSobel.Text = s.ToString("0.0") + "°";
            txtCompass.Text = c.ToString("0.0") + "°";
            txtInce.Text = n.ToString("0.0") + "°";
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(dagin ? "DAĞINIK ÇİZGİ: çizgi dalgalı olduğu için gerçek açı yalnızca genel gidiş yönüdür; ortalama açı aranıyor." : "NET (DÜZ) ÇİZGİ");
            if (gercek != null)
            {
                double es = Fark(s, gercek.Value), ec = Fark(c, gercek.Value), en = Fark(n, gercek.Value);
                sb.AppendLine(string.Format("Hata:  Sobel {0:0.0}°   |   Compass (8 matris) {1:0.0}°   |   Compass + parabolik {2:0.0}°", es, ec, en));
                sb.AppendLine(es < ec ? "→ Bu çizgide Sobel daha hassas." : (ec < es ? "→ Bu çizgide Compass daha hassas." : "→ İkisi eşit."));
            }
            sb.AppendLine();
            sb.AppendLine("YÖNTEMLER");
            sb.AppendLine("• SOBEL (2 matris): Gx ve Gy bulunur, gradyan açısı atan2(Gy, Gx) ile SÜREKLİ değer çıkar; çizgi doğrultusu gradyana dik olduğu için 90° eklenir. Piksellerin açıları çift açı (2θ) yöntemiyle ortalanır (çünkü çizginin iki kenarında gradyan zıt yönlüdür).");
            sb.AppendLine("• COMPASS (8 matris): 8 matrisin en büyük tepkisini veren matrisin yönü alınır; yön yalnızca 45°'nin katı olabilir (0, 45, 90...). Bu yüzden düz çizgide hata 22.5°'ye kadar çıkabilir; ortalamada da bu 45° basamağı kalır.");
            sb.AppendLine("• COMPASS + PARABOLİK ENTERPOLASYON: en büyük tepkili matris ile iki komşusunun tepkisinden parabol geçirilir; açı 45° basamağından kurtulur.");
            sb.AppendLine();
            sb.AppendLine("SONUÇ: Net çizgide Sobel (sürekli açı) Compass'tan daha hassastır; Compass yön sınıfını doğru verir ama açıyı 45° adımlarla yuvarlar. Dağınık çizgide de piksel açıları ortalandığı için Sobel gerçek ortalama açıya yakındır; Compass ise yalnızca 45° adımlı bir yaklaşık değer verir.");
            metin.Text = sb.ToString();
            Info.Text = "Açılar çizginin yatayla yaptığı açıdır (0° = yatay, 90° = dikey, saat yönünün tersi).";
        }
    }

    // ═════════════════════════ HAFTA 7 - ÖDEV 6 (MATRİS LİSTESİ ÖRNEK PROGRAMI) ═════════════════════════
    // List<int[,]> içinde matrisler tutulur; kullanıcı matrisleri görür/değiştirir, hepsi resme uygulanır, en büyük tepki seçilir.
    public class Hafta07_Odev06 : Hafta05Taban
    {
        private readonly List<int[,]> liste = new List<int[,]>();
        private readonly PixelBox picOrj = new PixelBox(), picSon = new PixelBox();
        private readonly TextBox txt = new TextBox { Multiline = true, Font = new Font("Consolas", 11f), ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
        private readonly RichTextBox metin = MetinKutusu();
        private ComboBox cbSet, cbMod;
        private NumericUpDown nudEsik; private bool acilis;
        private byte[] src; private int W, H;

        public Hafta07_Odev06()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Hazır set:", 80);
            cbSet = AddCombo2(Matrisler.CompassAdlari, 2, 190);
            cbSet.SelectedIndexChanged += (s, e) => SetYukle();
            AddButton("Seti Yükle", (s, e) => SetYukle(), 110);
            AddLabel("Sonuç:", 55);
            cbMod = AddCombo2(new[] { "Slayttaki gibi (eşik: sarı / siyah)", "Kenar şiddeti (gri)", "Matris indeksi (renkli)" }, 0, 250);
            AddLabel("Eşik:", 45); nudEsik = AddNumeric(0, 2000, 50, 70);
            nudEsik.ValueChanged += (s, e) => { if (src != null) Uygula(); };
            cbMod.SelectedIndexChanged += (s, e) => { if (src != null) Uygula(); };
            AddButton("Metinden Oku + Uygula", (s, e) => Uygula(), 200);
            TableLayoutPanel t = Izgara(2, 2, 50f, 50f);
            t.RowStyles[0].Height = 66; t.RowStyles[1].Height = 34;
            t.Controls.Add(Kart("Orijinal", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Sonuç (8 matrisin en büyük tepkisi)", picSon, null), 1, 0);
            t.Controls.Add(Kart("Matris listesi (düzenlenebilir; matrisler boş satırla ayrılır)", txt, null), 0, 1);
            t.Controls.Add(Kart("Program mantığı ve List yapısı", metin, null), 1, 1);
            Build(t);
            acilis = true; SetYukle(); acilis = false;
            metin.Text = "PROGRAMIN MANTIĞI (Compass algoritması):\n" +
                "1) Her matris 3x3 = 9 sayıdır; 8 matris, aynı kalıbın 45°'şer döndürülmüş halidir (0°, 45°, ... 315°).\n" +
                "2) Her piksel için 8 matris ayrı ayrı uygulanır (piksel komşuluğu ile matrisin çarpımlarının toplamı = tepki).\n" +
                "3) En büyük tepki kenar şiddetidir (G = max Gi); tepkiyi veren matrisin sırası (indeksi) kenarın yönüdür (indeks x 45°).\n" +
                "4) Eşik (slaytta 50): şiddet eşikten büyükse piksel SARI (kenar), değilse SİYAH olur. Gri değer slayttaki gibi (R+G+B)/3 alınır, tepkinin mutlak değeri kullanılır, resmin en dış pikselleri işlenmez.\n\n" +
                "LİSTE (List<int[,]>) YAPISI:\n" +
                "• int[,] iki boyutlu dizidir: matris[satir, sutun] ile 3x3 matrisin bir değerine erişilir.\n" +
                "• List<int[,]> bu matrislerin sıralı kutusudur: liste[0] ilk matris, liste.Count matris sayısıdır, liste.Add(m) yeni matris ekler.\n" +
                "• Matris sayısı sabit olmadığı için dizi yerine List kullanılır; metin kutusuna yeni matris yazıp \"Metinden Oku + Uygula\" demek listeyi yeniden kurar.\n" +
                "• Aynı yapı diğer ödevlerde de kullanılır: Hafta 7 Ödev 2 ve Ödev 4 (Compass renklendirme, Matrisler.Compass(set) bu listeyi üretir), Ödev 5 (açı bulma) ve Ödev 3 (Compass algoritmaları) aynı List<int[,]> ile çalışır.\n\n" +
                "DEĞİŞKEN ADLARI: kısa adlar yerine liste (matris listesi), griResim, tepkiler (her matrisin tepki dizisi), enBuyukTepki, enIyiMatrisIndeksi, kazananMatris, matrisSayisi gibi anlaşılır adlar kullanıldı.";
            Info.Text = "Matris listesi List<int[,]> olarak tutulur. Metni düzenleyip \"Metinden Oku + Uygula\"ya basın.";
        }

        private void SetYukle()
        {
            liste.Clear(); liste.AddRange(Matrisler.Compass(cbSet.SelectedIndex));
            StringBuilder sb = new StringBuilder();
            for (int k = 0; k < liste.Count; k++)
            {
                sb.AppendLine("# Matris " + k + "  (" + (k * 45) + "°)");
                for (int j = 0; j < 3; j++) sb.AppendLine(liste[k][j, 0] + " " + liste[k][j, 1] + " " + liste[k][j, 2]);
                sb.AppendLine();
            }
            txt.Text = sb.ToString();
            if (src != null) Uygula();                         // set değişince sonuç da hemen yenilenir
            else if (!acilis) Info.Text = "Matris seti metin kutusuna yüklendi. Sonucu görmek için \"Resim Yükle\" ile bir resim seçin.";
        }

        private bool Oku()
        {
            List<int[,]> yeni = new List<int[,]>();
            List<int> satir = new List<int>();
            Action bitir = () =>
            {
                if (satir.Count == 9) { int[,] m = new int[3, 3]; for (int i = 0; i < 9; i++) m[i / 3, i % 3] = satir[i]; yeni.Add(m); }
                satir.Clear();
            };
            foreach (string ham in txt.Text.Replace("\r", "").Split('\n'))
            {
                string l = ham.Trim();
                if (l.Length == 0 || l.StartsWith("#")) { bitir(); continue; }
                foreach (string p in l.Split(new[] { ' ', '\t', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int v; if (!int.TryParse(p, out v)) { MessageBox.Show("Geçersiz sayı: " + p); return false; }
                    satir.Add(v);
                }
                if (satir.Count == 9) bitir();
            }
            bitir();
            if (yeni.Count == 0) { MessageBox.Show("En az bir 3x3 matris gerekli (her matris 9 sayı)."); return false; }
            liste.Clear(); liste.AddRange(yeni);
            return true;
        }

        private void ResimYukle()
        {
            byte[] b; int w, h; Bitmap bm = Sec(600, out b, out w, out h);
            if (bm == null) return;
            src = b; W = w; H = h; SetImage(picOrj, bm); Uygula();
        }

        private void Uygula()
        {
            if (src == null) { MessageBox.Show("Önce \"Resim Yükle\" ile bir resim seçin; matrisler resme uygulanacak."); return; }
            if (!Oku()) return;
            int mod = cbMod.SelectedIndex, esik = (int)nudEsik.Value;
            float[] griResim = new float[W * H];                                   // slayttaki gibi gri = (R + G + B) / 3
            for (int i = 0; i < griResim.Length; i++) griResim[i] = (src[i * 4] + src[i * 4 + 1] + src[i * 4 + 2]) / 3f;
            int matrisSayisi = liste.Count; float[][] tepkiler = new float[matrisSayisi][];
            for (int k = 0; k < matrisSayisi; k++) tepkiler[k] = Kenar.Korelasyon(griResim, W, H, liste[k]);
            byte[] cikisBayt = new byte[W * H * 4];
            float[] enBuyukTepki = new float[W * H]; int[] enIyiMatrisIndeksi = new int[W * H]; float enBuyukDeger = 1;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; float v = 0; int kazananMatris = 0;
                    if (x > 0 && y > 0 && x < W - 1 && y < H - 1)                  // slayttaki gibi kenar pikselleri işlenmez
                        for (int k = 0; k < matrisSayisi; k++) { float m = Math.Abs(tepkiler[k][i]); if (m > v) { v = m; kazananMatris = k; } }
                    enBuyukTepki[i] = v; enIyiMatrisIndeksi[i] = kazananMatris; if (v > enBuyukDeger) enBuyukDeger = v;
                }
            int kenarSayisi = 0;
            for (int i = 0; i < enBuyukTepki.Length; i++)
            {
                bool kenar = enBuyukTepki[i] > esik; if (kenar) kenarSayisi++;
                Color c;
                if (mod == 0) c = kenar ? Color.Yellow : Color.Black;
                else if (mod == 1) { byte v = (byte)Math.Min(255, enBuyukTepki[i] / enBuyukDeger * 255 * 3); c = Color.FromArgb(v, v, v); }
                else c = kenar ? Hafta07Aci.Renk(enIyiMatrisIndeksi[i] * 36 / Math.Max(1, matrisSayisi)) : Color.Black;
                cikisBayt[i * 4] = c.B; cikisBayt[i * 4 + 1] = c.G; cikisBayt[i * 4 + 2] = c.R; cikisBayt[i * 4 + 3] = 255;
            }
            SetImage(picSon, ImageTools.FromBytes(cikisBayt, W, H));
            Info.Text = string.Format("Metin kutusundaki {0} matris okunup uygulandı, eşik {1}: {2} kenar pikseli (sarı). Her pikselde en büyük |tepki| kenar şiddeti, onu veren matrisin indeksi kenar yönüdür.", matrisSayisi, esik, kenarSayisi);
        }
    }

    // ═════════════════════════ HAFTA 7 - ARAŞTIRMA (SEAM CARVING: İÇERİĞE DUYARLI BOYUT KÜÇÜLTME) ═════════════════════════
    public class Hafta07_Arastirma01 : Hafta05Taban
    {
        private readonly PixelBox picOrj = new PixelBox(), picSon = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private NumericUpDown nud;
        private byte[] src; private int W, H;

        public Hafta07_Arastirma01()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Silinecek sütun:", 120);
            nud = AddNumeric(1, 400, 80, 80);
            AddButton("Seam Carving", (s, e) => Calistir(), 130);
            TableLayoutPanel t = Izgara(2, 2, 50f, 50f);
            t.RowStyles[0].Height = 72; t.RowStyles[1].Height = 28;
            t.Controls.Add(Kart("Orijinal (kırmızı = silinecek yollar)", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Seam carving ile daraltılmış", picSon, null), 1, 0);
            Panel acik = Kart("Açıklama", metin, null);
            t.Controls.Add(acik, 0, 1); t.SetColumnSpan(acik, 2);
            Build(t);
            metin.Text = "SEAM CARVING (Avidan & Shamir, 2007): resmi ölçekleyip ya da kırparak değil, ÖNEMSİZ piksellerden oluşan dikey yolları silerek daraltır.\n\n1) Enerji haritası: her pikselin Sobel gradyan şiddeti (kenar şiddeti). Kenarlı/ayrıntılı yerler önemlidir.\n2) Dinamik programlama: M(y,x) = e(y,x) + min(M(y-1,x-1), M(y-1,x), M(y-1,x+1)). Son satırdaki en küçük M değerinden geriye giderek en düşük enerjili 8-bağlantılı dikey yol bulunur.\n3) Bu yoldaki her satırdan 1 piksel silinir; genişlik 1 azalır. İstenen sayıda tekrarlanır.\n\nSonuç: insan, bina gibi önemli nesneler korunur; gökyüzü, çimen gibi düz alanlar daralır. Bu, Hafta 7'deki kenar bulma (Sobel) bilgisinin pratik bir kullanımıdır.";
            Info.Text = "Resim yükleyin ve silinecek sütun sayısını seçin.";
        }

        private void ResimYukle()
        {
            byte[] b; int w, h; Bitmap bm = Sec(500, out b, out w, out h);
            if (bm == null) return;
            src = b; W = w; H = h; SetImage(picOrj, bm); SetImage(picSon, null);
            nud.Maximum = Math.Max(1, w - 20); nud.Value = Math.Min(nud.Value, nud.Maximum);
        }

        private void Calistir()
        {
            if (src == null) { Info.Text = "Önce resim yükleyin."; return; }
            int n = (int)nud.Value;
            byte[] cur = (byte[])src.Clone(); int w = W;
            bool[] silindi = new bool[W * H];
            int[][] harita = new int[H][];
            for (int y = 0; y < H; y++) { harita[y] = new int[W]; for (int x = 0; x < W; x++) harita[y][x] = x; }
            Cursor.Current = Cursors.WaitCursor;
            for (int k = 0; k < n && w > 2; k++)
            {
                int[] yol = YolBul(cur, w, H);
                byte[] yeni = new byte[(w - 1) * H * 4];
                for (int y = 0; y < H; y++)
                {
                    int sx = yol[y]; silindi[y * W + harita[y][sx]] = true;
                    for (int x = 0, nx = 0; x < w; x++)
                    {
                        if (x == sx) continue;
                        Buffer.BlockCopy(cur, (y * w + x) * 4, yeni, (y * (w - 1) + nx) * 4, 4);
                        harita[y][nx] = harita[y][x]; nx++;
                    }
                }
                cur = yeni; w--;
            }
            byte[] isaret = (byte[])src.Clone();
            for (int i = 0; i < silindi.Length; i++) if (silindi[i]) { isaret[i * 4] = 0; isaret[i * 4 + 1] = 0; isaret[i * 4 + 2] = 255; }
            SetImage(picOrj, ImageTools.FromBytes(isaret, W, H));
            SetImage(picSon, ImageTools.FromBytes(cur, w, H));
            Cursor.Current = Cursors.Default;
            Info.Text = string.Format("{0} x {1} → {2} x {3}  ({4} yol silindi).", W, H, w, H, W - w);
        }

        public static int[] YolBul(byte[] s, int w, int h)
        {
            float[] g = Kenar.Gri(s, w, h);
            KenarSonuc e = Kenar.Gradyan(g, w, h, 0);
            float[] M = new float[w * h];
            for (int x = 0; x < w; x++) M[x] = e.Mag[x];
            for (int y = 1; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float m = M[(y - 1) * w + x];
                    if (x > 0) m = Math.Min(m, M[(y - 1) * w + x - 1]);
                    if (x < w - 1) m = Math.Min(m, M[(y - 1) * w + x + 1]);
                    M[y * w + x] = e.Mag[y * w + x] + m;
                }
            int[] yol = new int[h];
            int bx = 0; for (int x = 1; x < w; x++) if (M[(h - 1) * w + x] < M[(h - 1) * w + bx]) bx = x;
            yol[h - 1] = bx;
            for (int y = h - 1; y > 0; y--)
            {
                int cx = yol[y], nx = cx; float m = M[(y - 1) * w + cx];
                if (cx > 0 && M[(y - 1) * w + cx - 1] < m) { m = M[(y - 1) * w + cx - 1]; nx = cx - 1; }
                if (cx < w - 1 && M[(y - 1) * w + cx + 1] < m) { nx = cx + 1; }
                yol[y - 1] = nx;
            }
            return yol;
        }
    }
}
