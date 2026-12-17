#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ NETLEŞTİRME (SHARPENING) ALGORİTMALARI ═════════════════════════
    public static class Netles
    {
        public static readonly string[] Adlar =
        {
            "Mean ile netleştirme (unsharp mask)", "Median ile netleştirme (unsharp mask)",
            "Gauss ile netleştirme (unsharp mask)", "Kenar bulma ile netleştirme (Laplace)"
        };
        public static readonly string[] Kisa = { "Mean", "Median", "Gauss", "Laplace" };

        /// <summary>
        /// Unsharp mask:  çıkış = orijinal + güç · (orijinal - bulanık)   (bulanık: Mean / Median / Gauss)
        /// Laplace:       çıkış = orijinal + güç · Laplace / 4,   Laplace = 8·merkez - 8 komşunun toplamı (kenar bulma)
        /// Sonuç 0-255 dışına taşabilir; bu yüzden float dizi döndürülür (normalizasyon sonra yapılır).
        /// </summary>
        public static float[] Float(byte[] s, int w, int h, int algo, int k, double guc)
        {
            float[] o = new float[w * h * 3];
            if (algo <= 2)
            {
                byte[] bl = Filtre.Uygula(algo, s, w, h, k);
                for (int i = 0; i < w * h; i++)
                    for (int c = 0; c < 3; c++)
                        o[i * 3 + c] = (float)(s[i * 4 + c] + guc * (s[i * 4 + c] - bl[i * 4 + c]));
            }
            else
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        for (int c = 0; c < 3; c++)
                        {
                            double top = 0;
                            for (int j = -1; j <= 1; j++)
                                for (int i = -1; i <= 1; i++)
                                {
                                    if (i == 0 && j == 0) continue;
                                    int xx = Math.Max(0, Math.Min(w - 1, x + i)), yy = Math.Max(0, Math.Min(h - 1, y + j));
                                    top += s[(yy * w + xx) * 4 + c];
                                }
                            double m = s[(y * w + x) * 4 + c], lap = 8 * m - top;
                            o[(y * w + x) * 3 + c] = (float)(m + guc * lap / 4.0);
                        }
            }
            return o;
        }

        /// <summary>
        /// Float sonucu bayta çevirir.
        /// normalize = false → 0-255 dışına taşanlar KIRPILIR (kesilir).
        /// normalize = true  → resmin en küçük ve en büyük değeri (mn, mx) bulunur ve [mn, mx] aralığı [0, 255]'e ÇEKİLİR:
        ///                      v' = 255 · (v - mn) / (mx - mn)
        /// </summary>
        public static byte[] Bayt(float[] f, int w, int h, bool normalize, out float mn, out float mx)
        {
            mn = float.MaxValue; mx = float.MinValue;
            for (int i = 0; i < f.Length; i++) { if (f[i] < mn) mn = f[i]; if (f[i] > mx) mx = f[i]; }
            byte[] o = new byte[w * h * 4];
            double c0, d0; bool don;
            Sinirlar(mn, mx, out c0, out d0, out don);
            double a = mn, b = mx, oran = don ? (d0 - c0) / Math.Max(1e-6, b - a) : 1;
            for (int i = 0; i < w * h; i++)
            {
                for (int c = 0; c < 3; c++)
                {
                    double v = f[i * 3 + c];
                    if (normalize && don) v = oran * (v - a) + c0;       // P_out = (d-c)/(b-a) · (P_in - a) + c
                    o[i * 4 + c] = (byte)Math.Max(0, Math.Min(255, Math.Round(v)));
                }
                o[i * 4 + 3] = 255;
            }
            return o;
        }

        /// <summary>
        /// Ders notlarındaki normalizasyon kuralı: resimdeki en küçük/en büyük değer a, b; çıkışta olması gereken sınırlar c, d.
        ///  • a ve b ikisi de 0-255 içindeyse normalizasyona GEREK YOK (c = a, d = b).
        ///  • Yalnızca alt sınır taşmışsa (a &lt; 0): c = 0, d = b.   • Yalnızca üst sınır taşmışsa (b &gt; 255): c = a, d = 255.
        ///  • İkisi de taşmışsa: c = 0, d = 255.     Sonra:  P_out = (d - c) / (b - a) · (P_in - a) + c
        /// Aşmayan taraf önceki değerinde kalır; böylece orijinalde hiç siyah/beyaz yokken çıkışta siyah/beyaz bölgeler türemez.
        /// </summary>
        public static void Sinirlar(float a, float b, out double c, out double d, out bool don)
        {
            bool alt = a < 0, ust = b > 255;
            c = alt ? 0 : a; d = ust ? 255 : b;
            don = (alt || ust) && b > a;
        }

        public static byte[] Uygula(byte[] s, int w, int h, int algo, int k, double guc, bool normalize)
        {
            float mn, mx;
            return Bayt(Float(s, w, h, algo, k, guc), w, h, normalize, out mn, out mx);
        }

        /// <summary>Netlik ölçüsü: gri resmin Laplace (4 komşu) varyansı. Büyük = daha net.</summary>
        public static double Netlik(byte[] s, int w, int h)
        {
            double top = 0, top2 = 0; int n = 0;
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    double l = 4 * G(s, y * w + x) - G(s, y * w + x - 1) - G(s, y * w + x + 1) - G(s, (y - 1) * w + x) - G(s, (y + 1) * w + x);
                    top += l; top2 += l * l; n++;
                }
            double m = top / Math.Max(1, n);
            return top2 / Math.Max(1, n) - m * m;
        }

        private static double G(byte[] s, int p) { return 0.299 * s[p * 4 + 2] + 0.587 * s[p * 4 + 1] + 0.114 * s[p * 4]; }

        public static void MinMax(byte[] s, out int mn, out int mx)
        {
            mn = 255; mx = 0;
            for (int i = 0; i < s.Length; i += 4) for (int c = 0; c < 3; c++) { if (s[i + c] < mn) mn = s[i + c]; if (s[i + c] > mx) mx = s[i + c]; }
        }
    }

    // ═════════════════════════ BASİT ÇİZGİ GRAFİK ═════════════════════════
    public static class Grafik
    {
        /// <summary>Yan yana iki grafik: her biri x (matris boyutu) - y (ölçü) çizgisi.</summary>
        public static Bitmap Ciz(int W, int H, string[] baslik, List<double> xs, List<double>[] ys)
        {
            Bitmap b = new Bitmap(W, H);
            using (Graphics g = Graphics.FromImage(b))
            using (Font f = new Font("Segoe UI", 9f)) using (Font fb = new Font("Segoe UI", 10f, FontStyle.Bold))
            {
                g.Clear(Color.White); g.SmoothingMode = SmoothingMode.AntiAlias;
                int n = ys.Length, pw = W / n;
                for (int p = 0; p < n; p++)
                {
                    Rectangle r = new Rectangle(p * pw + 52, 34, pw - 72, H - 76);
                    g.DrawString(baslik[p], fb, Brushes.Black, p * pw + 8, 6);
                    g.DrawRectangle(Pens.Gray, r);
                    if (xs.Count == 0) continue;
                    double mn = double.MaxValue, mx = double.MinValue;
                    foreach (double v in ys[p]) { mn = Math.Min(mn, v); mx = Math.Max(mx, v); }
                    if (mx - mn < 1e-9) { mx = mn + 1; }
                    double pad = (mx - mn) * 0.1; mn -= pad; mx += pad;
                    double x0 = xs[0], x1 = xs[xs.Count - 1]; if (x1 - x0 < 1e-9) x1 = x0 + 1;
                    List<PointF> pts = new List<PointF>();
                    for (int i = 0; i < xs.Count; i++)
                    {
                        float px = r.Left + (float)((xs[i] - x0) / (x1 - x0) * r.Width), py = r.Bottom - (float)((ys[p][i] - mn) / (mx - mn) * r.Height);
                        pts.Add(new PointF(px, py));
                        g.DrawString(((int)xs[i]).ToString(), f, Brushes.Gray, px - 8, r.Bottom + 3);
                    }
                    using (Pen pn = new Pen(p == 0 ? Color.FromArgb(79, 70, 229) : Color.FromArgb(220, 80, 40), 2.5f))
                        if (pts.Count > 1) g.DrawLines(pn, pts.ToArray());
                    for (int i = 0; i < pts.Count; i++)
                    {
                        g.FillEllipse(Brushes.White, pts[i].X - 4, pts[i].Y - 4, 8, 8);
                        g.DrawEllipse(Pens.Black, pts[i].X - 4, pts[i].Y - 4, 8, 8);
                    }
                    g.DrawString(mx.ToString("0.#"), f, Brushes.Gray, p * pw + 4, r.Top - 6);
                    g.DrawString(mn.ToString("0.#"), f, Brushes.Gray, p * pw + 4, r.Bottom - 12);
                    g.DrawString("matris boyutu →", f, Brushes.Gray, r.Left + r.Width / 2 - 40, r.Bottom + 18);
                }
            }
            return b;
        }
    }

    // ═════════════════════════ HAFTA 6 - ÖDEV 1 (MEAN DIŞINDA MEDIAN VE GAUSS İLE NETLEŞTİRME) ═════════════════════════
    public class Hafta06_Odev01 : Hafta05Taban
    {
        private readonly PixelBox picSheet = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly ComboBox cbK;
        private readonly NumericUpDown nudGuc;
        private readonly CheckBox chkNorm;
        private byte[] src; private int w, h;

        public Hafta06_Odev01()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Matris:", 55);
            cbK = AddCombo2(new[] { "3x3", "5x5", "7x7", "9x9" }, 1, 75);
            AddLabel("Güç (x0,1):", 85);
            nudGuc = AddNumeric(1, 100, 15, 55);
            chkNorm = AddCheck("Normalizasyon", 140);
            chkNorm.Checked = true;
            AddButton("Netleştir", (s, e) => Calistir(), 110);

            metin.Text = Aciklama();
            TableLayoutPanel t = Izgara(2, 1);
            t.ColumnStyles[0].Width = 64; t.ColumnStyles[1].Width = 36;
            t.Controls.Add(Kart("Orijinal | Mean | Median | Gauss ile netleştirme", picSheet, null), 0, 0);
            t.Controls.Add(Kart("Ölçüm ve yorum", metin, null), 1, 0);
            Build(t);
            Info.Text = "Bulanık bir resim yükleyin, matris boyutunu ve gücü seçip \"Netleştir\"e basın.";
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(400, out b, out ww, out hh);
            if (bm == null) return;
            bm.Dispose();
            src = b; w = ww; h = hh;
            Info.Text = string.Format("Resim {0} x {1}.", w, h);
        }

        private void Calistir()
        {
            if (src == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            Cursor.Current = Cursors.WaitCursor;
            int k = 3 + 2 * cbK.SelectedIndex; double guc = (double)nudGuc.Value / 10.0; bool nm = chkNorm.Checked;
            byte[][] r = new byte[4][]; double[] ms = new double[4]; float[] mn = new float[3], mx = new float[3];
            r[0] = src;
            for (int a = 0; a < 3; a++)
            {
                Stopwatch sw = Stopwatch.StartNew();
                float[] f = Netles.Float(src, w, h, a, k, guc);
                r[a + 1] = Netles.Bayt(f, w, h, nm, out mn[a], out mx[a]);
                sw.Stop(); ms[a] = sw.Elapsed.TotalMilliseconds;
            }
            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            string[] ad = { "Orijinal", "Mean ile netleştirme", "Median ile netleştirme", "Gauss ile netleştirme" };
            for (int i = 0; i < 4; i++) { Bitmap b = Filtre.Bmp(r[i], w, h); gecici.Add(b); items.Add(new KeyValuePair<string, Bitmap>(ad[i], b)); }
            Bitmap sheet = ImageTools.MakeSheet(items, 2, 380);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);

            double n0 = Netles.Netlik(src, w, h);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("ÖLÇÜM ({0}x{0} matris, güç {1:0.0}, normalizasyon {2})\n", k, guc, nm ? "AÇIK" : "kapalı"));
            sb.AppendLine(string.Format("{0,-12}{1,12}{2,10}{3,18}", "Yöntem", "Netlik", "Süre ms", "Ham değer aralığı"));
            sb.AppendLine(string.Format("{0,-12}{1,12:0.0}", "Orijinal", n0));
            for (int a = 0; a < 3; a++)
                sb.AppendLine(string.Format("{0,-12}{1,12:0.0}{2,10:0.0}{3,18}", Netles.Kisa[a], Netles.Netlik(r[a + 1], w, h), ms[a], string.Format("{0:0}..{1:0}", mn[a], mx[a])));
            sb.AppendLine("\n(Netlik = Laplace varyansı, büyük = daha net. Ham değer aralığı 0-255 dışına taşıyorsa normalizasyon/kırpma devreye girer.)\n");
            sb.Append(Aciklama());
            metin.Text = sb.ToString();
            Cursor.Current = Cursors.Default;
            Info.Text = "Üç yöntemle netleştirme tamam. Tabloda netlik, süre ve taşma aralığı var.";
        }

        private static string Aciklama()
        {
            return
"NETLEŞTİRME (UNSHARP MASK) MANTIĞI\n" +
"Resim bulanıklaştırılır; orijinalden bulanığı çıkarınca geriye YALNIZCA KENARLAR/İNCE AYRINTILAR kalır. Bu ayrıntı, güç katsayısıyla orijinale geri eklenir:\n" +
"      çıkış = orijinal + güç · (orijinal - bulanık)\n" +
"Burada \"bulanık\" resim hangi algoritmayla üretilirse netleştirme o adı alır:\n" +
"• MEAN: ödevde anlatılan klasik yöntem. Bulanık resim ortalamayla yapılır; kenarlarda hafif parlama (halo) olur.\n" +
"• MEDIAN: bulanık resim orta değerle yapılır. Median kenarları korur, bu yüzden ince çizgi ve gürültüye daha az tepki verir; netleştirme daha temiz olur, halo azalır. Aynı zamanda tuz-biber gürültüsünü büyütmez.\n" +
"• GAUSS: bulanık resim Gauss çekirdeğiyle yapılır; yumuşak ve doğal bir netleştirme verir. Genelde en dengeli ve en çok kullanılan yöntemdir.\n\n" +
"Taşma: Netleştirme sonrası değerler 0-255'in dışına çıkabilir (ör. -40 ya da 300). \"Normalizasyon\" kutusu açıkken Ödev 3'teki kural uygulanır (P_out = (d-c)/(b-a)·(P_in-a)+c; sınır aşılmadıysa hiçbir şey yapılmaz), kapalıyken taşan değerler kırpılır.";
        }
    }

    // ═════════════════════════ HAFTA 6 - ÖDEV 2 (MATRİS BOYUTUNUN NETLİĞE ETKİSİ) ═════════════════════════
    public class Hafta06_Odev02 : Hafta05Taban
    {
        private readonly PixelBox picSheet = new PixelBox(), picGrafik = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly ComboBox cbAlgo;
        private readonly NumericUpDown nudGuc, nudBlur;
        private readonly CheckBox chkNorm;
        private byte[] net, bulanik; private int w, h;
        private int k = 1;
        private readonly List<double> xs = new List<double>(), netlik = new List<double>(), psnr = new List<double>();
        private readonly List<KeyValuePair<string, byte[]>> kareler = new List<KeyValuePair<string, byte[]>>();

        public Hafta06_Odev02()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Bulanıklık σ:", 90);
            nudBlur = AddNumeric(0, 6, 2, 50);
            AddLabel("Yöntem:", 60);
            cbAlgo = AddCombo2(new[] { "Mean", "Median", "Gauss" }, 2, 90);
            AddLabel("Güç (x0,1):", 85);
            nudGuc = AddNumeric(1, 100, 15, 55);
            chkNorm = AddCheck("Normalizasyon", 140);
            chkNorm.Checked = true;
            AddButton("Matrisi Büyüt (+2)", (s, e) => Adim(), 170);
            AddButton("Hepsini Çalıştır", (s, e) => Hepsi(), 150);
            AddButton("Sıfırla", (s, e) => Sifirla(), 90);

            metin.Text = Aciklama();
            // Sol: resimler tüm yüksekliği kullanır (büyük görünür). Sağ: grafik + yorum.
            TableLayoutPanel t = Izgara(2, 2, 42f, 58f);
            t.ColumnStyles[0].Width = 68; t.ColumnStyles[1].Width = 32;
            Panel sk = Kart("Bulanık resim ve her matris boyutuyla netleştirilmiş sonuçlar", picSheet, null);
            t.Controls.Add(sk, 0, 0); t.SetRowSpan(sk, 2);
            t.Controls.Add(Kart("Matris boyutuna göre netlik ve doğruluk", picGrafik, null), 1, 0);
            t.Controls.Add(Kart("Yorum", metin, null), 1, 1);
            Build(t);
            picSheet.SizeChanged += (s, e) => { if (kareler.Count > 0) SheetCiz(); };
            Info.Text = "Resim yükleyin (isteğe bağlı bulanıklaştırılır) ve \"Matrisi Büyüt\" ile boyutu 3, 5, 7, ... diye adım adım artırın.";
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(300, out b, out ww, out hh);
            if (bm == null) return;
            bm.Dispose();
            net = b; w = ww; h = hh;
            double sg = (double)nudBlur.Value;
            bulanik = sg > 0 ? Filtre.Gauss(net, w, h, Math.Max(3, 2 * (int)Math.Ceiling(3 * sg) + 1), sg) : (byte[])net.Clone();
            Sifirla();
            Info.Text = sg > 0 ? string.Format("Resim {0} x {1} yüklendi ve σ={2} ile bulanıklaştırıldı (orijinali de biliniyor, böylece doğruluk ölçülebilir).", w, h, sg)
                               : string.Format("Resim {0} x {1} yüklendi (bulanıklaştırılmadı; zaten bulanık bir resim olmalı).", w, h);
        }

        private void Sifirla()
        {
            k = 1; xs.Clear(); netlik.Clear(); psnr.Clear(); kareler.Clear();
            SetImage(picSheet, null); SetImage(picGrafik, null);
        }

        private void Adim()
        {
            if (bulanik == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            if (k >= 21) { Info.Text = "En büyük matris boyutuna (21x21) ulaşıldı. Sıfırlayıp yeniden başlayabilirsiniz."; return; }
            k += 2;
            if (k < 3) k = 3;
            Hesapla(k);
            Goster();
        }

        private void Hesapla(int boy)
        {
            byte[] r = Netles.Uygula(bulanik, w, h, cbAlgo.SelectedIndex, boy, (double)nudGuc.Value / 10.0, chkNorm.Checked);
            xs.Add(boy); netlik.Add(Netles.Netlik(r, w, h)); psnr.Add(Filtre.Psnr(net, r));
            kareler.Add(new KeyValuePair<string, byte[]>(boy + "x" + boy, r));
        }

        private void Hepsi()
        {
            if (bulanik == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            Cursor.Current = Cursors.WaitCursor;
            Sifirla();
            for (int b = 3; b <= 21; b += 2) { Hesapla(b); k = b; }
            Goster();
            Cursor.Current = Cursors.Default;
        }

        // Sütun sayısı, paneldeki boş alan en az kalacak ve resimler en büyük görünecek şekilde seçilir.
        private void SheetCiz()
        {
            if (bulanik == null) return;
            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            Bitmap b0 = Filtre.Bmp(bulanik, w, h); gecici.Add(b0);
            items.Add(new KeyValuePair<string, Bitmap>("Bulanık (başlangıç)", b0));
            foreach (var kv in kareler) { Bitmap b = Filtre.Bmp(kv.Value, w, h); gecici.Add(b); items.Add(new KeyValuePair<string, Bitmap>(Netles.Kisa[cbAlgo.SelectedIndex] + " " + kv.Key, b)); }
            int n = items.Count, cell = Math.Max(w, h), en = 1;
            double pw = Math.Max(100, picSheet.ClientSize.Width), ph = Math.Max(100, picSheet.ClientSize.Height), enOlcek = 0;
            for (int c = 1; c <= n; c++)
            {
                int r = (n + c - 1) / c;
                double sw = c * (cell + 10) + 10, sh = r * (cell + 46) + 10;
                double olcek = Math.Min(pw / sw, ph / sh);
                if (olcek > enOlcek + 1e-9) { enOlcek = olcek; en = c; }
            }
            Bitmap sheet = ImageTools.MakeSheet(items, en, cell);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);
        }

        private void Goster()
        {
            SheetCiz();

            SetImage(picGrafik, Grafik.Ciz(520, 300, new[] { "Netlik (Laplace varyansı)", "Orijinale yakınlık (PSNR dB)" }, xs, new[] { netlik, psnr }));

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("BULANIK RESMİN NETLİĞİ: {0:0.0}", Netles.Netlik(bulanik, w, h)));
            sb.AppendLine(string.Format("{0,-10}{1,12}{2,12}", "Matris", "Netlik", "PSNR(dB)"));
            int en = 0;
            for (int i = 0; i < xs.Count; i++)
            {
                sb.AppendLine(string.Format("{0,-10}{1,12:0.0}{2,12:0.0}", (int)xs[i] + "x" + (int)xs[i], netlik[i], psnr[i]));
                if (psnr[i] > psnr[en]) en = i;
            }
            sb.AppendLine(string.Format("\n>> Orijinale en yakın sonuç: {0}x{0} (PSNR {1:0.0} dB)\n", (int)xs[en], psnr[en]));
            sb.Append(Aciklama());
            metin.Text = sb.ToString();
            Info.Text = string.Format("{0}x{0} matrisle netlik {1:0.0} (bulanık resim: {2:0.0}). Daha büyük matris için tekrar \"Matrisi Büyüt\".", (int)xs[xs.Count - 1], netlik[netlik.Count - 1], Netles.Netlik(bulanik, w, h));
        }

        private static string Aciklama()
        {
            return
"MATRİS BOYUTUNUN NETLİĞE ETKİSİ\n" +
"Güçlü bulanıklaşmış bir resimde ayrıntı, bulanıklık yarıçapı kadar uzağa yayılmıştır. Küçük (3x3) bir çekirdek yalnızca en yakın komşulara bakar; bu yüzden geniş yayılmış bulanıklığı \"göremez\" ve ancak çok hafif bir netleşme sağlar. Netleştirme için kullanılan bulanık resim, ORİJİNAL bulanıklığa göre yeterince geniş olmalıdır; bu yüzden bulanık bir resimde DAHA BÜYÜK matrislere ihtiyaç vardır.\n\n" +
"Matris adım adım büyütülünce (3, 5, 7, 9, ...):\n" +
"• Netlik ölçüsü (Laplace varyansı) başta belirgin şekilde ARTAR: kenarlar tekrar belirir.\n" +
"• Bir noktadan sonra artış YAVAŞLAR ve durur; matris resimdeki gerçek bulanıklık yarıçapını geçince ek bir kazanç sağlamaz.\n" +
"• Matris çok büyürse kenarların çevresinde parlama halkaları (halo) ve ışık sızması oluşur, ayrıntılar yapay görünür; orijinale yakınlık (PSNR) önce yükselir, sonra düşer. Ayrıca işlem süresi hızla artar.\n" +
"• En iyi matris boyutu, resmin bulanıklık miktarına uyan (örn. σ=2 için yaklaşık 13x13) ortada bir değerdir; grafikteki PSNR tepe noktası bunu gösterir.\n\n" +
"Not: Yöntem olarak Mean, Median ya da Gauss seçilebilir; Normalizasyon kutusu işaretliyse taşan değerler 0-255'e çekilir (Ödev 3).";
        }
    }

    // ═════════════════════════ HAFTA 6 - ÖDEV 3 (NORMALİZASYON) ═════════════════════════
    public class Hafta06_Odev03 : Hafta05Taban
    {
        private readonly PixelBox picSheet = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly ComboBox cbAlgo;
        private readonly NumericUpDown nudGuc;
        private byte[] src; private int w, h;

        public Hafta06_Odev03()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddButton("Düşük Kontrastlı Yap (30-230)", (s, e) => Daralt(), 240);
            AddLabel("Yöntem:", 60);
            cbAlgo = AddCombo2(new[] { "Mean", "Median", "Gauss", "Laplace" }, 2, 90);
            AddLabel("Güç (x0,1):", 85);
            nudGuc = AddNumeric(1, 100, 30, 55);
            AddButton("Kırpma ve Normalizasyonu Karşılaştır", (s, e) => Calistir(), 330);

            metin.Text = Aciklama();
            TableLayoutPanel t = Izgara(2, 1);
            t.ColumnStyles[0].Width = 64; t.ColumnStyles[1].Width = 36;
            t.Controls.Add(Kart("Orijinal | Kırpılmış | Normalize edilmiş", picSheet, null), 0, 0);
            t.Controls.Add(Kart("Sayısal sonuç ve açıklama", metin, null), 1, 0);
            Build(t);
            Info.Text = "Resim yükleyin. İsterseniz \"Düşük Kontrastlı Yap\" ile değerleri 30-230 aralığına sıkıştırın, sonra karşılaştırın.";
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(400, out b, out ww, out hh);
            if (bm == null) return;
            bm.Dispose();
            src = b; w = ww; h = hh;
            int mn, mx; Netles.MinMax(src, out mn, out mx);
            Info.Text = string.Format("Resim {0} x {1}, piksel değerleri {2}..{3}.", w, h, mn, mx);
        }

        // Hiç siyah/beyaz yok: değerler 30 - 230 arasına sıkıştırılır
        private void Daralt()
        {
            if (src == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            for (int i = 0; i < src.Length; i += 4) for (int c = 0; c < 3; c++) src[i + c] = (byte)Math.Round(30 + src[i + c] * 200.0 / 255.0);
            int mn, mx; Netles.MinMax(src, out mn, out mx);
            Info.Text = string.Format("Resim 30-230 aralığına sıkıştırıldı (gerçek aralık {0}..{1}). Şimdi karşılaştırın.", mn, mx);
        }

        private void Calistir()
        {
            if (src == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            int a = cbAlgo.SelectedIndex; double guc = (double)nudGuc.Value / 10.0;
            float[] f = Netles.Float(src, w, h, a, 5, guc);
            float mn, mx;
            byte[] kirp = Netles.Bayt(f, w, h, false, out mn, out mx);
            byte[] norm = Netles.Bayt(f, w, h, true, out mn, out mx);
            int o0, o1, k0, k1, n0, n1;
            Netles.MinMax(src, out o0, out o1); Netles.MinMax(kirp, out k0, out k1); Netles.MinMax(norm, out n0, out n1);

            int tasan = 0;
            for (int i = 0; i < f.Length; i++) if (f[i] < 0 || f[i] > 255) tasan++;

            List<KeyValuePair<string, Bitmap>> items = new List<KeyValuePair<string, Bitmap>>();
            List<Bitmap> gecici = new List<Bitmap>();
            byte[][] arr = { src, kirp, norm };
            string[] ad = { string.Format("Orijinal ({0}..{1})", o0, o1), string.Format("Kırpılmış ({0}..{1})", k0, k1), string.Format("Normalize ({0}..{1})", n0, n1) };
            for (int i = 0; i < 3; i++) { Bitmap b = Filtre.Bmp(arr[i], w, h); gecici.Add(b); items.Add(new KeyValuePair<string, Bitmap>(ad[i], b)); }
            Bitmap sheet = ImageTools.MakeSheet(items, 3, 290);
            foreach (Bitmap b in gecici) b.Dispose();
            SetImage(picSheet, sheet);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("SAYISAL SONUÇ ({0}, 5x5, güç {1:0.0})\n", Netles.Kisa[a], guc));
            sb.AppendLine(string.Format("Orijinal resmin değer aralığı      : {0} .. {1}", o0, o1));
            sb.AppendLine(string.Format("Netleştirme sonrası HAM aralık      : {0:0.0} .. {1:0.0}", mn, mx));
            sb.AppendLine(string.Format("0-255 dışına taşan değer sayısı     : {0} (%{1:0.00})", tasan, 100.0 * tasan / f.Length));
            sb.AppendLine(string.Format("Kırpma sonrası aralık               : {0} .. {1}", k0, k1));
            sb.AppendLine(string.Format("Normalizasyon sonrası aralık        : {0} .. {1}", n0, n1));
            double nc, nd; bool nonce; Netles.Sinirlar(mn, mx, out nc, out nd, out nonce);
            sb.AppendLine(string.Format("Sınırlar: a = {0:0.0}, b = {1:0.0}  →  c = {2:0.0}, d = {3:0.0}  ({4})", mn, mx, nc, nd, nonce ? "normalizasyon uygulandı" : "sınır aşılmadı, normalizasyon gerekmedi"));
            sb.AppendLine(string.Format("Formül: P_out = (d - c) / (b - a) · (P_in - a) + c\n"));
            sb.Append(Aciklama());
            metin.Text = sb.ToString();
            Info.Text = string.Format("Ham aralık {0:0}..{1:0}. Kırpmada taşanlar kesildi, normalizasyonda {2}..{3}'e yayıldı.", mn, mx, n0, n1);
        }

        private static string Aciklama()
        {
            return
"NORMALİZASYON NEDİR, NEDEN GEREKLİ?\n" +
"Netleştirme (orijinal + güç·ayrıntı) değerleri 0-255 dışına taşırabilir: koyu kenarda negatif, parlak kenarda 255'ten büyük değerler çıkar. İki çözüm vardır:\n\n" +
"1) KIRPMA: 255'ten büyükler 255, 0'dan küçükler 0 yapılır. Taşan yerlerde bilgi kaybolur; beyaz/siyah lekeler ve kenarlarda parlama oluşur.\n" +
"2) NORMALİZASYON (istenen): Resimdeki en küçük (a) ve en büyük (b) değer bulunur; olması gereken sınırlar c ve d ile gösterilir. Değerler orantı kurularak gerdirilir (benzer üçgenler):\n" +
"       P_out = (d - c) / (b - a) · (P_in - a) + c\n" +
"   c ve d şöyle seçilir:\n" +
"   • a ve b ikisi de 0-255 içindeyse normalizasyona hiç gerek yoktur (c = a, d = b).\n" +
"   • Yalnızca alt sınır taşıyorsa (örn. a = -30, b = 200): c = 0, d = b = 200. Taşmayan taraf önceki değerinde kalır.\n" +
"   • Yalnızca üst sınır taşıyorsa (örn. a = 10, b = 330): c = a = 10, d = 255 (10-330 aralığı 10-255'e çekilir). Orijinalde hiç siyah yokken çıkışta siyah bölgeler ortaya çıkmaz.\n" +
"   • İkisi de taşıyorsa (örn. a = -30, b = 330): c = 0, d = 255. Örnek: P_in = 120 → 255/360·(120+30) = 106.\n" +
"   Resim 30-230 gibi bir aralıkta ise (hiç siyah/beyaz yok) ve netleştirme bu sınırları aşarsa, aşan taraf 0 ya da 255'e, aşmayan taraf kendi değerine oturur: yani sınırlar her zaman resmin en uç noktaları arasında normalize edilir.\n\n" +
"Not: Renkli resimde üç kanal için ortak mn/mx kullanılır; böylece renk dengesi bozulmaz. (Kanal başına ayrı normalizasyon renk kaymasına yol açardı.)\n" +
"Bu sayfadaki yöntem Ödev 1, 2, 4 ve 6'daki \"Normalizasyon\" kutularında da kullanılır.";
        }
    }

    // ═════════════════════════ ORTAK: BÖLGE SEÇİMİ (ÇOKGEN / DİKDÖRTGEN) İLE NETLEŞTİR + BULANIKLAŞTIR ═════════════════════════
    public abstract class Hafta06Bolge : Hafta05Taban
    {
        protected readonly PixelBox picKaynak = new PixelBox(), picSonuc = new PixelBox();
        protected readonly List<Point> nok = new List<Point>();
        protected ComboBox cbMod;
        protected NumericUpDown nudK, nudGuc;
        protected CheckBox chkNorm, chkCizgi;
        protected byte[] src; protected int w, h;
        protected bool kapali;
        private Point fare; private bool fareVar;

        protected abstract Control YanPanel();
        protected abstract byte[] Uret(bool[] ic, out string bilgi);

        protected void Kur(string solBaslik)
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 115);
            AddLabel("Seçim:", 50);
            cbMod = AddCombo2(new[] { "Çokgen (çok nokta)", "Dikdörtgen (2 nokta)" }, 0, 180);
            cbMod.SelectedIndexChanged += (s, e) => Sifirla();
            AddLabel("Matris:", 55);
            nudK = AddNumeric(3, 21, 7, 50);
            AddLabel("Güç (x0,1):", 80);
            nudGuc = AddNumeric(1, 100, 20, 50);
            chkNorm = AddCheck("Normalizasyon", 135);
            chkNorm.Checked = true;
            chkCizgi = AddCheck("Kenar çizgisi", 115);
            chkCizgi.Checked = true;
            nudK.ValueChanged += (s, e) => Yenile(); nudGuc.ValueChanged += (s, e) => Yenile();
            chkNorm.CheckedChanged += (s, e) => Yenile(); chkCizgi.CheckedChanged += (s, e) => Yenile();
            AddButton("Çokgeni Bitir", (s, e) => Bitir(), 130);
            AddButton("Sıfırla", (s, e) => Sifirla(), 90);

            picKaynak.Cursor = Cursors.Cross;
            picKaynak.MouseDown += (s, e) =>
            {
                if (src == null || e.Button != MouseButtons.Left || kapali) return;
                int x, y;
                if (!picKaynak.TryGetImagePoint(e.Location, out x, out y)) return;
                nok.Add(new Point(x, y));
                if (cbMod.SelectedIndex == 1)
                {
                    if (nok.Count == 2)
                    {
                        Point a = nok[0], b = nok[1];
                        nok.Clear();
                        nok.Add(new Point(a.X, a.Y)); nok.Add(new Point(b.X, a.Y)); nok.Add(new Point(b.X, b.Y)); nok.Add(new Point(a.X, b.Y));
                        Bitir();
                    }
                    else Info.Text = "Dikdörtgenin karşı köşesine tıklayın.";
                }
                else Info.Text = string.Format("{0} nokta. Tıkladığınız noktalar arasına çizgi çizilir; bölgeyi kapatmak için çift tıklayın ya da \"Çokgeni Bitir\".", nok.Count);
                picKaynak.Invalidate();
            };
            picKaynak.DoubleClick += (s, e) => { if (cbMod.SelectedIndex == 0 && !kapali && nok.Count > 3) { nok.RemoveAt(nok.Count - 1); Bitir(); } };
            picKaynak.MouseMove += (s, e) => { fare = e.Location; fareVar = true; if (!kapali && nok.Count > 0) picKaynak.Invalidate(); };
            picKaynak.MouseLeave += (s, e) => { fareVar = false; picKaynak.Invalidate(); };
            picKaynak.Paint += (s, e) => Boya(e.Graphics);

            Control yan = YanPanel();
            TableLayoutPanel t = Izgara(3, 1);
            t.ColumnStyles[0].Width = 37; t.ColumnStyles[1].Width = 37; t.ColumnStyles[2].Width = 26;
            t.Controls.Add(Kart(solBaslik, picKaynak, null), 0, 0);
            t.Controls.Add(Kart("Sonuç", picSonuc, null), 1, 0);
            t.Controls.Add(Kart("Algoritma seçimi", yan, null), 2, 0);
            Build(t);
            Info.Text = "Resim yükleyin ve bölgenin köşe noktalarına tıklayın (çokgen). Yapamayanlar dikdörtgen seçimi kullanabilir.";
        }

        private void ResimYukle()
        {
            byte[] b; int ww, hh;
            Bitmap bm = Sec(600, out b, out ww, out hh);
            if (bm == null) return;
            src = b; w = ww; h = hh;
            SetImage(picKaynak, bm);
            Sifirla();
        }

        protected void Sifirla() { nok.Clear(); kapali = false; SetImage(picSonuc, null); picKaynak.Invalidate(); }

        protected void Bitir()
        {
            if (src == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }
            if (nok.Count < 3) { Info.Text = "Bölge için en az 3 nokta gerekir."; return; }
            kapali = true;
            Yenile();
            picKaynak.Invalidate();
        }

        protected void Yenile()
        {
            if (!kapali || src == null) return;
            Cursor.Current = Cursors.WaitCursor;
            bool[] ic = Hafta05_Odev03.Maske(nok.ToArray(), w, h);
            string bilgi;
            byte[] o = Uret(ic, out bilgi);
            Bitmap bm = Filtre.Bmp(o, w, h);
            if (chkCizgi.Checked)
                using (Graphics g = Graphics.FromImage(bm))
                using (Pen p = new Pen(Color.Red, Math.Max(2f, w / 300f)))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.DrawPolygon(p, nok.ToArray());
                }
            SetImage(picSonuc, bm);
            Cursor.Current = Cursors.Default;
            Info.Text = bilgi;
        }

        protected int Boy { get { return Tek((int)nudK.Value); } }
        protected double Guc { get { return (double)nudGuc.Value / 10.0; } }

        private void Boya(Graphics g)
        {
            if (picKaynak.Image == null || nok.Count == 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PointF[] p = new PointF[nok.Count];
            for (int i = 0; i < p.Length; i++) p[i] = Cizim.ToCtrl(picKaynak, picKaynak.Image, nok[i]);
            using (Pen pn = new Pen(Color.Red, 2f))
            {
                if (p.Length >= 2) g.DrawLines(pn, p);              // tıklanan noktalar arasına çizgi
                if (kapali && p.Length >= 3) g.DrawLine(pn, p[p.Length - 1], p[0]);   // bölgeyi kapat
            }
            if (!kapali && fareVar)
                using (Pen pn = new Pen(Color.FromArgb(140, 255, 0, 0), 1.5f) { DashStyle = DashStyle.Dash })
                    g.DrawLine(pn, p[p.Length - 1], fare);
            foreach (PointF q in p) { g.FillEllipse(Brushes.White, q.X - 4, q.Y - 4, 8, 8); g.DrawEllipse(Pens.Red, q.X - 4, q.Y - 4, 8, 8); }
        }

        protected static byte[] Birlestir(byte[] ic, byte[] dis, bool[] maske, int n)
        {
            byte[] o = new byte[n * 4];
            for (int i = 0; i < n; i++)
            {
                byte[] k = maske[i] ? ic : dis;
                o[i * 4] = k[i * 4]; o[i * 4 + 1] = k[i * 4 + 1]; o[i * 4 + 2] = k[i * 4 + 2]; o[i * 4 + 3] = 255;
            }
            return o;
        }
    }

    // ═════════════════════════ HAFTA 6 - ÖDEV 4 (İÇ NET, DIŞ BULANIK - RADIOBUTTON İLE ALGORİTMA SEÇİMİ) ═════════════════════════
    public class Hafta06_Odev04 : Hafta06Bolge
    {
        private readonly RadioButton[] rbNet = new RadioButton[4], rbBulanik = new RadioButton[3];

        public Hafta06_Odev04() { Kur("Bölgenin köşe noktalarına tıklayın"); }

        protected override Control YanPanel()
        {
            Panel p = new Panel { BackColor = Color.White, AutoScroll = true };
            GroupBox g1 = new GroupBox { Text = "Netleştirme Algoritması", Font = Theme.F(10f, FontStyle.Bold), Location = new Point(8, 8), Size = new Size(250, 148) };
            for (int i = 0; i < 4; i++)
            {
                rbNet[i] = new RadioButton { Text = Netles.Adlar[i], Font = Theme.F(9f), Location = new Point(10, 26 + i * 29), Size = new Size(235, 26), Checked = i == 2 };
                rbNet[i].CheckedChanged += (s, e) => { if (((RadioButton)s).Checked) Yenile(); };
                g1.Controls.Add(rbNet[i]);
            }
            GroupBox g2 = new GroupBox { Text = "Bulanıklaştırma Algoritması", Font = Theme.F(10f, FontStyle.Bold), Location = new Point(8, 166), Size = new Size(250, 118) };
            for (int i = 0; i < 3; i++)
            {
                rbBulanik[i] = new RadioButton { Text = Filtre.Adlar[i], Font = Theme.F(9f), Location = new Point(10, 26 + i * 29), Size = new Size(235, 26), Checked = i == 2 };
                rbBulanik[i].CheckedChanged += (s, e) => { if (((RadioButton)s).Checked) Yenile(); };
                g2.Controls.Add(rbBulanik[i]);
            }
            Label l = new Label
            {
                Text = "Bölgenin İÇİ seçilen yöntemle NETLEŞTİRİLİR, DIŞI seçilen yöntemle BULANIKLAŞTIRILIR. Seçimi değiştirince sonuç otomatik yenilenir.",
                Font = Theme.F(9f), ForeColor = Theme.Muted, Location = new Point(10, 296), Size = new Size(245, 90)
            };
            p.Controls.Add(g1); p.Controls.Add(g2); p.Controls.Add(l);
            return p;
        }

        private static int Secili(RadioButton[] r) { for (int i = 0; i < r.Length; i++) if (r[i].Checked) return i; return 0; }

        protected override byte[] Uret(bool[] ic, out string bilgi)
        {
            int na = Secili(rbNet), ba = Secili(rbBulanik), k = Boy;
            float mn, mx;
            byte[] net = Netles.Bayt(Netles.Float(src, w, h, na, k, Guc), w, h, chkNorm.Checked, out mn, out mx);
            byte[] bul = Filtre.Uygula(ba, src, w, h, k);
            bilgi = string.Format("İç: {0}  |  Dış: {1} bulanıklaştırma  |  {2}x{2}, güç {3:0.0}, normalizasyon {4}", Netles.Adlar[na], Filtre.Adlar[ba], k, Guc, chkNorm.Checked ? "açık" : "kapalı");
            return Birlestir(net, bul, ic, w * h);
        }
    }

    // ═════════════════════════ HAFTA 6 - ÖDEV 5 (SHARPEN ARACI) ═════════════════════════
    public class Hafta06_Odev05 : Hafta05Taban
    {
        private readonly PixelBox pic = new PixelBox();
        private readonly NumericUpDown nudBoyut, nudKenar, nudYog;
        private readonly ComboBox cbSekil, cbAlgo, cbMod;
        private byte[] cur, orijinal;
        private int w, h;
        private bool basili, uzerinde;
        private Point son = new Point(-9999, -9999), fare;

        public Hafta06_Odev05()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddButton("Orijinale Dön", (s, e) => { if (orijinal != null) { cur = (byte[])orijinal.Clone(); Goster(); } }, 150);
            AddLabel("Size:", 40);
            nudBoyut = AddNumeric(5, 400, 66, 60);
            AddLabel("Shape:", 50);
            cbSekil = AddCombo2(new[] { "Daire", "Kare" }, 0, 80);
            AddLabel("Edge:", 45);
            nudKenar = AddNumeric(0, 100, 100, 55);
            AddLabel("Intensity:", 65);
            nudYog = AddNumeric(1, 100, 50, 55);
            AddLabel("Algoritma:", 75);
            cbAlgo = AddCombo2(Netles.Adlar, 3, 300);
            AddLabel("Mod:", 40);
            cbMod = AddCombo2(new[] { "Fareyi takip et", "Basılı tutarak" }, 0, 140);

            pic.Cursor = Cursors.Cross;
            pic.MouseDown += (s, e) => { if (cur == null || e.Button != MouseButtons.Left) return; basili = true; son = new Point(-9999, -9999); Boya(e.Location); };
            pic.MouseMove += (s, e) => { fare = e.Location; uzerinde = true; if (cur != null && (basili || cbMod.SelectedIndex == 0)) Boya(e.Location); pic.Invalidate(); };
            pic.MouseUp += (s, e) => basili = false;
            pic.MouseLeave += (s, e) => { uzerinde = false; pic.Invalidate(); };
            pic.Paint += (s, e) => Imlec(e.Graphics);

            Build(Kart("Fareyi gezdirin: fırçanın altındaki bölge netleşir (fırça sınırı kesikli çizgiyle görünür)", pic, null));
            Info.Text = "Resim yükleyin ve fareyi gezdirin (Mod: \"Fareyi takip et\" basmadan, \"Basılı tutarak\" tuş basılıyken netleştirir). Size: fırça boyutu (px), Edge: kenara doğru solma %, Intensity: netlik yoğunluğu, Algoritma: menüden seçin.";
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
            if (Math.Abs(ix - son.X) < Math.Max(2, R / 4) && Math.Abs(iy - son.Y) < Math.Max(2, R / 4)) return;
            son = new Point(ix, iy);

            int algo = cbAlgo.SelectedIndex, k = 5, mg = algo == 3 ? 1 : k / 2;
            double guc = (double)nudYog.Value / 50.0;          // intensity 50 → 1,0 ; 100 → 2,0
            int x0 = Math.Max(0, ix - R), y0 = Math.Max(0, iy - R), x1 = Math.Min(w - 1, ix + R), y1 = Math.Min(h - 1, iy + R);
            int ex0 = Math.Max(0, x0 - mg), ey0 = Math.Max(0, y0 - mg), ex1 = Math.Min(w - 1, x1 + mg), ey1 = Math.Min(h - 1, y1 + mg);
            int sw = ex1 - ex0 + 1, sh = ey1 - ey0 + 1;
            byte[] alt = new byte[sw * sh * 4];
            for (int y = 0; y < sh; y++) Array.Copy(cur, ((ey0 + y) * w + ex0) * 4, alt, y * sw * 4, sw * 4);
            float[] net = Netles.Float(alt, sw, sh, algo, k, guc);

            double kenar = (double)nudKenar.Value / 100.0, ic = R * (1 - kenar);
            bool daire = cbSekil.SelectedIndex == 0;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    double dx = x - ix, dy = y - iy;
                    double d = daire ? Math.Sqrt(dx * dx + dy * dy) : Math.Max(Math.Abs(dx), Math.Abs(dy));
                    if (d > R) continue;
                    double a = d <= ic ? 1.0 : 1.0 - (d - ic) / Math.Max(1e-6, R - ic);     // merkezden kenara doğru yavaş yavaş azalan netlik
                    int di = (y * w + x) * 4, bi = ((y - ey0) * sw + (x - ex0)) * 3;
                    for (int c = 0; c < 3; c++)
                    {
                        double v = cur[di + c] * (1 - a) + net[bi + c] * a;
                        cur[di + c] = (byte)Math.Max(0, Math.Min(255, Math.Round(v)));
                    }
                }
            Goster();
            Info.Text = string.Format("Fırça ({0},{1}): {2}, çap {3}px, edge %{4}, intensity {5} → {6}", ix, iy, daire ? "daire" : "kare", R * 2, nudKenar.Value, nudYog.Value, Netles.Adlar[algo]);
        }
    }

    // ═════════════════════════ HAFTA 6 - ÖDEV 6 (İÇ NETLEŞTİR, DIŞ BULANIKLAŞTIR - MENÜLERLE OTOMATİK) ═════════════════════════
    public class Hafta06_Odev06 : Hafta06Bolge
    {
        private ComboBox cbIc, cbDis, cbNet, cbBul;
        private static readonly string[] Islem = { "Netleştir", "Bulanıklaştır", "Dokunma (orijinal)" };

        public Hafta06_Odev06() { Kur("Bölgenin köşe noktalarına tıklayın (kenar çizgisi görünür)"); }

        protected override Control YanPanel()
        {
            Panel p = new Panel { BackColor = Color.White, AutoScroll = true };
            int y = 10;
            cbIc = Menu(p, "İç bölge:", Islem, 0, ref y);
            cbDis = Menu(p, "Dış bölge:", Islem, 1, ref y);
            cbNet = Menu(p, "Netleştirme algoritması:", Netles.Adlar, 2, ref y);
            cbBul = Menu(p, "Bulanıklaştırma algoritması:", Filtre.Adlar, 2, ref y);
            Label l = new Label
            {
                Text = "Bölge belirlenir belirlenmez iç ve dış taraf OTOMATİK işlenir. Menülerden iç/dış tarafın net mi bulanık mı olacağı ve hangi algoritmanın uygulanacağı değiştirilebilir; sonuç anında yenilenir.",
                Font = Theme.F(9f), ForeColor = Theme.Muted, Location = new Point(10, y + 6), Size = new Size(245, 100)
            };
            p.Controls.Add(l);
            return p;
        }

        private ComboBox Menu(Panel p, string baslik, string[] ogeler, int sec, ref int y)
        {
            p.Controls.Add(new Label { Text = baslik, Font = Theme.F(9.5f, FontStyle.Bold), Location = new Point(10, y), Size = new Size(245, 22) });
            ComboBox c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.F(10f), Location = new Point(10, y + 24), Size = new Size(240, 28) };
            c.Items.AddRange(ogeler);
            c.SelectedIndex = sec;
            c.SelectedIndexChanged += (s, e) => Yenile();
            p.Controls.Add(c);
            y += 62;
            return c;
        }

        private byte[] Isle(int islem, byte[] netli, byte[] bulanik)
        {
            return islem == 0 ? netli : (islem == 1 ? bulanik : src);
        }

        protected override byte[] Uret(bool[] ic, out string bilgi)
        {
            int k = Boy; float mn, mx;
            byte[] net = Netles.Bayt(Netles.Float(src, w, h, cbNet.SelectedIndex, k, Guc), w, h, chkNorm.Checked, out mn, out mx);
            byte[] bul = Filtre.Uygula(cbBul.SelectedIndex, src, w, h, k);
            bilgi = string.Format("İç: {0}  |  Dış: {1}  |  Netleştirme: {2}  |  Bulanıklaştırma: {3}  |  {4}x{4}",
                Islem[cbIc.SelectedIndex], Islem[cbDis.SelectedIndex], Netles.Kisa[cbNet.SelectedIndex], Filtre.Adlar[cbBul.SelectedIndex], k);
            return Birlestir(Isle(cbIc.SelectedIndex, net, bul), Isle(cbDis.SelectedIndex, net, bul), ic, w * h);
        }
    }
}
