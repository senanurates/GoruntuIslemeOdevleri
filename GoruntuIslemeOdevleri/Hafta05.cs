#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ BULANIKLAŞTIRMA / FİLTRE ALGORİTMALARI ═════════════════════════
    // Tüm diziler BGRA (B, G, R, A) sırasındadır; sınır pikselleri en yakın kenar pikseliyle genişletilir.
    public static class Filtre
    {
        public static readonly string[] Adlar = { "Mean (Ortalama)", "Median (Orta Değer)", "Gauss" };

        private static int C(int v, int n) { return v < 0 ? 0 : (v >= n ? n - 1 : v); }
        private static byte B(double v) { return (byte)(v < 0 ? 0 : (v > 255 ? 255 : Math.Round(v))); }

        public static double GaussSigma(int k) { return 0.3 * ((k - 1) * 0.5 - 1) + 0.8; }

        public static double[] Gauss1D(int k, double sigma)
        {
            double[] g = new double[k]; double top = 0; int r = k / 2;
            for (int i = 0; i < k; i++) { double d = i - r; g[i] = Math.Exp(-d * d / (2 * sigma * sigma)); top += g[i]; }
            for (int i = 0; i < k; i++) g[i] /= top;
            return g;
        }

        /// <summary>Ayrılabilir (önce yatay sonra dikey) çekirdekle evrişim.</summary>
        public static byte[] Ayrik(byte[] s, int w, int h, double[] k1)
        {
            int r = k1.Length / 2;
            float[] tmp = new float[w * h * 3];
            byte[] o = new byte[s.Length];
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                    for (int c = 0; c < 3; c++)
                    {
                        double a = 0;
                        for (int t = 0; t < k1.Length; t++) a += k1[t] * s[(y * w + C(x + t - r, w)) * 4 + c];
                        tmp[(y * w + x) * 3 + c] = (float)a;
                    }
            });
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    for (int c = 0; c < 3; c++)
                    {
                        double a = 0;
                        for (int t = 0; t < k1.Length; t++) a += k1[t] * tmp[(C(y + t - r, h) * w + x) * 3 + c];
                        o[i + c] = B(a);
                    }
                    o[i + 3] = 255;
                }
            });
            return o;
        }

        public static byte[] Mean(byte[] s, int w, int h, int k)
        {
            double[] u = new double[k];
            for (int i = 0; i < k; i++) u[i] = 1.0 / k;
            return Ayrik(s, w, h, u);
        }

        public static byte[] Gauss(byte[] s, int w, int h, int k, double sigma)
        {
            if (sigma <= 0) sigma = GaussSigma(k);
            return Ayrik(s, w, h, Gauss1D(k, sigma));
        }

        /// <summary>Ayrılamayan (2 boyutlu) çekirdekle evrişim; çekirdek toplamı 1 olmalı.</summary>
        public static byte[] Konv2D(byte[] s, int w, int h, double[,] K)
        {
            int k = K.GetLength(0), r = k / 2;
            byte[] o = new byte[s.Length];
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    double b = 0, g = 0, rr = 0;
                    for (int j = 0; j < k; j++)
                    {
                        int yy = C(y + j - r, h);
                        for (int i = 0; i < k; i++)
                        {
                            int q = (yy * w + C(x + i - r, w)) * 4; double wt = K[j, i];
                            b += wt * s[q]; g += wt * s[q + 1]; rr += wt * s[q + 2];
                        }
                    }
                    int p = (y * w + x) * 4;
                    o[p] = B(b); o[p + 1] = B(g); o[p + 2] = B(rr); o[p + 3] = 255;
                }
            });
            return o;
        }

        /// <summary>
        /// Median (ders notlarındaki gibi): pencere pikselleri GRİ DEĞERE (0,299R + 0,587G + 0,114B) göre sıralanır,
        /// sıranın ortasındaki pikselin R, G, B değerleri birlikte alınır. Böylece kanallar karışmaz, yeni renk üretilmez.
        /// </summary>
        public static byte[] Median(byte[] s, int w, int h, int k)
        {
            int r = k / 2, n = k * k;
            byte[] o = new byte[s.Length];
            Parallel.For(0, h, y =>
            {
                int[] gri = new int[n], idx = new int[n];
                for (int x = 0; x < w; x++)
                {
                    int m = 0;
                    for (int j = -r; j <= r; j++)
                    {
                        int yy = C(y + j, h);
                        for (int i = -r; i <= r; i++) { int q = (yy * w + C(x + i, w)) * 4; idx[m] = q; gri[m] = Gri(s, q); m++; }
                    }
                    Array.Sort(gri, idx);
                    int p = (y * w + x) * 4, sec = idx[n / 2];
                    o[p] = s[sec]; o[p + 1] = s[sec + 1]; o[p + 2] = s[sec + 2]; o[p + 3] = 255;
                }
            });
            return o;
        }

        private static int Gri(byte[] s, int i) { return (s[i + 2] * 299 + s[i + 1] * 587 + s[i] * 114) / 1000; }

        /// <summary>
        /// ÖDEV 7 - "EN ÇOK TEKRAR EDEN RENK" (Mode) filtresi: pencere içindeki piksellerin gri değerlerine bakılır,
        /// en sık geçen gri değere sahip pikselin rengi merkeze atanır. Eşitlikte merkeze en yakın gri değer seçilir.
        /// </summary>
        public static byte[] Mode(byte[] s, int w, int h, int k)
        {
            int r = k / 2, n = k * k;
            byte[] o = new byte[s.Length];
            Parallel.For(0, h, y =>
            {
                int[] sayi = new int[256], ilk = new int[256], gor = new int[n];
                for (int x = 0; x < w; x++)
                {
                    int m = 0;
                    for (int j = -r; j <= r; j++)
                    {
                        int yy = C(y + j, h);
                        for (int i = -r; i <= r; i++)
                        {
                            int q = (yy * w + C(x + i, w)) * 4, g = Gri(s, q);
                            if (sayi[g] == 0) { ilk[g] = q; gor[m++] = g; }
                            sayi[g]++;
                        }
                    }
                    int merkez = Gri(s, (y * w + x) * 4), en = -1, sec = merkez, enCnt = 0;
                    for (int t = 0; t < m; t++)
                    {
                        int g = gor[t];
                        if (sayi[g] > enCnt || (sayi[g] == enCnt && Math.Abs(g - merkez) < Math.Abs(sec - merkez))) { enCnt = sayi[g]; sec = g; en = ilk[g]; }
                    }
                    int p = (y * w + x) * 4;
                    o[p] = s[en]; o[p + 1] = s[en + 1]; o[p + 2] = s[en + 2]; o[p + 3] = 255;
                    for (int t = 0; t < m; t++) sayi[gor[t]] = 0;
                }
            });
            return o;
        }

        /// <summary>
        /// ÖDEV 2 - KENDİ ALGORİTMAM: "Medyan Merkezli Sigma Ortalaması". Pencerenin medyan gri değeri bulunur,
        /// yalnızca bu değere T'den fazla uzak olmayan pikseller ortalanır. Tuz-biber gibi aykırı değerler elenir
        /// (medyan gibi), kenarın karşı tarafındaki pikseller ortalamaya girmez (kenar korunur), benzer pikseller
        /// ise ortalanır (Mean gibi yumuşatır).
        /// </summary>
        public static byte[] SigmaMedyan(byte[] s, int w, int h, int k, int T)
        {
            int r = k / 2, n = k * k;
            byte[] o = new byte[s.Length];
            Parallel.For(0, h, y =>
            {
                int[] g = new int[n], srt = new int[n], idx = new int[n];
                for (int x = 0; x < w; x++)
                {
                    int m = 0;
                    for (int j = -r; j <= r; j++)
                    {
                        int yy = C(y + j, h);
                        for (int i = -r; i <= r; i++) { int q = (yy * w + C(x + i, w)) * 4; idx[m] = q; g[m] = Gri(s, q); srt[m] = g[m]; m++; }
                    }
                    Array.Sort(srt);
                    int med = srt[n / 2], cnt = 0, b = 0, gg = 0, rr = 0;
                    for (int t = 0; t < n; t++)
                        if (Math.Abs(g[t] - med) <= T) { b += s[idx[t]]; gg += s[idx[t] + 1]; rr += s[idx[t] + 2]; cnt++; }
                    int p = (y * w + x) * 4;
                    o[p] = (byte)(b / cnt); o[p + 1] = (byte)(gg / cnt); o[p + 2] = (byte)(rr / cnt); o[p + 3] = 255;
                }
            });
            return o;
        }

        /// <summary>Conservative Smoothing: merkez, komşularının [min, max] aralığının dışındaysa o sınıra çekilir.</summary>
        public static byte[] Koruyucu(byte[] s, int w, int h, int k)
        {
            int r = k / 2;
            byte[] o = new byte[s.Length];
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    int p = (y * w + x) * 4;
                    for (int c = 0; c < 3; c++)
                    {
                        int mn = 255, mx = 0;
                        for (int j = -r; j <= r; j++)
                        {
                            int yy = C(y + j, h);
                            for (int i = -r; i <= r; i++)
                            {
                                if (i == 0 && j == 0) continue;
                                int v = s[(yy * w + C(x + i, w)) * 4 + c];
                                if (v < mn) mn = v; if (v > mx) mx = v;
                            }
                        }
                        int ce = s[p + c];
                        o[p + c] = (byte)(ce < mn ? mn : (ce > mx ? mx : ce));
                    }
                    o[p + 3] = 255;
                }
            });
            return o;
        }

        public static byte[] Uygula(int algo, byte[] s, int w, int h, int k)
        {
            if (algo == 0) return Mean(s, w, h, k);
            if (algo == 1) return Median(s, w, h, k);
            return Gauss(s, w, h, k, -1);
        }

        // ── Gürültü ve ölçüler ──
        public static byte[] TuzBiber(byte[] s, int w, int h, double oranYuzde, Random rnd)
        {
            byte[] o = (byte[])s.Clone();
            for (int i = 0; i < w * h; i++)
                if (rnd.NextDouble() * 100 < oranYuzde)
                {
                    byte v = (byte)(rnd.Next(2) == 0 ? 0 : 255);
                    o[i * 4] = o[i * 4 + 1] = o[i * 4 + 2] = v;
                }
            return o;
        }

        public static byte[] GaussGurultu(byte[] s, int w, int h, double sigma, Random rnd)
        {
            byte[] o = (byte[])s.Clone();
            for (int i = 0; i < w * h; i++)
            {
                double u1 = 1.0 - rnd.NextDouble(), u2 = rnd.NextDouble();
                double z = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2) * sigma;
                for (int c = 0; c < 3; c++) o[i * 4 + c] = B(o[i * 4 + c] + z);
            }
            return o;
        }

        public static double Psnr(byte[] a, byte[] b)
        {
            double t = 0; int n = 0;
            for (int i = 0; i < a.Length; i += 4)
                for (int c = 0; c < 3; c++) { double d = a[i + c] - b[i + c]; t += d * d; n++; }
            double mse = t / Math.Max(1, n);
            return mse < 1e-9 ? 99 : 10 * Math.Log10(255.0 * 255.0 / mse);
        }

        /// <summary>Kenar enerjisi: komşu pikseller arası gri fark toplamı (ayrıntı/keskinlik ölçüsü).</summary>
        public static double KenarEnerjisi(byte[] s, int w, int h)
        {
            double t = 0;
            for (int y = 0; y < h - 1; y++)
                for (int x = 0; x < w - 1; x++)
                {
                    int g = Gri(s, (y * w + x) * 4);
                    t += Math.Abs(g - Gri(s, (y * w + x + 1) * 4)) + Math.Abs(g - Gri(s, ((y + 1) * w + x) * 4));
                }
            return t;
        }

        public static Bitmap Bmp(byte[] b, int w, int h) { return ImageTools.FromBytes(b, w, h); }
    }

    // ═════════════════════════ HAFTA 5 ORTAK TABAN ═════════════════════════
    public abstract class Hafta05Taban : Hafta03Taban
    {
        protected static readonly Random Rnd = new Random(7);

        /// <summary>Resim seçtirir, en uzun kenar max pikselle sınırlanır, bayt dizisini döndürür.</summary>
        protected Bitmap Sec(int max, out byte[] bytes, out int w, out int h)
        {
            bytes = null; w = h = 0;
            Bitmap b = Kanal.Yukle(max);
            if (b == null) return null;
            bytes = ImageTools.GetBytes(b, out w, out h);
            return b;
        }

        protected ComboBox AddCombo2(string[] items, int sec, int genislik)
        {
            ComboBox c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = genislik, Font = Theme.F(11f), Margin = new Padding(0, 7, 14, 6) };
            c.Items.AddRange(items);
            c.SelectedIndex = sec;
            Bar.Controls.Add(c);
            return c;
        }

        protected static int Tek(int k) { return k % 2 == 0 ? k + 1 : k; }
    }

    // ═════════════════════════ HAFTA 5 - ÖDEV 1 (MEAN / MEDIAN / GAUSS KARŞILAŞTIRMASI) ═════════════════════════
    public class Hafta05_Odev01 : Hafta05Taban
    {
        private static readonly string[] ResimAd = { "İnsan yüzü (saç/kirpik)", "Izgara / tekrar eden çizgiler", "Manzara", "Tuz-biber gürültülü" };
        private static readonly int[] Boy = { 3, 5, 7, 9 };

        private readonly byte[][] orj = new byte[4][];
        private readonly byte[][] temiz = new byte[4][];      // gürültüsüz referans (yalnızca 4. resim için)
        private readonly int[] W = new int[4], H = new int[4];
        private readonly Dictionary<string, byte[]>[] sonuc = new Dictionary<string, byte[]>[4];
        private readonly PixelBox picOrj = new PixelBox(), picSheet = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly ComboBox cbResim;
        private readonly NumericUpDown nudOran;

        public Hafta05_Odev01()
        {
            AddButton("1) Yüz Yükle", (s, e) => ResimYukle(0), 120);
            AddButton("2) Izgara Yükle", (s, e) => ResimYukle(1), 140);
            AddButton("3) Manzara Yükle", (s, e) => ResimYukle(2), 150);
            AddButton("4) Resim + Tuz-Biber", (s, e) => ResimYukle(3), 180);
            AddLabel("Tuz-biber %:", 90);
            nudOran = AddNumeric(1, 40, 10, 60);
            AddButton("Hepsini Çalıştır", (s, e) => Calistir(), 150);
            AddLabel("Göster:", 55);
            cbResim = AddCombo2(ResimAd, 0, 230);
            cbResim.SelectedIndexChanged += (s, e) => Goster();

            for (int i = 0; i < 4; i++) sonuc[i] = new Dictionary<string, byte[]>();
            metin.Text = Yorum();

            TableLayoutPanel t = Izgara(2, 2, 66f, 34f);
            t.ColumnStyles[0].Width = 28; t.ColumnStyles[1].Width = 72;
            t.Controls.Add(Kart("Orijinal", picOrj, null), 0, 0);
            t.Controls.Add(Kart("Satırlar: Mean, Median, Gauss  |  Sütunlar: 3x3, 5x5, 7x7, 9x9", picSheet, null), 1, 0);
            Panel mk = Kart("Ölçümler ve yorum", metin, null);
            t.Controls.Add(mk, 0, 1);
            t.SetColumnSpan(mk, 2);
            Build(t);
            Info.Text = "4 resmi yükleyin (örnek: Resimler klasöründeki portre, izgara_resim, manzara), sonra \"Hepsini Çalıştır\".";
        }

        private void ResimYukle(int i)
        {
            byte[] b; int w, h;
            Bitmap bm = Sec(300, out b, out w, out h);
            if (bm == null) return;
            bm.Dispose();
            W[i] = w; H[i] = h; temiz[i] = null;
            if (i == 3) { temiz[i] = b; b = Filtre.TuzBiber(b, w, h, (double)nudOran.Value, Rnd); }
            orj[i] = b;
            sonuc[i].Clear();
            cbResim.SelectedIndex = i;
            Goster();
            Info.Text = string.Format("{0} yüklendi ({1} x {2}).{3}", ResimAd[i], w, h, i == 3 ? " Tuz-biber gürültüsü eklendi." : "");
        }

        private void Calistir()
        {
            int say = 0;
            for (int i = 0; i < 4; i++) if (orj[i] != null) say++;
            if (say == 0) { MessageBox.Show("Önce en az bir resim yükleyin."); return; }
            Cursor.Current = Cursors.WaitCursor;
            Stopwatch sw = Stopwatch.StartNew();
            for (int i = 0; i < 4; i++)
            {
                if (orj[i] == null) continue;
                sonuc[i].Clear();
                for (int a = 0; a < 3; a++)
                    foreach (int k in Boy)
                    {
                        sonuc[i][a + "_" + k] = Filtre.Uygula(a, orj[i], W[i], H[i], k);
                        Info.Text = string.Format("Çalışıyor: resim {0}/4, {1} {2}x{2}...", i + 1, Filtre.Adlar[a], k);
                        Application.DoEvents();
                    }
            }
            Cursor.Current = Cursors.Default;
            Goster();
            Info.Text = string.Format("{0} resim x 3 algoritma x 4 matris = {1} sonuç, {2:0.0} sn.", say, say * 12, sw.Elapsed.TotalSeconds);
        }

        private void Goster()
        {
            int i = cbResim.SelectedIndex;
            if (orj[i] == null) { SetImage(picOrj, null); SetImage(picSheet, null); metin.Text = Yorum(); return; }
            SetImage(picOrj, Filtre.Bmp(orj[i], W[i], H[i]));
            if (sonuc[i].Count == 0) { SetImage(picSheet, null); metin.Text = Yorum(); return; }

            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            string[] kisa = { "Mean", "Median", "Gauss" };
            for (int a = 0; a < 3; a++)
                foreach (int k in Boy)
                {
                    Bitmap b = Filtre.Bmp(sonuc[i][a + "_" + k], W[i], H[i]);
                    gecici.Add(b);
                    items.Add(new KeyValuePair<string, Bitmap>(kisa[a] + " " + k + "x" + k, b));
                }
            Bitmap sheet = ImageTools.MakeSheet(items, 4, 260);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);

            // Ölçümler
            double e0 = Filtre.KenarEnerjisi(orj[i], W[i], H[i]);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ÖLÇÜMLER: " + ResimAd[i]);
            if (temiz[i] != null) sb.AppendLine(string.Format("Gürültülü resmin temiz resme göre PSNR = {0:0.0} dB (filtre uygulanmamış)", Filtre.Psnr(temiz[i], orj[i])));
            sb.AppendLine("Ayrıntı korunumu (%) = sonuçtaki kenar enerjisi / orijinaldeki.  Düşük = daha çok bulanık." + (temiz[i] != null ? "  PSNR: temiz resme yakınlık (yüksek = iyi)." : ""));
            sb.AppendLine();
            sb.AppendLine(string.Format("{0,-22}{1,14}{2,14}{3,14}{4,14}", "", "3x3", "5x5", "7x7", "9x9"));
            double bestPsnr = -1; string bestAd = "";
            for (int a = 0; a < 3; a++)
            {
                StringBuilder satir = new StringBuilder(string.Format("{0,-22}", Filtre.Adlar[a]));
                foreach (int k in Boy)
                {
                    byte[] r = sonuc[i][a + "_" + k];
                    double ko = 100.0 * Filtre.KenarEnerjisi(r, W[i], H[i]) / Math.Max(1, e0);
                    string d = string.Format("%{0:0}", ko);
                    if (temiz[i] != null)
                    {
                        double p = Filtre.Psnr(temiz[i], r);
                        d += string.Format(" / {0:0.0}dB", p);
                        if (p > bestPsnr) { bestPsnr = p; bestAd = Filtre.Adlar[a] + " " + k + "x" + k; }
                    }
                    satir.Append(string.Format("{0,14}", d));
                }
                sb.AppendLine(satir.ToString());
            }
            if (temiz[i] != null) sb.AppendLine(string.Format("\n>> Bu resimde temiz resme en yakın sonuç: {0}  (PSNR {1:0.0} dB)", bestAd, bestPsnr));
            sb.AppendLine();
            sb.Append(Yorum());
            metin.Text = sb.ToString();
        }

        private static string Yorum()
        {
            return
"YORUM (genel gözlemler; ölçümlerle birlikte okuyun)\n" +
"• MEAN: her pikseli komşularının ortalamasıyla değiştirir. Ayrıntıyı ve kenarı eşit derecede bulanıklaştırır; tuz-biber gibi aykırı değerleri silmez, sadece çevresine yayar (leke olur). Matris büyüdükçe bulanıklık hızla artar.\n" +
"• MEDIAN: pencerenin ortancasını alır. TUZ-BİBER GÜRÜLTÜSÜNDE EN İYİ SONUCU VERİR (aykırı değerler sıralamada uçta kalır, elenir) ve kenarları Mean'e göre korur. Çizgi kalınlığı pencerenin yarısından küçükse çizgiyi tamamen siler (ızgara resminde 5x5 ve üstü ince çizgileri yok eder). Saç/kirpik gibi ince ayrıntıları da yok edebilir.\n" +
"• GAUSS: merkeze yakın piksellere daha çok ağırlık verir; Mean'e göre daha doğal ve daha az \"bloklu\" bulanıklık üretir, ayrıntıyı biraz daha korur. Gauss gürültüsüne karşı iyidir, tuz-biberde Mean gibi leke bırakır. Izgarayı silmez, soluklaştırır.\n" +
"• MATRİS BOYUTU: 3x3 ince ayrıntıyı korur ama az temizler; 5x5 çoğu durumda dengeli; 7x7 ve 9x9 resmi belirgin şekilde bulanıklaştırır (saç, kirpik, ızgara kaybolur). Tuz-biber oranı yüksekse (%10+) Median için en az 5x5 gerekir.\n" +
"• ÖZET: Tuz-biber → Median 3x3/5x5. Gauss tipi gürültü ve genel yumuşatma → Gauss 5x5. Hızlı ama kaba → Mean. Ayrıntıyı (saç, kirpik, manzara dokusu) korumak istiyorsak küçük matris seçilmelidir.";
        }
    }

    // ═════════════════════════ HAFTA 5 - ÖDEV 2 (KENDİ BULANIKLAŞTIRMA ALGORİTMAM) ═════════════════════════
    public class Hafta05_Odev02 : Hafta05Taban
    {
        private readonly PixelBox picSheet = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly ComboBox cbGurultu;
        private readonly NumericUpDown nudMiktar, nudT, nudK;
        private byte[] temiz;
        private int w, h;

        public Hafta05_Odev02()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Gürültü:", 65);
            cbGurultu = AddCombo2(new[] { "Tuz-biber", "Gauss gürültüsü", "Yok" }, 0, 140);
            AddLabel("Miktar:", 55);
            nudMiktar = AddNumeric(1, 60, 10, 60);
            AddLabel("Matris:", 55);
            nudK = AddNumeric(3, 9, 5, 55);
            AddLabel("T (eşik):", 65);
            nudT = AddNumeric(1, 120, 40, 60);
            AddButton("Karşılaştır", (s, e) => Calistir(), 130);

            metin.Text = Aciklama();
            TableLayoutPanel t = Izgara(2, 1, 100f);
            t.ColumnStyles[0].Width = 62; t.ColumnStyles[1].Width = 38;
            t.Controls.Add(Kart("Gürültülü resim ve algoritmaların sonuçları", picSheet, null), 0, 0);
            t.Controls.Add(Kart("Algoritma ve performans", metin, null), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin, gürültü ve matris boyutunu seçip \"Karşılaştır\"a basın.";
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(350, out b, out ww, out hh);
            if (bm == null) return;
            bm.Dispose();
            temiz = b; w = ww; h = hh;
            Info.Text = string.Format("Resim {0} x {1}.", w, h);
        }

        private void Calistir()
        {
            if (temiz == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            Cursor.Current = Cursors.WaitCursor;
            int k = Tek((int)nudK.Value), T = (int)nudT.Value, g = cbGurultu.SelectedIndex;
            byte[] gur = g == 0 ? Filtre.TuzBiber(temiz, w, h, (double)nudMiktar.Value, Rnd)
                       : g == 1 ? Filtre.GaussGurultu(temiz, w, h, (double)nudMiktar.Value, Rnd) : temiz;

            string[] ad = { "Mean", "Median", "Gauss", "Conservative Smoothing", "KENDİ ALGORİTMAM (Medyan Merkezli Sigma)" };
            byte[][] r = new byte[5][]; double[] ms = new double[5];
            for (int i = 0; i < 5; i++)
            {
                Stopwatch sw = Stopwatch.StartNew();
                switch (i)
                {
                    case 0: r[i] = Filtre.Mean(gur, w, h, k); break;
                    case 1: r[i] = Filtre.Median(gur, w, h, k); break;
                    case 2: r[i] = Filtre.Gauss(gur, w, h, k, -1); break;
                    case 3: r[i] = Filtre.Koruyucu(gur, w, h, k); break;
                    default: r[i] = Filtre.SigmaMedyan(gur, w, h, k, T); break;
                }
                sw.Stop(); ms[i] = sw.Elapsed.TotalMilliseconds;
            }

            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            Bitmap b0 = Filtre.Bmp(gur, w, h); gecici.Add(b0);
            items.Add(new KeyValuePair<string, Bitmap>(g == 2 ? "Orijinal" : "Gürültülü", b0));
            string[] kisa = { "Mean", "Median", "Gauss", "Conservative", "Kendi alg." };
            for (int i = 0; i < 5; i++) { Bitmap b = Filtre.Bmp(r[i], w, h); gecici.Add(b); items.Add(new KeyValuePair<string, Bitmap>(kisa[i], b)); }
            Bitmap sheet = ImageTools.MakeSheet(items, 3, 300);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);

            double e0 = Filtre.KenarEnerjisi(temiz, w, h);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("PERFORMANS ({0} x {1} piksel, {2}x{2} matris, T = {3})", w, h, k, T));
            if (g != 2) sb.AppendLine(string.Format("Gürültülü resmin PSNR'si (temize göre): {0:0.0} dB", Filtre.Psnr(temiz, gur)));
            sb.AppendLine();
            sb.AppendLine(string.Format("{0,-40}{1,10}{2,12}{3,12}", "Algoritma", "Süre(ms)", "PSNR(dB)", "Ayrıntı%"));
            int en = 0;
            for (int i = 0; i < 5; i++)
            {
                double p = Filtre.Psnr(temiz, r[i]), ko = 100.0 * Filtre.KenarEnerjisi(r[i], w, h) / Math.Max(1, e0);
                if (p > Filtre.Psnr(temiz, r[en])) en = i;
                sb.AppendLine(string.Format("{0,-40}{1,10:0.0}{2,12:0.0}{3,12:0}", ad[i], ms[i], p, ko));
            }
            sb.AppendLine(string.Format("\n>> Temiz resme en yakın: {0}", ad[en]));
            sb.AppendLine("(PSNR yüksek = temiz resme yakın.  Ayrıntı% = kenar/keskinlik korunumu; gürültü ayrıntı% değerini şişirir.)\n");
            sb.Append(Aciklama());
            metin.Text = sb.ToString();
            Cursor.Current = Cursors.Default;
            Info.Text = string.Format("Karşılaştırma tamam. En yüksek PSNR: {0}", ad[en]);
        }

        private static string Aciklama()
        {
            return
"KENDİ ALGORİTMAM: MEDYAN MERKEZLİ SİGMA ORTALAMASI (kenar koruyan bulanıklaştırma)\n\n" +
"Fikir: Mean tüm komşuları ortalar (kenar bulanır, aykırı gürültü yayılır). Median aykırıyı eler ama ince ayrıntıyı da siler. İkisinin iyi yanını birleştirdim:\n" +
"  1) Pencere (k x k) içindeki piksellerin gri değerlerinin MEDYANI bulunur → gm.\n" +
"  2) Yalnızca gri değeri gm'ye en fazla T kadar uzak olan pikseller seçilir (|g - gm| ≤ T).\n" +
"  3) Seçilen piksellerin R, G, B değerlerinin ORTALAMASI merkeze yazılır.\n\n" +
"Neden çalışır: Tuz-biber pikselleri medyandan çok uzak olduğu için seçilmez (Median gibi elenir). Kenarın öbür tarafındaki pikseller de medyandan T'den fazla uzaktır, ortalamaya girmez (kenar korunur). Aynı bölgedeki benzer pikseller ortalanır, böylece Gauss/Mean gibi yumuşak, lekesiz bir sonuç çıkar. T büyüdükçe algoritma Mean'e, küçüldükçe Median'a yaklaşır.\n\n" +
"Diğer algoritmalar (araştırma): CONSERVATIVE SMOOTHING merkezi komşuların [min, max] aralığına çeker (sadece tek piksellik gürültüyü düzeltir, çok hızlıdır, ama büyük lekeleri temizleyemez). CRIMMINS SPECKLE REMOVAL benek gürültüsünü komşularla karşılaştırıp piksellere ±1 ekleyip çıkararak yinelemeli temizler. FREKANS FİLTRELERİ görüntüyü Fourier uzayına alıp yüksek frekansları (gürültü ve keskin kenarlar) bastırır (alçak geçiren filtre).\n\n" +
"Performans: Mean ayrılabilir olduğu için en hızlıdır. Median ve kendi algoritmam pencereyi sıraladığı için yavaştır (matris büyüdükçe daha da). Gauss hızlıdır. Conservative sıralama yapmadığı için hızlıdır.";
        }
    }

    // ═════════════════════════ HAFTA 5 - ÖDEV 3 (REKLAMI BUZLU CAMA ÇEVİR) ═════════════════════════
    public class Hafta05_Odev03 : Hafta05Taban
    {
        private readonly PixelBox picKaynak = new PixelBox(), picSonuc = new PixelBox();
        private readonly List<Point> nok = new List<Point>();
        private readonly NumericUpDown nudR;
        private byte[] src; private int w, h;

        public Hafta05_Odev03()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Buzlanma gücü:", 110);
            nudR = AddNumeric(1, 12, 4, 55);
            AddButton("Uygula", (s, e) => Uygula(), 100);
            AddButton("Noktaları Sıfırla", (s, e) => Sifirla(), 160);

            picKaynak.Cursor = Cursors.Cross;
            picKaynak.MouseDown += (s, e) =>
            {
                if (src == null || e.Button != MouseButtons.Left) return;
                int x, y;
                if (!picKaynak.TryGetImagePoint(e.Location, out x, out y)) return;
                if (nok.Count >= 4) { Info.Text = "4 köşe seçildi. Yenisi için \"Noktaları Sıfırla\"."; return; }
                nok.Add(new Point(x, y));
                picKaynak.Invalidate();
                if (nok.Count == 4) Uygula(); else Info.Text = string.Format("{0}/4 köşe seçildi.", nok.Count);
            };
            picKaynak.Paint += (s, e) =>
            {
                if (picKaynak.Image == null || nok.Count == 0) return;
                Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                PointF[] p = new PointF[nok.Count];
                for (int i = 0; i < p.Length; i++) p[i] = Cizim.ToCtrl(picKaynak, picKaynak.Image, nok[i]);
                using (Pen pn = new Pen(Color.Red, 2f) { DashStyle = DashStyle.Dash })
                {
                    for (int i = 0; i < p.Length - 1; i++) g.DrawLine(pn, p[i], p[i + 1]);
                    if (p.Length == 4) g.DrawLine(pn, p[3], p[0]);
                }
                foreach (PointF q in p) { g.FillEllipse(Brushes.White, q.X - 6, q.Y - 6, 12, 12); g.DrawEllipse(Pens.Red, q.X - 6, q.Y - 6, 12, 12); }
            };

            TableLayoutPanel t = Izgara(2, 1);
            t.Controls.Add(Kart("Reklamın 4 köşesine tıklayın", picKaynak, null), 0, 0);
            t.Controls.Add(Kart("Reklam buzlu cama dönüştü", picSonuc, null), 1, 0);
            Build(t);
            Info.Text = "Reklam olan bir resim yükleyin (örnek: Resimler/bina_perspektif_tabela.jpg) ve reklamın 4 köşesine tıklayın.";
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(800, out b, out ww, out hh);
            if (bm == null) return;
            src = b; w = ww; h = hh;
            SetImage(picKaynak, bm);
            Sifirla();
        }

        private void Sifirla() { nok.Clear(); SetImage(picSonuc, null); picKaynak.Invalidate(); }

        private void Uygula()
        {
            if (src == null || nok.Count < 3) { Info.Text = "Önce reklamın köşelerine tıklayın."; return; }
            int R = (int)nudR.Value;
            bool[] maske = Maske(nok.ToArray(), w, h);
            int x0 = w, y0 = h, x1 = 0, y1 = 0;
            foreach (Point p in nok) { x0 = Math.Min(x0, p.X); y0 = Math.Min(y0, p.Y); x1 = Math.Max(x1, p.X); y1 = Math.Max(y1, p.Y); }

            // 1) BUZLU CAM ETKİSİ: her piksel, çevresinden rastgele seçilen bir komşunun rengini alır (cam dokusu)
            byte[] t = (byte[])src.Clone();
            for (int y = Math.Max(0, y0); y <= Math.Min(h - 1, y1); y++)
                for (int x = Math.Max(0, x0); x <= Math.Min(w - 1, x1); x++)
                {
                    if (!maske[y * w + x]) continue;
                    int xx = Math.Max(0, Math.Min(w - 1, x + Rnd.Next(-R, R + 1))), yy = Math.Max(0, Math.Min(h - 1, y + Rnd.Next(-R, R + 1)));
                    int si = (yy * w + xx) * 4, di = (y * w + x) * 4;
                    t[di] = src[si]; t[di + 1] = src[si + 1]; t[di + 2] = src[si + 2];
                }
            // 2) Bulanıklaştır (2 geçiş) → reklam okunamaz hale gelir
            byte[] bl = Filtre.Mean(Filtre.Mean(t, w, h, 2 * R + 1), w, h, 2 * R + 1);
            // 3) Beyaza çalan %25 opak katman: "buzlu cam" görünümü
            byte[] o = (byte[])src.Clone();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!maske[y * w + x]) continue;
                    int i = (y * w + x) * 4;
                    for (int c = 0; c < 3; c++) o[i + c] = (byte)(bl[i + c] * 0.75 + 255 * 0.25);
                }
            SetImage(picSonuc, Filtre.Bmp(o, w, h));
            Info.Text = string.Format("Seçilen bölge buzlu cama çevrildi (güç {0}: rastgele kaydırma ±{0} px + {1}x{1} Mean x2 + %25 beyaz).", R, 2 * R + 1);
        }

        public static bool[] Maske(Point[] p, int w, int h)
        {
            using (Bitmap m = new Bitmap(w, h))
            using (Graphics g = Graphics.FromImage(m))
            using (GraphicsPath gp = new GraphicsPath())
            {
                g.Clear(Color.Black);
                gp.AddPolygon(p);
                g.FillPath(Brushes.White, gp);
                int mw, mh; byte[] d = ImageTools.GetBytes(m, out mw, out mh);
                bool[] r = new bool[w * h];
                for (int i = 0; i < r.Length; i++) r[i] = d[i * 4] > 127;
                return r;
            }
        }
    }

    // ═════════════════════════ HAFTA 5 - ÖDEV 4 (GAUSS'TA STANDART SAPMANIN ETKİSİ) ═════════════════════════
    public class Hafta05_Odev04 : Hafta05Taban
    {
        private static readonly double[] Sig = { 0.5, 1, 2, 3, 5 };
        private readonly byte[][] im = new byte[2][];
        private readonly int[] W = new int[2], H = new int[2];
        private readonly PixelBox picSheet = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly CheckBox chkSabit;
        private readonly NumericUpDown nudSabit;

        public Hafta05_Odev04()
        {
            AddButton("Resim A Yükle", (s, e) => ResimYukle(0), 140);
            AddButton("Resim B Yükle", (s, e) => ResimYukle(1), 140);
            chkSabit = AddCheck("Matris boyutu sabit:", 170);
            nudSabit = AddNumeric(3, 21, 9, 55);
            AddButton("σ Değerlerini Karşılaştır", (s, e) => Calistir(), 220);

            metin.Text = Aciklama();
            TableLayoutPanel t = Izgara(2, 1);
            t.ColumnStyles[0].Width = 66; t.ColumnStyles[1].Width = 34;
            t.Controls.Add(Kart("Üst satır: Resim A, alt satır: Resim B  (σ = 0,5 / 1 / 2 / 3 / 5)", picSheet, null), 0, 0);
            t.Controls.Add(Kart("Çekirdek ve yorum", metin, null), 1, 0);
            Build(t);
            Info.Text = "En az bir resim yükleyin. \"Matris boyutu sabit\" işaretliyse hepsi aynı boyutta, değilse k = 2·⌈3σ⌉+1 ile hesaplanır.";
        }

        private void ResimYukle(int i)
        {
            byte[] b; int w, h;
            Bitmap bm = Sec(300, out b, out w, out h);
            if (bm == null) return;
            bm.Dispose();
            im[i] = b; W[i] = w; H[i] = h;
            Info.Text = string.Format("Resim {0} yüklendi ({1} x {2}).", i == 0 ? "A" : "B", w, h);
        }

        private void Calistir()
        {
            if (im[0] == null && im[1] == null) { MessageBox.Show("Önce en az bir resim yükleyin."); return; }
            Cursor.Current = Cursors.WaitCursor;
            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            StringBuilder sb = new StringBuilder("SONUÇLAR\n\n");
            for (int i = 0; i < 2; i++)
            {
                if (im[i] == null) continue;
                foreach (double sg in Sig)
                {
                    int k = chkSabit.Checked ? Tek((int)nudSabit.Value) : Tek(2 * (int)Math.Ceiling(3 * sg) + 1);
                    byte[] r = Filtre.Gauss(im[i], W[i], H[i], k, sg);
                    Bitmap b = Filtre.Bmp(r, W[i], H[i]); gecici.Add(b);
                    items.Add(new KeyValuePair<string, Bitmap>(string.Format("{0}  σ={1}  ({2}x{2})", i == 0 ? "A" : "B", sg, k), b));
                }
            }
            Bitmap sheet = ImageTools.MakeSheet(items, 5, 230);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);

            sb.AppendLine("Tek boyutlu Gauss çekirdekleri (toplam = 1):");
            foreach (double sg in Sig)
            {
                int k = chkSabit.Checked ? Tek((int)nudSabit.Value) : Tek(2 * (int)Math.Ceiling(3 * sg) + 1);
                double[] g = Filtre.Gauss1D(k, sg);
                StringBuilder s2 = new StringBuilder();
                foreach (double v in g) s2.AppendFormat("{0:0.000} ", v);
                sb.AppendLine(string.Format("σ={0}, k={1}, merkez ağırlık {2:0.000}:\n   {3}", sg, k, g[k / 2], s2));
            }
            sb.AppendLine();
            sb.Append(Aciklama());
            metin.Text = sb.ToString();
            Cursor.Current = Cursors.Default;
            Info.Text = "Küçük σ: neredeyse hiç bulanıklık. Büyük σ: güçlü bulanıklık. Sabit 9x9'da büyük σ Mean'e yaklaşır.";
        }

        private static string Aciklama()
        {
            return
"STANDART SAPMA (σ) NE İŞE YARAR?\n" +
"Gauss çekirdeği G(x,y) = exp(-(x²+y²) / (2σ²)) (toplamı 1 olacak şekilde normalize edilir). σ, çan eğrisinin GENİŞLİĞİNİ belirler:\n\n" +
"• KÜÇÜK σ (0,5): çan dar ve sivri; neredeyse tüm ağırlık merkez pikselde. Komşular çok az katkı verir → resim hemen hemen değişmez (hafif yumuşatma). 1 piksellik gürültüyü ve ince çizgileri korur.\n" +
"• ORTA σ (1-2): merkez ve yakın komşular belirgin ağırlık alır → gürültü azalır, kenarlar hafif yumuşar, ayrıntı büyük oranda korunur. Pratikte en çok kullanılan aralık.\n" +
"• BÜYÜK σ (3-5): çan geniş ve yayvan; uzak komşular da ortalamaya girer → güçlü bulanıklık, ince ayrıntılar (saç, çizgi, yazı) kaybolur. σ arttıkça sonuç, ağırlıkları eşit olan Mean filtresine yaklaşır.\n\n" +
"MATRİS BOYUTUYLA İLİŞKİ: Ağırlıkların ~%99,7'si ±3σ içinde olduğundan uygun boyut k = 2·⌈3σ⌉ + 1'dir (σ=1 → 7x7 yetmez, 7x7 yeter; σ=2 → 13x13). Matris σ'ya göre çok küçükse (ör. σ=5 için 9x9) çekirdek çanın tepesinden KESİLİR ve neredeyse düz olur → Mean filtresine döner, istenen bulanıklığa ulaşılamaz. Matris σ'ya göre çok büyükse uçlardaki ağırlıklar ≈ 0 olur, sadece hesap süresi artar. \"Matris boyutu sabit\" kutusunu işaretleyerek bunu görebilirsiniz.\n\n" +
"SONUÇ: Bulanıklığın şiddetini asıl σ belirler, matris boyutu ise çanın ne kadarının kullanılacağını (doğruluğu) belirler. Farklı resimlerde (A: ayrıntılı/kenarlı, B: yumuşak) küçük σ'da fark neredeyse görünmez, büyük σ'da ayrıntılı resim daha çok değişir.";
        }
    }

    // ═════════════════════════ HAFTA 5 - ÖDEV 5 (BİNAYI NET, ARKA PLANI BULANIK YAP) ═════════════════════════
    public class Hafta05_Odev05 : Hafta05Taban
    {
        private readonly PixelBox picKaynak = new PixelBox(), picSonuc = new PixelBox();
        private readonly List<Point> nok = new List<Point>();
        private readonly ComboBox cbMod;
        private readonly NumericUpDown nudK;
        private byte[] src; private int w, h;
        private bool kapali;
        private Point fare; private bool fareVar;

        public Hafta05_Odev05()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Seçim:", 50);
            cbMod = AddCombo2(new[] { "Çokgen (çok nokta)", "Dikdörtgen (2 nokta)" }, 0, 200);
            cbMod.SelectedIndexChanged += (s, e) => Sifirla();
            AddLabel("Mean matris:", 100);
            nudK = AddNumeric(3, 51, 15, 55);
            AddButton("Çokgeni Bitir ve Uygula", (s, e) => Bitir(), 220);
            AddButton("Sıfırla", (s, e) => Sifirla(), 90);

            picKaynak.Cursor = Cursors.Cross;
            picKaynak.MouseDown += (s, e) =>
            {
                if (src == null || e.Button != MouseButtons.Left || kapali) return;
                int x, y;
                if (!picKaynak.TryGetImagePoint(e.Location, out x, out y)) return;
                if (cbMod.SelectedIndex == 1)
                {
                    nok.Add(new Point(x, y));
                    if (nok.Count == 2)
                    {
                        Point a = nok[0], b = nok[1];
                        nok.Clear();
                        nok.Add(new Point(a.X, a.Y)); nok.Add(new Point(b.X, a.Y)); nok.Add(new Point(b.X, b.Y)); nok.Add(new Point(a.X, b.Y));
                        Bitir();
                    }
                    else Info.Text = "Dikdörtgenin karşı köşesine tıklayın.";
                }
                else
                {
                    nok.Add(new Point(x, y));
                    Info.Text = string.Format("{0} nokta. Binanın dış kenarı boyunca tıklamaya devam edin; bitirmek için çift tıklayın ya da \"Çokgeni Bitir\"e basın.", nok.Count);
                }
                picKaynak.Invalidate();
            };
            picKaynak.DoubleClick += (s, e) => { if (cbMod.SelectedIndex == 0 && !kapali && nok.Count > 3) { nok.RemoveAt(nok.Count - 1); Bitir(); } };
            picKaynak.MouseMove += (s, e) => { fare = e.Location; fareVar = true; if (!kapali && nok.Count > 0) picKaynak.Invalidate(); };
            picKaynak.MouseLeave += (s, e) => { fareVar = false; picKaynak.Invalidate(); };
            picKaynak.Paint += (s, e) => Boya(e.Graphics);

            TableLayoutPanel t = Izgara(2, 1);
            t.Controls.Add(Kart("Binanın dış kenarlarını tıklayarak çerçeve çizin", picKaynak, null), 0, 0);
            t.Controls.Add(Kart("Bina net, arka plan bulanık", picSonuc, null), 1, 0);
            Build(t);
            Info.Text = "Bina içeren bir resim yükleyin ve binanın kenarlarına tıklayarak çokgen çizin.";
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(800, out b, out ww, out hh);
            if (bm == null) return;
            src = b; w = ww; h = hh;
            SetImage(picKaynak, bm);
            Sifirla();
        }

        private void Sifirla() { nok.Clear(); kapali = false; SetImage(picSonuc, null); picKaynak.Invalidate(); }

        private void Bitir()
        {
            if (src == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            if (nok.Count < 3) { Info.Text = "Çokgen için en az 3 nokta gerekir."; return; }
            kapali = true;
            bool[] m = Hafta05_Odev03.Maske(nok.ToArray(), w, h);
            byte[] bl = Filtre.Mean(Filtre.Mean(src, w, h, Tek((int)nudK.Value)), w, h, Tek((int)nudK.Value));
            byte[] o = new byte[src.Length];
            for (int i = 0; i < m.Length; i++)
            {
                byte[] kay = m[i] ? src : bl;
                o[i * 4] = kay[i * 4]; o[i * 4 + 1] = kay[i * 4 + 1]; o[i * 4 + 2] = kay[i * 4 + 2]; o[i * 4 + 3] = 255;
            }
            SetImage(picSonuc, Filtre.Bmp(o, w, h));
            picKaynak.Invalidate();
            Info.Text = string.Format("Çokgenin içi net; dışı {0}x{0} Mean ile (2 geçiş) bulanıklaştırıldı. {1}", Tek((int)nudK.Value), cbMod.SelectedIndex == 1 ? "(Dikdörtgen seçim)" : "");
        }

        private void Boya(Graphics g)
        {
            if (picKaynak.Image == null || nok.Count == 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PointF[] p = new PointF[nok.Count];
            for (int i = 0; i < p.Length; i++) p[i] = Cizim.ToCtrl(picKaynak, picKaynak.Image, nok[i]);
            using (Pen pn = new Pen(Color.Red, 2f))
            {
                if (p.Length >= 2) g.DrawLines(pn, p);
                if (kapali && p.Length >= 3) g.DrawLine(pn, p[p.Length - 1], p[0]);
            }
            if (!kapali && fareVar && p.Length >= 1)
                using (Pen pn = new Pen(Color.FromArgb(140, 255, 0, 0), 1.5f) { DashStyle = DashStyle.Dash })
                    g.DrawLine(pn, p[p.Length - 1], fare);
            foreach (PointF q in p) { g.FillEllipse(Brushes.White, q.X - 4, q.Y - 4, 8, 8); g.DrawEllipse(Pens.Red, q.X - 4, q.Y - 4, 8, 8); }
        }
    }

    // ═════════════════════════ HAFTA 5 - ÖDEV 6 (BLUR ARACI: BOYUT, ŞEKİL, KENAR, YOĞUNLUK, ALGORİTMA) ═════════════════════════
    public class Hafta05_Odev06 : Hafta05Taban
    {
        private readonly PixelBox pic = new PixelBox();
        private readonly NumericUpDown nudBoyut, nudKenar, nudYog;
        private readonly ComboBox cbSekil, cbAlgo, cbMod;
        private byte[] cur, orijinal;
        private int w, h;
        private bool basili, uzerinde;
        private Point son = new Point(-9999, -9999), fare;

        public Hafta05_Odev06()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddButton("Orijinale Dön", (s, e) => { if (orijinal != null) { cur = (byte[])orijinal.Clone(); Goster(); } }, 150);
            AddLabel("Size:", 40);
            nudBoyut = AddNumeric(5, 400, 50, 60);
            AddLabel("Shape:", 50);
            cbSekil = AddCombo2(new[] { "Daire", "Kare" }, 0, 80);
            AddLabel("Edge:", 45);
            nudKenar = AddNumeric(0, 100, 100, 55);
            AddLabel("Intensity:", 65);
            nudYog = AddNumeric(1, 100, 50, 55);
            AddLabel("Algoritma:", 75);
            cbAlgo = AddCombo2(new[] { "Mean", "Median", "Gauss" }, 0, 90);
            AddLabel("Mod:", 40);
            cbMod = AddCombo2(new[] { "Fareyi takip et", "Basılı tutarak" }, 0, 140);

            pic.Cursor = Cursors.Cross;
            pic.MouseDown += (s, e) => { if (cur == null || e.Button != MouseButtons.Left) return; basili = true; son = new Point(-9999, -9999); Boya(e.Location); };
            pic.MouseMove += (s, e) => { fare = e.Location; uzerinde = true; if (cur != null && (basili || cbMod.SelectedIndex == 0)) Boya(e.Location); pic.Invalidate(); };
            pic.MouseUp += (s, e) => basili = false;
            pic.MouseLeave += (s, e) => { uzerinde = false; pic.Invalidate(); };
            pic.Paint += (s, e) => Imlec(e.Graphics);

            Build(Kart("Fareyi gezdirin: fırçanın altındaki bölge bulanıklaşır (fırça sınırı kesikli çizgiyle görünür)", pic, null));
            Info.Text = "Resim yükleyin ve fareyi gezdirin (Mod: \"Fareyi takip et\" basmadan, \"Basılı tutarak\" tuş basılıyken bulanıklaştırır). Size: fırça boyutu (px), Edge: kenara doğru solma %, Intensity: yoğunluk (matris boyutu).";
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(700, out b, out ww, out hh);
            if (bm == null) return;
            bm.Dispose();
            orijinal = b; cur = (byte[])b.Clone(); w = ww; h = hh;
            Goster();
        }

        private void Goster() { SetImage(pic, Filtre.Bmp(cur, w, h)); }

        private int Matris { get { return 3 + 2 * (int)Math.Round((double)nudYog.Value / 100.0 * 6); } }   // 3..15 (7x7, 3x3'ten daha yoğun)

        private float Olcek { get { return pic.Image == null ? 1f : Math.Min((float)pic.ClientSize.Width / w, (float)pic.ClientSize.Height / h); } }

        private void Imlec(Graphics g)
        {
            if (!uzerinde || pic.Image == null) return;
            float r = (float)nudBoyut.Value / 2f * Olcek;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Color.FromArgb(220, 255, 255, 255), 3f)) using (Pen q = new Pen(Color.Black, 1f) { DashStyle = DashStyle.Dash })
            {
                if (cbSekil.SelectedIndex == 0) { g.DrawEllipse(p, fare.X - r, fare.Y - r, 2 * r, 2 * r); g.DrawEllipse(q, fare.X - r, fare.Y - r, 2 * r, 2 * r); }
                else { g.DrawRectangle(p, fare.X - r, fare.Y - r, 2 * r, 2 * r); g.DrawRectangle(q, fare.X - r, fare.Y - r, 2 * r, 2 * r); }
            }
        }

        private void Boya(Point m)
        {
            int ix, iy;
            if (!pic.TryGetImagePoint(m, out ix, out iy)) return;
            int R = (int)nudBoyut.Value / 2;
            if (Math.Abs(ix - son.X) < Math.Max(2, R / 4) && Math.Abs(iy - son.Y) < Math.Max(2, R / 4)) return;   // çok sık uygulama yok
            son = new Point(ix, iy);

            int k = Matris, mg = k / 2;
            int x0 = Math.Max(0, ix - R), y0 = Math.Max(0, iy - R), x1 = Math.Min(w - 1, ix + R), y1 = Math.Min(h - 1, iy + R);
            int ex0 = Math.Max(0, x0 - mg), ey0 = Math.Max(0, y0 - mg), ex1 = Math.Min(w - 1, x1 + mg), ey1 = Math.Min(h - 1, y1 + mg);
            int sw = ex1 - ex0 + 1, sh = ey1 - ey0 + 1;
            byte[] alt = new byte[sw * sh * 4];
            for (int y = 0; y < sh; y++) Array.Copy(cur, ((ey0 + y) * w + ex0) * 4, alt, y * sw * 4, sw * 4);
            byte[] bl = Filtre.Uygula(cbAlgo.SelectedIndex, alt, sw, sh, k);

            double kenar = (double)nudKenar.Value / 100.0, ic = R * (1 - kenar);
            bool daire = cbSekil.SelectedIndex == 0;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    double dx = x - ix, dy = y - iy;
                    double d = daire ? Math.Sqrt(dx * dx + dy * dy) : Math.Max(Math.Abs(dx), Math.Abs(dy));
                    if (d > R) continue;
                    double a = d <= ic ? 1.0 : 1.0 - (d - ic) / Math.Max(1e-6, R - ic);     // merkezden kenara doğru yavaş yavaş azalan etki
                    int di = (y * w + x) * 4, bi = ((y - ey0) * sw + (x - ex0)) * 4;
                    for (int c = 0; c < 3; c++) cur[di + c] = (byte)Math.Round(cur[di + c] * (1 - a) + bl[bi + c] * a);
                }
            Goster();
            Info.Text = string.Format("Fırça ({0},{1}): {2}, çap {3}px, edge %{4}, intensity {5} → {6}x{6} {7}", ix, iy, daire ? "daire" : "kare", R * 2, nudKenar.Value, nudYog.Value, k, cbAlgo.SelectedItem);
        }
    }

    // ═════════════════════════ HAFTA 5 - ÖDEV 7 (EN ÇOK TEKRAR EDEN RENK / MODE FİLTRESİ) ═════════════════════════
    public class Hafta05_Odev07 : Hafta05Taban
    {
        private readonly PixelBox picSheet = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly ComboBox cbGurultu, cbK;
        private readonly NumericUpDown nudMiktar;
        private byte[] temiz; private int w, h;

        public Hafta05_Odev07()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Gürültü:", 65);
            cbGurultu = AddCombo2(new[] { "Tuz-biber", "Gauss gürültüsü", "Yok" }, 0, 140);
            AddLabel("Miktar:", 55);
            nudMiktar = AddNumeric(1, 60, 10, 60);
            AddLabel("Matris:", 55);
            cbK = AddCombo2(new[] { "3x3", "5x5", "7x7", "9x9" }, 1, 75);
            AddButton("Karşılaştır", (s, e) => Calistir(), 120);
            AddButton("5x5 Sayısal Örnek", (s, e) => metin.Text = Ornek(), 170);
            AddButton("Tüm Boyutlar (3-9) Performans", (s, e) => TumBoyutlar(), 260);

            metin.Text = Aciklama();
            TableLayoutPanel t = Izgara(2, 1);
            t.ColumnStyles[0].Width = 62; t.ColumnStyles[1].Width = 38;
            t.Controls.Add(Kart("Gürültülü | Mode (kendi) | Mean | Median", picSheet, null), 0, 0);
            t.Controls.Add(Kart("Ölçüm ve yorum", metin, null), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin, gürültü ve matris boyutunu seçip \"Karşılaştır\"a basın. Matris boyutu dışarıdan seçilir (3x3, 5x5, 7x7, 9x9).";
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(350, out b, out ww, out hh);
            if (bm == null) return;
            bm.Dispose();
            temiz = b; w = ww; h = hh;
            Info.Text = string.Format("Resim {0} x {1}.", w, h);
        }

        private void Calistir()
        {
            if (temiz == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            Cursor.Current = Cursors.WaitCursor;
            int k = 3 + 2 * cbK.SelectedIndex, g = cbGurultu.SelectedIndex;
            byte[] gur = g == 0 ? Filtre.TuzBiber(temiz, w, h, (double)nudMiktar.Value, Rnd)
                       : g == 1 ? Filtre.GaussGurultu(temiz, w, h, (double)nudMiktar.Value, Rnd) : temiz;
            string[] ad = { "MODE (en çok tekrar eden renk)", "Mean (Ortalama)", "Median (Orta Değer)" };
            byte[][] r = new byte[3][]; double[] ms = new double[3];
            for (int i = 0; i < 3; i++)
            {
                Stopwatch sw = Stopwatch.StartNew();
                r[i] = i == 0 ? Filtre.Mode(gur, w, h, k) : (i == 1 ? Filtre.Mean(gur, w, h, k) : Filtre.Median(gur, w, h, k));
                sw.Stop(); ms[i] = sw.Elapsed.TotalMilliseconds;
            }
            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            Bitmap b0 = Filtre.Bmp(gur, w, h); gecici.Add(b0);
            items.Add(new KeyValuePair<string, Bitmap>(g == 2 ? "Orijinal" : "Gürültülü", b0));
            string[] kisa = { "Mode (kendi)", "Mean", "Median" };
            for (int i = 0; i < 3; i++) { Bitmap b = Filtre.Bmp(r[i], w, h); gecici.Add(b); items.Add(new KeyValuePair<string, Bitmap>(kisa[i] + " " + k + "x" + k, b)); }
            Bitmap sheet = ImageTools.MakeSheet(items, 2, 340);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);

            double e0 = Filtre.KenarEnerjisi(temiz, w, h);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("PERFORMANS ({0} x {1}, {2}x{2} matris)", w, h, k));
            if (g != 2) sb.AppendLine(string.Format("Gürültülü resmin PSNR'si: {0:0.0} dB", Filtre.Psnr(temiz, gur)));
            sb.AppendLine();
            sb.AppendLine(string.Format("{0,-34}{1,10}{2,10}{3,10}", "Algoritma", "ms", "PSNR", "Ayrıntı%"));
            int en = 0;
            for (int i = 0; i < 3; i++)
            {
                double p = Filtre.Psnr(temiz, r[i]);
                if (p > Filtre.Psnr(temiz, r[en])) en = i;
                sb.AppendLine(string.Format("{0,-34}{1,10:0.0}{2,10:0.0}{3,10:0}", ad[i], ms[i], p, 100.0 * Filtre.KenarEnerjisi(r[i], w, h) / Math.Max(1, e0)));
            }
            sb.AppendLine("\n>> Temiz resme en yakın: " + ad[en]);
            sb.AppendLine();
            sb.Append(Aciklama());
            metin.Text = sb.ToString();
            Cursor.Current = Cursors.Default;
            Info.Text = "Karşılaştırma tamam. En yüksek PSNR: " + ad[en];
        }

        // Slayt: "3x3, 5x5, 7x7, 9x9 olmak üzere çeşitli büyüklükte matrislerle performansını ölçün"
        private void TumBoyutlar()
        {
            if (temiz == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            Cursor.Current = Cursors.WaitCursor;
            int g = cbGurultu.SelectedIndex;
            byte[] gur = g == 0 ? Filtre.TuzBiber(temiz, w, h, (double)nudMiktar.Value, Rnd)
                       : g == 1 ? Filtre.GaussGurultu(temiz, w, h, (double)nudMiktar.Value, Rnd) : temiz;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("PERFORMANS TABLOSU ({0} x {1} piksel, süreler ms, PSNR dB; temiz resme yakınlık)\n", w, h));
            sb.AppendLine(string.Format("{0,-8}{1,10}{2,9}{3,10}{4,9}{5,10}{6,9}", "Matris", "Mode ms", "PSNR", "Mean ms", "PSNR", "Median ms", "PSNR"));
            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            foreach (int k in new[] { 3, 5, 7, 9 })
            {
                double[] ms = new double[3], ps = new double[3];
                for (int i = 0; i < 3; i++)
                {
                    Stopwatch sw = Stopwatch.StartNew();
                    byte[] r = i == 0 ? Filtre.Mode(gur, w, h, k) : (i == 1 ? Filtre.Mean(gur, w, h, k) : Filtre.Median(gur, w, h, k));
                    sw.Stop(); ms[i] = sw.Elapsed.TotalMilliseconds; ps[i] = Filtre.Psnr(temiz, r);
                    if (i == 0) { Bitmap b = Filtre.Bmp(r, w, h); gecici.Add(b); items.Add(new KeyValuePair<string, Bitmap>("Mode " + k + "x" + k, b)); }
                }
                sb.AppendLine(string.Format("{0,-8}{1,10:0.0}{2,9:0.0}{3,10:0.0}{4,9:0.0}{5,10:0.0}{6,9:0.0}", k + "x" + k, ms[0], ps[0], ms[1], ps[1], ms[2], ps[2]));
            }
            Bitmap sheet = ImageTools.MakeSheet(items, 2, 340);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);
            sb.AppendLine("\nMatris büyüdükçe her üç yöntemin süresi artar; Mode ve Median pencere içindeki her pikseli saydığı/sıraladığı için Mean'den yavaştır. Kendi Mode filtremizin sonuçları (3x3, 5x5, 7x7, 9x9) soldaki tabloda.\n");
            sb.Append(Aciklama());
            metin.Text = sb.ToString();
            Cursor.Current = Cursors.Default;
            Info.Text = "Tüm matris boyutları için performans ölçüldü (Mode, Mean, Median).";
        }

        private static string Ornek()
        {
            int[] v = { 1, 1, 1, 2, 2, 3, 3, 3, 3, 3, 3, 3, 3, 3, 4, 7, 7, 8, 8, 8, 8, 9, 9, 9, 9 };
            int[] s = (int[])v.Clone(); Array.Sort(s);
            double ort = 0; foreach (int x in v) ort += x; ort /= v.Length;
            int[] sayi = new int[10]; foreach (int x in v) sayi[x]++;
            int mod = 0; for (int i = 1; i < 10; i++) if (sayi[i] > sayi[mod]) mod = i;
            StringBuilder sb = new StringBuilder("5x5 SAYISAL ÖRNEK (slayttaki gibi)\n\nPencere (sıralanmış hâli):\n  ");
            foreach (int x in s) sb.Append(x + " ");
            sb.AppendLine("\n\nSayım (değer: kaç kez):");
            for (int i = 1; i < 10; i++) if (sayi[i] > 0) sb.AppendLine(string.Format("  {0}: {1} kez", i, sayi[i]));
            sb.AppendLine(string.Format("\nMODE   = {0}  (en çok tekrar eden, {1} kez)  → merkez piksele {0} atanır", mod, sayi[mod]));
            sb.AppendLine(string.Format("MEDIAN = {0}  (13. sıradaki değer)", s[12]));
            sb.AppendLine(string.Format("MEAN   = {0:0.00}  (aykırı 7, 8, 9'lar ortalamayı yukarı çeker)", ort));
            sb.AppendLine("\nRenkli resimde 3 kanal olduğundan pikseller önce GRİ değere (0,299R + 0,587G + 0,114B) çevrilip sayılır; en çok tekrar eden gri değere sahip pikselin R, G, B renkleri merkeze yazılır (rastgele bir renk karışımı oluşmaz). Eşitlik olursa merkez pikselin gri değerine en yakın olan seçilir.");
            return sb.ToString();
        }

        private static string Aciklama()
        {
            return
"MODE (EN ÇOK TEKRAR EDEN RENK) FİLTRESİ\n\n" +
"Medyana benzer: pencere (3x3, 5x5, 7x7 ya da 9x9, dışarıdan seçilir) içindeki pikseller taranır; gri değeri en sık geçen piksel bulunur ve rengi merkeze atanır. Hiç yeni renk üretilmez (Mean'de olduğu gibi renk karışmaz).\n\n" +
"NE ZAMAN İYİ? Düz renkli bölgelerin olduğu resimlerde (çizgi film, logo, afiş, tabela) kenarları çok iyi korur, rastgele noktaları (tuz-biber) temizler, bölgeleri sadeleştirir (posterize görünüm). Pencerede gürültülü piksel azınlıkta olduğu sürece doğru rengi seçer.\n" +
"NE ZAMAN KÖTÜ? Doğal fotoğraflarda renkler yumuşak geçişlidir, pencerede aynı gri değerden çok az piksel bulunur; seçim neredeyse rastgele olur ve sonuç kirli/grenli çıkar. Gauss türü gürültüde (her piksel biraz farklı) Mean/Gauss daha mantıklıdır. Pencere büyüdükçe şekiller yağlı boya gibi sadeleşir.\n" +
"HIZ: Her piksel için pencere sayılır (O(k²)), Median'dan hızlı ya da benzer, Mean'den yavaştır.\n\n" +
"Sonuç: Kendi Mode filtremiz, bol düz bölgeli resimlerde ve tuz-biber gürültüsünde Median'a yakın / bazen daha iyi sonuç verir; doğal fotoğraflarda Median ve Gauss daha mantıklıdır.";
        }
    }

    // ═════════════════════════ HAFTA 5 - ÖDEV 8 (PİRAMİT ŞEKLİNDE ÇEKİRDEK) ═════════════════════════
    public class Hafta05_Odev08 : Hafta05Taban
    {
        private readonly PixelBox picSheet = new PixelBox(), picCek = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudK;
        private byte[] src; private int w, h;

        public Hafta05_Odev08()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Matris (tek):", 90);
            nudK = AddNumeric(3, 15, 7, 55);
            AddButton("Piramit ile Bulanıklaştır", (s, e) => Calistir(), 220);

            metin.Text = Aciklama();
            TableLayoutPanel t = Izgara(2, 2, 62f, 38f);
            t.ColumnStyles[0].Width = 62; t.ColumnStyles[1].Width = 38;
            t.Controls.Add(Kart("Orijinal | Piramit | Gauss (tepe) | Mean", picSheet, null), 0, 0);
            t.Controls.Add(Kart("Çekirdekler: Piramit (sol), Gauss (sağ)", picCek, null), 1, 0);
            Panel mk = Kart("Çekirdek matrisi ve yorum", metin, null);
            t.Controls.Add(mk, 0, 1);
            t.SetColumnSpan(mk, 2);
            Build(t);
            Info.Text = "Resim yükleyin, matris boyutunu seçin (tek sayı) ve piramit çekirdekle bulanıklaştırın.";
            Cekirdekler();
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(350, out b, out ww, out hh);
            if (bm == null) return;
            bm.Dispose();
            src = b; w = ww; h = hh;
            Info.Text = string.Format("Resim {0} x {1}.", w, h);
        }

        /// <summary>Piramit: dıştan içe halkalar 1, 3, 5, 7... (lineer artış); toplam 1'e normalize edilir.</summary>
        private static double[,] Piramit(int k, out int toplam)
        {
            double[,] K = new double[k, k]; toplam = 0;
            for (int j = 0; j < k; j++)
                for (int i = 0; i < k; i++)
                {
                    int halka = Math.Min(Math.Min(i, j), Math.Min(k - 1 - i, k - 1 - j));
                    K[j, i] = 1 + 2 * halka;
                    toplam += 1 + 2 * halka;
                }
            return K;
        }

        private void Cekirdekler()
        {
            int k = Tek((int)nudK.Value), top;
            double[,] P = Piramit(k, out top);
            double[] g1 = Filtre.Gauss1D(k, Filtre.GaussSigma(k));
            double[,] G = new double[k, k];
            for (int j = 0; j < k; j++) for (int i = 0; i < k; i++) G[j, i] = g1[j] * g1[i];

            // Isı haritası: koyu = küçük, açık = büyük ağırlık
            int cell = 28;
            Bitmap bmp = new Bitmap(2 * k * cell + 20, k * cell);
            using (Graphics gr = Graphics.FromImage(bmp))
            using (Font f = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            {
                gr.Clear(Color.White);
                double pm = 1 + 2 * (k / 2), gm = G[k / 2, k / 2];
                for (int j = 0; j < k; j++)
                    for (int i = 0; i < k; i++)
                    {
                        int vp = (int)(255 - 215 * P[j, i] / pm), vg = (int)(255 - 215 * G[j, i] / gm);
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(vp, vp, 255))) gr.FillRectangle(b, i * cell, j * cell, cell - 1, cell - 1);
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(255, vg, vg))) gr.FillRectangle(b, k * cell + 20 + i * cell, j * cell, cell - 1, cell - 1);
                        gr.DrawString(((int)P[j, i]).ToString(), f, Brushes.Black, i * cell + 3, j * cell + 7);
                        gr.DrawString(((int)Math.Round(G[j, i] * 1000)).ToString(), f, Brushes.Black, k * cell + 20 + i * cell + 1, j * cell + 7);
                    }
            }
            SetImage(picCek, bmp);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("PİRAMİT ÇEKİRDEK {0}x{0}  (toplam = {1}, her değer toplama bölünür)", k, top));
            for (int j = 0; j < k; j++)
            {
                for (int i = 0; i < k; i++) sb.AppendFormat("{0,4}", (int)P[j, i]);
                sb.AppendLine();
            }
            sb.AppendLine(string.Format("\nMerkez ağırlık: piramit {0:0.0000}  |  Gauss {1:0.0000}  |  Mean {2:0.0000}", (1 + 2 * (k / 2)) / (double)top, G[k / 2, k / 2], 1.0 / (k * k)));
            sb.AppendLine(string.Format("Köşe ağırlık : piramit {0:0.0000}  |  Gauss {1:0.0000}  |  Mean {2:0.0000}", 1.0 / top, G[0, 0], 1.0 / (k * k)));
            sb.AppendLine();
            sb.Append(Aciklama());
            metin.Text = sb.ToString();
        }

        private void Calistir()
        {
            if (src == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            int k = Tek((int)nudK.Value), top;
            double[,] P = Piramit(k, out top);
            for (int j = 0; j < k; j++) for (int i = 0; i < k; i++) P[j, i] /= top;
            byte[] rp = Filtre.Konv2D(src, w, h, P), rg = Filtre.Gauss(src, w, h, k, -1), rm = Filtre.Mean(src, w, h, k);

            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            byte[][] arr = { src, rp, rg, rm };
            string[] ad = { "Orijinal", "Piramit " + k + "x" + k, "Gauss (tepe) " + k + "x" + k, "Mean " + k + "x" + k };
            for (int i = 0; i < 4; i++) { Bitmap b = Filtre.Bmp(arr[i], w, h); gecici.Add(b); items.Add(new KeyValuePair<string, Bitmap>(ad[i], b)); }
            Bitmap sheet = SheetDuzen.Fit(items, 340, picSheet);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);
            Cekirdekler();
            double e0 = Filtre.KenarEnerjisi(src, w, h);
            Info.Text = string.Format("Ayrıntı korunumu → Piramit %{0:0}, Gauss %{1:0}, Mean %{2:0}  (düşük = daha bulanık).",
                100 * Filtre.KenarEnerjisi(rp, w, h) / e0, 100 * Filtre.KenarEnerjisi(rg, w, h) / e0, 100 * Filtre.KenarEnerjisi(rm, w, h) / e0);
        }

        private static string Aciklama()
        {
            return
"PİRAMİT ŞEKLİNDE ÇEKİRDEK\n" +
"Gauss çekirdeğinde ağırlıklar bir TEPE (çan) biçiminde, üstel olarak azalır: exp(-r²/2σ²). Burada ise mısır piramidi gibi İÇ İÇE KARE HALKALAR vardır ve her halkanın tüm hücreleri aynı sayıyı alır. Sayılar dıştan içe LİNEER artar: en dış halka 1, sonraki 3, sonraki 5, ortadaki 7 (7x7 için).\n" +
"  halka(i, j) = min(i, j, k-1-i, k-1-j)      ağırlık = 1 + 2·halka      (sonra toplama bölünür)\n\n" +
"Karşılaştırma: Piramidin eğimi sabittir; Gauss'ta ise merkez yakınında dik, uçlarda yatay iner. Bu yüzden piramit uzak komşulara Gauss'tan daha fazla, merkeze daha az ağırlık verir → aynı boyutta Gauss'a göre biraz daha çok bulanıklaştırır, Mean'den ise merkeze daha duyarlı olduğu için daha az bulanıklaştırır. Kenarlarda halkaların kare olması nedeniyle çapraz yönlerde hafif \"karemsi\" bir iz bırakabilir (Gauss ise her yöne eşit/dairesel yumuşatır).\n" +
"Sonuç olarak Piramit = Mean ile Gauss arasında bir sonuç verir; yapısı basit olduğu için tamsayı ağırlıklarla hızlı uygulanabilir.";
        }
    }

    // ═════════════════════════ HAFTA 5 - ARAŞTIRMA (ESKİ PİKSELLER mi, DEĞİŞMİŞ PİKSELLER mi?) ═════════════════════════
    public class Hafta05_Arastirma01 : Hafta05Taban
    {
        private readonly PixelBox picSheet = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly ComboBox cbAlgo, cbK;
        private byte[] src; private int w, h;

        public Hafta05_Arastirma01()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddButton("Test Resmi Oluştur", (s, e) => Test(), 170);
            AddLabel("Algoritma:", 75);
            cbAlgo = AddCombo2(new[] { "Mean", "Median", "Gauss" }, 0, 100);
            AddLabel("Matris:", 55);
            cbK = AddCombo2(new[] { "3x3", "5x5", "7x7", "9x9" }, 1, 75);
            AddButton("Karşılaştır", (s, e) => Calistir(), 120);

            metin.Text = Aciklama();
            TableLayoutPanel t = Izgara(2, 1);
            t.ColumnStyles[0].Width = 62; t.ColumnStyles[1].Width = 38;
            t.Controls.Add(Kart("Orijinal | Normal (eski pikseller) | Yerinde (yeni pikseller) | Yerinde ters yön | Fark", picSheet, null), 0, 0);
            t.Controls.Add(Kart("Deney sonuçları ve yorum", metin, null), 1, 0);
            Build(t);
            Info.Text = "Bir resim ya da \"Test Resmi\" ile deneyin: aynı filtre iki şekilde uygulanır (eski piksellere bakarak / değişmiş piksellere bakarak).";
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(300, out b, out ww, out hh);
            if (bm == null) return;
            bm.Dispose();
            src = b; w = ww; h = hh;
            Info.Text = string.Format("Resim {0} x {1}.", w, h);
        }

        // Siyah zemin üzerinde beyaz kare ve tek bir parlak nokta: izin yönünü gözle görmek için
        private void Test()
        {
            w = 120; h = 120;
            src = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    bool kare = x >= 25 && x < 65 && y >= 25 && y < 65, nokta = x >= 90 && x < 93 && y >= 85 && y < 88;
                    byte v = (byte)((kare || nokta) ? 255 : 0);
                    src[i] = src[i + 1] = src[i + 2] = v; src[i + 3] = 255;
                }
            Info.Text = "Test resmi hazır (beyaz kare + tek nokta). \"Karşılaştır\"a basın.";
        }

        /// <summary>
        /// YERİNDE (in-place) uygulama: sonuç, aynı dizinin üzerine yazılır. Soldan sağa, yukarıdan aşağıya ilerlerken
        /// pencerenin daha önce işlenmiş (sol ve üst) yarısı YENİ değerleri, henüz işlenmemiş yarısı ESKİ değerleri taşır.
        /// </summary>
        private static byte[] Yerinde(int algo, byte[] orj, int w, int h, int k, bool ters)
        {
            byte[] cur = (byte[])orj.Clone();
            int r = k / 2, n = k * k;
            double[] g1 = Filtre.Gauss1D(k, Filtre.GaussSigma(k));
            byte[] v = new byte[n];
            for (int yi = 0; yi < h; yi++)
            {
                int y = ters ? h - 1 - yi : yi;
                for (int xi = 0; xi < w; xi++)
                {
                    int x = ters ? w - 1 - xi : xi;
                    int p = (y * w + x) * 4;
                    for (int c = 0; c < 3; c++)
                    {
                        double a = 0; int m = 0;
                        for (int j = -r; j <= r; j++)
                        {
                            int yy = Math.Max(0, Math.Min(h - 1, y + j));
                            for (int i = -r; i <= r; i++)
                            {
                                int xx = Math.Max(0, Math.Min(w - 1, x + i));
                                byte val = cur[(yy * w + xx) * 4 + c];
                                if (algo == 0) a += val;
                                else if (algo == 1) v[m++] = val;
                                else a += g1[j + r] * g1[i + r] * val;
                            }
                        }
                        if (algo == 0) cur[p + c] = (byte)Math.Round(a / n);
                        else if (algo == 1) { Array.Sort(v); cur[p + c] = v[n / 2]; }
                        else cur[p + c] = (byte)Math.Max(0, Math.Min(255, Math.Round(a)));
                    }
                }
            }
            return cur;
        }

        private static double OrtFark(byte[] a, byte[] b)
        {
            double t = 0; int n = 0;
            for (int i = 0; i < a.Length; i += 4) for (int c = 0; c < 3; c++) { t += Math.Abs(a[i + c] - b[i + c]); n++; }
            return t / Math.Max(1, n);
        }

        private void Calistir()
        {
            if (src == null) { MessageBox.Show("Önce bir resim yükleyin ya da \"Test Resmi Oluştur\"a basın."); return; }
            Cursor.Current = Cursors.WaitCursor;
            int a = cbAlgo.SelectedIndex, k = 3 + 2 * cbK.SelectedIndex;
            byte[] normal = Filtre.Uygula(a, src, w, h, k);
            byte[] yer = Yerinde(a, src, w, h, k, false);
            byte[] ters = Yerinde(a, src, w, h, k, true);
            byte[] fark = new byte[src.Length];
            for (int i = 0; i < fark.Length; i += 4)
            {
                for (int c = 0; c < 3; c++) fark[i + c] = (byte)Math.Min(255, Math.Abs(normal[i + c] - yer[i + c]) * 4);
                fark[i + 3] = 255;
            }

            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            byte[][] arr = { src, normal, yer, ters, fark };
            string[] ad = { "Orijinal", "NORMAL (eski pikseller)", "YERİNDE (yeni pikseller)", "Yerinde, ters yön (sağ alttan)", "Fark |normal - yerinde| x4" };
            for (int i = 0; i < 5; i++) { Bitmap b = Filtre.Bmp(arr[i], w, h); gecici.Add(b); items.Add(new KeyValuePair<string, Bitmap>(ad[i], b)); }
            Bitmap sheet = ImageTools.MakeSheet(items, 3, 300);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);

            double e0 = Math.Max(1, Filtre.KenarEnerjisi(src, w, h));
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("DENEY: {0} {1}x{1}, {2} x {3} piksel\n", Filtre.Adlar[a], k, w, h));
            sb.AppendLine(string.Format("{0,-34}{1,14}", "", "Ayrıntı korunumu"));
            sb.AppendLine(string.Format("{0,-34}{1,13:0}%", "Normal (eski pikseller)", 100 * Filtre.KenarEnerjisi(normal, w, h) / e0));
            sb.AppendLine(string.Format("{0,-34}{1,13:0}%", "Yerinde (sol üstten başlar)", 100 * Filtre.KenarEnerjisi(yer, w, h) / e0));
            sb.AppendLine(string.Format("{0,-34}{1,13:0}%", "Yerinde (sağ alttan başlar)", 100 * Filtre.KenarEnerjisi(ters, w, h) / e0));
            sb.AppendLine(string.Format("\nOrtalama |normal - yerinde| farkı        : {0:0.00} gri seviye", OrtFark(normal, yer)));
            sb.AppendLine(string.Format("Ortalama |yerinde - ters yönde yerinde|: {0:0.00} gri seviye", OrtFark(yer, ters)));
            sb.AppendLine("(İkinci değer 0 olmuyorsa sonuç TARAMA YÖNÜNE bağlıdır.)\n");
            sb.Append(Aciklama());
            metin.Text = sb.ToString();
            Cursor.Current = Cursors.Default;
            Info.Text = string.Format("Normal ve yerinde uygulama farklı: ortalama fark {0:0.00} gri seviye; tarama yönüne bağımlılık {1:0.00}.", OrtFark(normal, yer), OrtFark(yer, ters));
        }

        private static string Aciklama()
        {
            return
"ARAŞTIRMA: Çekirdek matris resim üzerinde ilerlerken her seferinde ESKİ resmin piksellerine bakılırsa ne olur, RENGİ DEĞİŞMİŞ piksellere bakılırsa ne olur?\n\n" +
"1) NORMAL (ESKİ PİKSELLER): Sonuç ayrı bir diziye yazılır; her piksel yalnızca orijinal komşularına bakar. Doğru evrişim budur. Her pikselin sonucu diğerlerinden bağımsızdır, tarama sırası önemli değildir, işlemler paralel yapılabilir; sonuç simetriktir.\n" +
"2) YERİNDE (DEĞİŞMİŞ PİKSELLER): Sonuç aynı diziye yazılır. Soldan sağa, yukarıdan aşağıya ilerlerken pencerenin sol ve üst yarısı artık zaten bulanıklaşmış (yeni) değerleri, sağ ve alt yarısı henüz işlenmemiş (eski) değerleri taşır.\n\n" +
"GÖZLEMLER (deneyle)\n" +
"• Bulanıklık daha ŞİDDETLİ olur: Değişmiş pikseller zaten ortalanmış olduğundan, ortalama üzerine ortalama alınmış olur (filtre kendi çıktısını yeniden kullanan özyinelemeli/recursive filtreye dönüşür, etkili pencere büyür). Aynı matris boyutunda normalden daha fazla yumuşama görülür; ayrıntı korunumu düşer.\n" +
"• Etki TARAMA YÖNÜNDE yayılır: Test resmindeki beyaz kare ve nokta sağa ve aşağıya doğru uzar/iz bırakır (kuyruk oluşur), sol üst taraf ise daha keskin kalır. Resim bir yöne doğru \"akmış\" ya da kaymış gibi görünür.\n" +
"• Sonuç TARAMA SIRASINA BAĞLIDIR: Sağ alttan başlayarak taranırsa iz bu sefer sola/yukarıya doğru olur. Yani sonuç tek değildir; simetrik değildir.\n" +
"• Median'da etki farklıdır: Önceden temizlenmiş komşular yeni medyanlara girdiği için gürültü bazen daha iyi temizlenir, ama yanlış seçilen bir değer ileriki piksellere de yayılabilir (hata yayılır) ve kenarlarda çizgiler/çıkıntılar oluşabilir.\n" +
"• Paralel çalışmaz: Her piksel bir öncekinin sonucuna bağlı olduğu için sıralı yapılmak zorundadır.\n\n" +
"SONUÇ: Görüntü yumuşatmada çekirdek ESKİ (orijinal) piksellere uygulanmalıdır; bu, tarama yönünden bağımsız, simetrik ve öngörülebilir sonuç verir. Değişmiş piksellere bakmak istenerek (daha güçlü bulanıklık için) yapılabilir ama resim yön bağımlı bozulur; bunun yerine matris boyutu ya da filtre tekrar sayısı artırılmalıdır.";
        }
    }
}
