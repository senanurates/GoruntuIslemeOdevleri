#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ HAFTA 1 - ÖDEV 1 ═════════════════════════
    // A = [0 ... 255; ... ; 0 ... 255]  (her satır 0'dan 255'e). 255 değişkene bağlı.
    public class Hafta01_Odev01 : OdevBase
    {
        private readonly PixelBox pic = new PixelBox();
        private readonly NumericUpDown nudMax;
        private int[,] A;

        public Hafta01_Odev01()
        {
            AddLabel("Maksimum değer:", 130);
            nudMax = AddNumeric(1, 1023, 255, 90);
            AddButton("Matrisi Oluştur", (s, e) => Olustur(), 160);

            pic.MouseMove += PicMouseMove;
            Build(pic);
            Olustur();
        }

        private void Olustur()
        {
            int max = (int)nudMax.Value;
            int n = max + 1;                       // 0..max => n sütun / n satır
            A = new int[n, n];
            byte[] px = new byte[n * n * 4];

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    A[i, j] = j;                                   // her satır: 0 ... max
                    byte g = (byte)Math.Round(j * 255.0 / max);    // gri ton (max=255 ise g = j)
                    int idx = (i * n + j) * 4;
                    px[idx] = px[idx + 1] = px[idx + 2] = g;
                    px[idx + 3] = 255;
                }
            }

            SetImage(pic, ImageTools.FromBytes(px, n, n));
            Info.Text = string.Format("A = [0 … {0}] sütunları, {1} x {1} matris. Fareyi resim üzerinde gezdirerek A(i, j) değerini görün.", max, n);
        }

        private void PicMouseMove(object sender, MouseEventArgs e)
        {
            int x, y;
            if (A == null || !pic.TryGetImagePoint(e.Location, out x, out y)) return;
            if (y >= A.GetLength(0) || x >= A.GetLength(1)) return;
            Info.Text = string.Format("A({0}, {1}) = {2}      |      Matris boyutu: {3} x {3}", y, x, A[y, x], A.GetLength(0));
        }
    }

    // ═════════════════════════ HAFTA 1 - ÖDEV 2 ═════════════════════════
    // A(i,j) = 1  eğer  sqrt((i-256)^2 + (j-256)^2) < 100,  değilse 0   (i,j = 1..512)
    // 512 ve yarıçap (100) değişkene bağlı.
    public class Hafta01_Odev02 : OdevBase
    {
        private readonly PixelBox pic = new PixelBox();
        private readonly NumericUpDown nudN, nudR;
        private int[,] A;

        public Hafta01_Odev02()
        {
            AddLabel("N (boyut):", 90);
            nudN = AddNumeric(2, 2048, 512, 90);
            AddLabel("Yarıçap:", 80);
            nudR = AddNumeric(1, 1024, 100, 90);
            AddButton("Şekli Oluştur", (s, e) => Olustur(), 150);

            pic.MouseMove += PicMouseMove;
            Build(pic);
            Olustur();
        }

        private void Olustur()
        {
            int n = (int)nudN.Value;
            int r = (int)nudR.Value;
            int c = n / 2;                         // 512 için merkez = 256
            A = new int[n, n];
            byte[] px = new byte[n * n * 4];
            int beyaz = 0;

            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= n; j++)
                {
                    double d = Math.Sqrt((i - c) * (i - c) + (j - c) * (j - c));
                    int v = d < r ? 1 : 0;
                    A[i - 1, j - 1] = v;
                    if (v == 1) beyaz++;

                    byte g = (byte)(v * 255);
                    int idx = ((i - 1) * n + (j - 1)) * 4;
                    px[idx] = px[idx + 1] = px[idx + 2] = g;
                    px[idx + 3] = 255;
                }
            }

            SetImage(pic, ImageTools.FromBytes(px, n, n));
            Info.Text = string.Format("N = {0}, merkez = ({1}, {1}), yarıçap = {2}   |   Beyaz (1) piksel sayısı: {3:N0}", n, c, r, beyaz);
        }

        private void PicMouseMove(object sender, MouseEventArgs e)
        {
            int x, y;
            if (A == null || !pic.TryGetImagePoint(e.Location, out x, out y)) return;
            if (y >= A.GetLength(0) || x >= A.GetLength(1)) return;
            Info.Text = string.Format("A({0}, {1}) = {2}      |      N = {3}", y + 1, x + 1, A[y, x], A.GetLength(0));
        }
    }

    // ═════════════════════════ HAFTA 1 - ÖDEV 3 ═════════════════════════
    // 1000x1000 resmi 2,5,10,25,50 piksel aralıklarla örnekle +
    // renkleri en yakın 10'un katına yuvarla, renk nüansını 10/50/100 katlarına indir.
    public class Hafta01_Odev03 : OdevBase
    {
        private const int Boyut = 1000;
        private readonly ComboBox cmbAralik, cmbRenk;
        private Bitmap original;
        private int origRenkSayisi;

        public Hafta01_Odev03()
        {
            AddButton("Resim Yükle", (s, e) => Yukle(), 130);

            AddLabel("Örnekleme aralığı:", 130);
            cmbAralik = AddCombo(new[] { 2, 5, 10, 25, 50 }, 1);
            AddButton("Örnekle", (s, e) => Ornekle(), 100);
            AddButton("Örnekleri Karşılaştır", (s, e) => OrnekleriKarsilastir(), 190);

            AddLabel("Renk adımı:", 90);
            cmbRenk = AddCombo(new[] { 10, 50, 100 }, 0);
            AddButton("Renk Yuvarla", (s, e) => RenkYuvarla(), 130);
            AddButton("Renkleri Karşılaştır", (s, e) => RenkleriKarsilastir(), 180);

            Build(BuildTwoPane("Orijinal (1000 x 1000)", "Sonuç"));
            Info.Text = "Başlamak için bir resim yükleyin (resim otomatik olarak 1000 x 1000 piksele ölçeklenir).";
        }

        private void Yukle()
        {
            var b = ImageTools.LoadBitmap(Boyut, Boyut);
            if (b == null) return;

            if (original != null) original.Dispose();
            original = b;
            origRenkSayisi = ImageTools.CountColors(original);

            ShowLeft(true);
            SetImage(LeftBox, new Bitmap(original));
            SetImage(RightBox, null);
            Info.Text = string.Format("Resim 1000 x 1000 piksele ölçeklendi. Benzersiz renk sayısı: {0:N0}", origRenkSayisi);
        }

        private void Ornekle()
        {
            if (!ResimVarMi(original)) return;
            int k = (int)cmbAralik.SelectedItem;

            ShowLeft(true);
            var r = ImageTools.Sample(original, k);
            int w = r.Width, h = r.Height;
            SetImage(RightBox, r);
            RightCap.Text = string.Format("Örneklenmiş (her {0}. piksel): {1} x {2}", k, w, h);
            Info.Text = string.Format("Aralık = {0} → {1} x {2} piksel. Orijinal verinin yalnızca %{3:0.##} kadarı kaldı.", k, w, h, 100.0 / (k * k));
        }

        private void OrnekleriKarsilastir()
        {
            if (!ResimVarMi(original)) return;

            var items = new List<KeyValuePair<string, Bitmap>>();
            var temp = new List<Bitmap>();
            items.Add(new KeyValuePair<string, Bitmap>("Orijinal 1000 x 1000", original));

            foreach (int k in new[] { 2, 5, 10, 25, 50 })
            {
                var b = ImageTools.Sample(original, k);
                temp.Add(b);
                items.Add(new KeyValuePair<string, Bitmap>(string.Format("Aralık {0} → {1} x {2}", k, b.Width, b.Height), b));
            }

            var sheet = ImageTools.MakeSheet(items, 3, 380);
            foreach (var b in temp) b.Dispose();

            ShowLeft(false);
            SetImage(RightBox, sheet);
            RightCap.Text = "Örnekleme karşılaştırması (hepsi aynı boyutta gösterilir)";
            Info.Text = "Aralık büyüdükçe resim küçülür ve ayrıntılar kaybolur, bloklaşma artar.";
        }

        private void RenkYuvarla()
        {
            if (!ResimVarMi(original)) return;
            int step = (int)cmbRenk.SelectedItem;

            int u;
            var r = ImageTools.Quantize(original, step, out u);
            ShowLeft(true);
            SetImage(RightBox, r);
            RightCap.Text = string.Format("Renkler {0}'un katlarına yuvarlandı", step);
            Info.Text = string.Format("Adım = {0}   |   Benzersiz renk sayısı: {1:N0} → {2:N0}   (örn. R=63 → R={3})",
                step, origRenkSayisi, u, ((63 + step / 2) / step) * step);
        }

        private void RenkleriKarsilastir()
        {
            if (!ResimVarMi(original)) return;

            var items = new List<KeyValuePair<string, Bitmap>>();
            var temp = new List<Bitmap>();
            items.Add(new KeyValuePair<string, Bitmap>(string.Format("Orijinal ({0:N0} renk)", origRenkSayisi), original));

            foreach (int step in new[] { 10, 50, 100 })
            {
                int u;
                var b = ImageTools.Quantize(original, step, out u);
                temp.Add(b);
                items.Add(new KeyValuePair<string, Bitmap>(string.Format("Adım {0} ({1:N0} renk)", step, u), b));
            }

            var sheet = ImageTools.MakeSheet(items, 2, 420);
            foreach (var b in temp) b.Dispose();

            ShowLeft(false);
            SetImage(RightBox, sheet);
            RightCap.Text = "Renk nüansı karşılaştırması";
            Info.Text = "Adım büyüdükçe renk geçişleri kaybolur, resim posterleşir (bantlaşma artar).";
        }
    }

    // ═════════════════════════ HAFTA 1 - ÖDEV 4 ═════════════════════════
    // Renkli → gri, sonra kxk bloklara bölüp her bloğun ortalamasından küçük yeni resim.
    public class Hafta01_Odev04 : OdevBase
    {
        private readonly ComboBox cmbBlok;
        private Bitmap gray;
        private byte[,] mozaikDegerleri;

        public Hafta01_Odev04()
        {
            AddButton("Resim Yükle", (s, e) => Yukle(), 130);

            AddLabel("Mozaik boyutu:", 120);
            cmbBlok = AddCombo(new[] { 2, 5, 10, 25 }, 1);
            AddButton("Mozaik Oluştur", (s, e) => MozaikOlustur(), 150);
            AddButton("Hepsini Karşılaştır", (s, e) => Karsilastir(), 180);

            Build(BuildTwoPane("Gri seviye resim", "Mozaik (blok ortalaması)"));
            RightBox.MouseMove += MozaikMouseMove;
            Info.Text = "Başlamak için bir resim yükleyin. Resim otomatik olarak griye çevrilir.";
        }

        private void Yukle()
        {
            var b = ImageTools.LoadBitmap();
            if (b == null) return;

            if (gray != null) gray.Dispose();
            gray = ImageTools.ToGray(b);
            int w = b.Width, h = b.Height;
            b.Dispose();

            mozaikDegerleri = null;
            ShowLeft(true);
            SetImage(LeftBox, new Bitmap(gray));
            SetImage(RightBox, null);
            Info.Text = string.Format("Resim yüklendi ve gri seviyeye dönüştürüldü ({0} x {1}).", w, h);
        }

        private void MozaikOlustur()
        {
            if (!ResimVarMi(gray)) return;
            int k = (int)cmbBlok.SelectedItem;

            byte[,] vals;
            var m = ImageTools.GrayMosaic(gray, k, out vals);
            mozaikDegerleri = vals;
            int w = m.Width, h = m.Height;

            ShowLeft(true);
            SetImage(RightBox, m);
            SetImage(LeftBox, k >= 5 ? ImageTools.WithGrid(gray, k) : new Bitmap(gray));
            LeftCap.Text = k >= 5 ? string.Format("Gri resim ({0} x {0} blok ızgarası)", k) : "Gri seviye resim";
            RightCap.Text = string.Format("Mozaik: {0} x {1} piksel (her {2} x {2} blok → 1 piksel)", w, h, k);
            Info.Text = "Sağdaki resmin üzerine fareyi getirerek mozaiğin (i, j) hücresindeki gri seviye değerini görün.";
        }

        private void MozaikMouseMove(object sender, MouseEventArgs e)
        {
            int x, y;
            if (mozaikDegerleri == null || !RightBox.TryGetImagePoint(e.Location, out x, out y)) return;
            if (y >= mozaikDegerleri.GetLength(0) || x >= mozaikDegerleri.GetLength(1)) return;
            Info.Text = string.Format("Mozaik (i, j) = ({0}, {1})   →   gri seviye değeri = {2}", y + 1, x + 1, mozaikDegerleri[y, x]);
        }

        private void Karsilastir()
        {
            if (!ResimVarMi(gray)) return;

            var items = new List<KeyValuePair<string, Bitmap>>();
            var temp = new List<Bitmap>();
            items.Add(new KeyValuePair<string, Bitmap>(string.Format("Gri resim {0} x {1}", gray.Width, gray.Height), gray));

            foreach (int k in new[] { 2, 5, 10, 25 })
            {
                byte[,] v;
                var b = ImageTools.GrayMosaic(gray, k, out v);
                temp.Add(b);
                items.Add(new KeyValuePair<string, Bitmap>(string.Format("Blok {0} → {1} x {2}", k, b.Width, b.Height), b));
            }

            var sheet = ImageTools.MakeSheet(items, 3, 380);
            foreach (var b in temp) b.Dispose();

            mozaikDegerleri = null;
            ShowLeft(false);
            SetImage(RightBox, sheet);
            RightCap.Text = "Mozaik karşılaştırması (hepsi aynı boyutta gösterilir)";
            Info.Text = "Blok büyüdükçe resim küçülür ve ayrıntı kaybolur.";
        }
    }

    // ───────────────────────── RENK KANALI İŞLEMLERİ ─────────────────────────
    // Byte sırası: B, G, R, A  →  d[i]=B, d[i+1]=G, d[i+2]=R
    internal static class Kanal
    {
        /// <summary>Resim seçtirir; en uzun kenar maxKenar'dan büyükse oranı bozmadan küçültür.</summary>
        public static Bitmap Yukle(int maxKenar)
        {
            Bitmap b = ImageTools.LoadBitmap();
            if (b == null) return null;

            int m = Math.Max(b.Width, b.Height);
            if (m <= maxKenar) return b;

            double s = (double)maxKenar / m;
            int w = Math.Max(1, (int)(b.Width * s));
            int h = Math.Max(1, (int)(b.Height * s));
            Bitmap r = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(r))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(b, new Rectangle(0, 0, w, h));
            }
            b.Dispose();
            return r;
        }

        /// <summary>Ödev 5: Seçilen bant kalır, diğer ikisi sıfırlanır. kanal: 0=R, 1=G, 2=B</summary>
        public static Bitmap Izole(Bitmap src, int kanal)
        {
            int w, h;
            byte[] d = ImageTools.GetBytes(src, out w, out h);
            for (int i = 0; i < d.Length; i += 4)
            {
                byte r = d[i + 2], g = d[i + 1], b = d[i];
                d[i + 2] = kanal == 0 ? r : (byte)0;
                d[i + 1] = kanal == 1 ? g : (byte)0;
                d[i] = kanal == 2 ? b : (byte)0;
                d[i + 3] = 255;
            }
            return ImageTools.FromBytes(d, w, h);
        }

        /// <summary>Ödev 6: Seçilen bandın değeri üç kanala da yazılır (gri ton gösterim).</summary>
        public static Bitmap GriBant(Bitmap src, int kanal)
        {
            int w, h;
            byte[] d = ImageTools.GetBytes(src, out w, out h);
            for (int i = 0; i < d.Length; i += 4)
            {
                byte v = kanal == 0 ? d[i + 2] : (kanal == 1 ? d[i + 1] : d[i]);
                d[i] = d[i + 1] = d[i + 2] = v;
                d[i + 3] = 255;
            }
            return ImageTools.FromBytes(d, w, h);
        }

        /// <summary>Ödev 7: Bant sırasını değiştirir. kod: 213 → yeni R = eski G, yeni G = eski R, yeni B = eski B</summary>
        public static Bitmap Birlestir(Bitmap src, int kod)
        {
            int a = kod / 100 - 1, b = (kod / 10) % 10 - 1, c = kod % 10 - 1;
            int w, h;
            byte[] d = ImageTools.GetBytes(src, out w, out h);
            byte[] ch = new byte[3];
            for (int i = 0; i < d.Length; i += 4)
            {
                ch[0] = d[i + 2];   // R
                ch[1] = d[i + 1];   // G
                ch[2] = d[i];       // B
                d[i + 2] = ch[a];
                d[i + 1] = ch[b];
                d[i] = ch[c];
                d[i + 3] = 255;
            }
            return ImageTools.FromBytes(d, w, h);
        }

        public static string BirlestirAciklama(int kod)
        {
            string L = "RGB";
            int a = kod / 100 - 1, b = (kod / 10) % 10 - 1, c = kod % 10 - 1;
            return string.Format("({0}-{1}-{2}) → {3}{4}{5}   |   yeni R = eski {3},  yeni G = eski {4},  yeni B = eski {5}",
                a + 1, b + 1, c + 1, L[a], L[b], L[c]);
        }

        /// <summary>Ödev 8: Seviye sayısını 2^bit'e düşürür. gri=true ise önce gri ton yapılır.</summary>
        public static Bitmap Seviye(Bitmap src, int bit, bool gri)
        {
            return SeviyeSayisi(src, 1 << bit, gri);
        }

        /// <summary>İstenen herhangi bir seviye sayısına (2..256) indirger: gri skala değeri v → v·L/256 → 0..255'e geri ölçek.</summary>
        public static Bitmap SeviyeSayisi(Bitmap src, int levels, bool gri)
        {
            if (levels < 2) levels = 2;
            if (levels > 256) levels = 256;
            byte[] lut = new byte[256];
            for (int v = 0; v < 256; v++)
            {
                int idx = v * levels / 256;                                  // 0 .. levels-1
                lut[v] = (byte)Math.Round(idx * 255.0 / (levels - 1));       // 0 .. 255'e geri ölçekle
            }

            int w, h;
            byte[] d = ImageTools.GetBytes(src, out w, out h);
            for (int i = 0; i < d.Length; i += 4)
            {
                if (gri)
                {
                    int g = (int)(0.299 * d[i + 2] + 0.587 * d[i + 1] + 0.114 * d[i]);
                    byte q = lut[g];
                    d[i] = d[i + 1] = d[i + 2] = q;
                }
                else
                {
                    d[i] = lut[d[i]];
                    d[i + 1] = lut[d[i + 1]];
                    d[i + 2] = lut[d[i + 2]];
                }
                d[i + 3] = 255;
            }
            return ImageTools.FromBytes(d, w, h);
        }
    }

    // ───────────────────────── RESİMLİ ÖDEVLER İÇİN ORTAK TABAN ─────────────────────────
    public abstract class ResimliOdev : OdevBase
    {
        protected Bitmap Original;

        protected void ResimYukle()
        {
            Bitmap b = Kanal.Yukle(1000);
            if (b == null) return;

            if (Original != null) Original.Dispose();
            Original = b;

            ShowLeft(true);
            SetImage(LeftBox, new Bitmap(Original));
            SetImage(RightBox, null);
            Info.Text = string.Format("Resim yüklendi ({0} x {1}). Büyük resimler en fazla 1000 piksele küçültülür.", b.Width, b.Height);
        }

        protected bool Hazir()
        {
            return ResimVarMi(Original);
        }

        protected static KeyValuePair<string, Bitmap> KV(string baslik, Bitmap bmp)
        {
            return new KeyValuePair<string, Bitmap>(baslik, bmp);
        }

        /// <summary>Resimleri tek tabloda gösterir, geçici resimleri temizler.</summary>
        protected void TabloGoster(List<KeyValuePair<string, Bitmap>> items, List<Bitmap> gecici, int cols, int cell, string baslik)
        {
            Bitmap sheet = ImageTools.MakeSheet(items, cols, cell);
            foreach (Bitmap b in gecici) b.Dispose();

            ShowLeft(false);
            SetImage(RightBox, sheet);
            RightCap.Text = baslik;
        }
    }

    // ═════════════════════════ HAFTA 1 - ÖDEV 5 ═════════════════════════
    // Yapay renklendirme: R00, 0G0, 00B
    public class Hafta01_Odev05 : ResimliOdev
    {
        private static readonly string[] Adlar = { "Kırmızı", "Yeşil", "Mavi" };
        private static readonly string[] Kodlar = { "R00", "0G0", "00B" };

        public Hafta01_Odev05()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 130);
            AddButton("Kırmızı (R00)", (s, e) => Goster(0), 150);
            AddButton("Yeşil (0G0)", (s, e) => Goster(1), 150);
            AddButton("Mavi (00B)", (s, e) => Goster(2), 150);
            AddButton("Hepsini Göster", (s, e) => Hepsi(), 150);

            Build(BuildTwoPane("Doğal renkli görüntü (RGB)", "Yapay renklendirme"));
            Info.Text = "Başlamak için bir renkli resim yükleyin.";
        }

        private void Goster(int k)
        {
            if (!Hazir()) return;
            ShowLeft(true);
            SetImage(RightBox, Kanal.Izole(Original, k));
            RightCap.Text = string.Format("{0} yapay renklendirme ({1})", Adlar[k], Kodlar[k]);
            Info.Text = string.Format("RGB = {0}: {1} bant korundu, diğer iki bant sıfırlandı.", Kodlar[k], Adlar[k]);
        }

        private void Hepsi()
        {
            if (!Hazir()) return;
            var items = new List<KeyValuePair<string, Bitmap>>();
            var gecici = new List<Bitmap>();
            items.Add(KV("Doğal renkli görüntü (RGB)", Original));
            for (int k = 0; k < 3; k++)
            {
                Bitmap b = Kanal.Izole(Original, k);
                gecici.Add(b);
                items.Add(KV(string.Format("{0} yapay renklendirme ({1})", Adlar[k], Kodlar[k]), b));
            }
            TabloGoster(items, gecici, 2, 420, "Kırmızı, yeşil ve mavi yapay renklendirme karşılaştırması");
            Info.Text = "Her resimde yalnızca bir renk bandı bırakılmış, diğer ikisi sıfırlanmıştır.";
        }
    }

    // ═════════════════════════ HAFTA 1 - ÖDEV 6 ═════════════════════════
    // Her bant renginin gri tonlarda gösterimi (R=G=B=seçilen bant)
    public class Hafta01_Odev06 : ResimliOdev
    {
        private static readonly string[] Adlar = { "Kırmızı (R)", "Yeşil (G)", "Mavi (B)" };

        public Hafta01_Odev06()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 130);
            AddButton("Kırmızı Bant", (s, e) => Goster(0), 150);
            AddButton("Yeşil Bant", (s, e) => Goster(1), 150);
            AddButton("Mavi Bant", (s, e) => Goster(2), 150);
            AddButton("Hepsini Göster", (s, e) => Hepsi(), 150);
            AddButton("Gri: Ortalama Formülü", (s, e) => GriFormul(true), 210);
            AddButton("Gri: Ölçekleme Formülü", (s, e) => GriFormul(false), 220);
            AddButton("İki Formülü Karşılaştır", (s, e) => GriKarsilastir(), 220);

            Build(BuildTwoPane("RGB görüntü (doğal renk)", "Bant gri ton görüntüsü"));
            Info.Text = "Başlamak için bir renkli resim yükleyin.";
        }

        private void Goster(int k)
        {
            if (!Hazir()) return;
            ShowLeft(true);
            SetImage(RightBox, Kanal.GriBant(Original, k));
            RightCap.Text = string.Format("{0} bandın ({1}. bant) gri ton görüntüsü", Adlar[k], k + 1);
            Info.Text = string.Format("{0} bandın değeri diğer iki bandın değerine de yazıldı (R = G = B).", Adlar[k]);
        }

        // Renkliden gri üretmenin iki yolu: (R+G+B)/3  ve  0.299R + 0.587G + 0.114B
        private Bitmap GriUret(bool ortalama)
        {
            int w, h;
            byte[] d = ImageTools.GetBytes(Original, out w, out h);
            for (int i = 0; i < d.Length; i += 4)
            {
                double g = ortalama ? (d[i] + d[i + 1] + d[i + 2]) / 3.0
                                    : 0.299 * d[i + 2] + 0.587 * d[i + 1] + 0.114 * d[i];
                byte v = (byte)Math.Max(0, Math.Min(255, Math.Round(g)));
                d[i] = d[i + 1] = d[i + 2] = v; d[i + 3] = 255;
            }
            return ImageTools.FromBytes(d, w, h);
        }

        private void GriFormul(bool ortalama)
        {
            if (!Hazir()) return;
            ShowLeft(true);
            SetImage(RightBox, GriUret(ortalama));
            RightCap.Text = ortalama ? "Ortalama formülü ile oluşturuldu" : "Gri-ton ölçekleme formülü ile oluşturuldu";
            Info.Text = ortalama ? "Gri = (R + G + B) / 3  (üç bant eşit ağırlıklı)"
                                 : "Gri = 0,299·R + 0,587·G + 0,114·B  (insan gözünün renk duyarlılığına göre ağırlıklı)";
        }

        private void GriKarsilastir()
        {
            if (!Hazir()) return;
            var items = new List<KeyValuePair<string, Bitmap>>();
            var gecici = new List<Bitmap>();
            items.Add(KV("RGB görüntü (doğal renk)", Original));
            Bitmap a = GriUret(true), b = GriUret(false);
            gecici.Add(a); gecici.Add(b);
            items.Add(KV("Ortalama formülü ile oluşturuldu", a));
            items.Add(KV("Gri-ton ölçekleme formülü ile oluşturuldu", b));
            TabloGoster(items, gecici, 3, 380, "Gri dönüşüm formüllerinin karşılaştırması");
            Info.Text = "Ölçekleme formülünde yeşil daha çok, mavi daha az etkilediği için sarı/yeşil bölgeler ortalamaya göre daha parlak görünür.";
        }

        private void Hepsi()
        {
            if (!Hazir()) return;
            var items = new List<KeyValuePair<string, Bitmap>>();
            var gecici = new List<Bitmap>();
            items.Add(KV("RGB görüntü (doğal renk)", Original));
            for (int k = 0; k < 3; k++)
            {
                Bitmap b = Kanal.GriBant(Original, k);
                gecici.Add(b);
                items.Add(KV(string.Format("{0} bant - gri ton", Adlar[k]), b));
            }
            TabloGoster(items, gecici, 2, 420, "Bantların gri ton karşılaştırması");
            Info.Text = "Parlak görünen bölgeler o bantta yüksek değere sahip pikselleri gösterir.";
        }
    }

    // ═════════════════════════ HAFTA 1 - ÖDEV 7 ═════════════════════════
    // Yapay renkli görüntüler: bant birleşimini değiştirme (1-2-3, 2-1-3, 1-3-2, 2-3-1 ...)
    public class Hafta01_Odev07 : ResimliOdev
    {
        private readonly ComboBox cmb;

        public Hafta01_Odev07()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 130);
            AddLabel("Bant birleşimi:", 110);
            cmb = AddCombo(new[] { 123, 132, 213, 231, 312, 321 }, 2);
            cmb.Width = 90;
            AddButton("Uygula", (s, e) => Uygula(), 100);
            AddButton("Hepsini Göster", (s, e) => Hepsi(), 150);

            cmb.SelectedIndexChanged += (s, e) => { if (Original != null) Uygula(); };

            Build(BuildTwoPane("Doğal renkli görüntü (1-2-3)", "Yapay renkli görüntü"));
            Info.Text = "Başlamak için bir renkli resim yükleyin. 1 = R, 2 = G, 3 = B";
        }

        private void Uygula()
        {
            if (!Hazir()) return;
            int kod = (int)cmb.SelectedItem;
            ShowLeft(true);
            SetImage(RightBox, Kanal.Birlestir(Original, kod));
            RightCap.Text = string.Format("Yapay renkli görüntü; bant birleşimi ({0}-{1}-{2})", kod / 100, (kod / 10) % 10, kod % 10);
            Info.Text = Kanal.BirlestirAciklama(kod);
        }

        private void Hepsi()
        {
            if (!Hazir()) return;
            var items = new List<KeyValuePair<string, Bitmap>>();
            var gecici = new List<Bitmap>();
            items.Add(KV("Doğal renkli; bant birleşimi (1-2-3)", Original));
            foreach (int kod in new[] { 213, 132, 231, 312, 321 })
            {
                Bitmap b = Kanal.Birlestir(Original, kod);
                gecici.Add(b);
                items.Add(KV(string.Format("Yapay renkli; birleşim ({0}-{1}-{2})", kod / 100, (kod / 10) % 10, kod % 10), b));
            }
            TabloGoster(items, gecici, 3, 380, "Bant birleşimlerinin karşılaştırması");
            Info.Text = "Bant sırası değişince renkler de değişir: örneğin GRB'de yeşil kırmızının yerine, kırmızı yeşilin yerine geçer.";
        }
    }

    // ═════════════════════════ HAFTA 1 - ÖDEV 8 ═════════════════════════
    // Gri seviye sayısını azaltma (8 bit → 1 bit) ve aynısını RGB resimde gösterme
    public class Hafta01_Odev08 : ResimliOdev
    {
        private readonly ComboBox cmbBit;
        private readonly NumericUpDown nudSeviye;

        public Hafta01_Odev08()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 130);
            AddLabel("Bit (m):", 60);
            cmbBit = AddCombo(new[] { 8, 7, 6, 5, 4, 3, 2, 1 }, 4);
            AddButton("Gri Ton", (s, e) => Uygula(true), 100);
            AddButton("Renkli (RGB)", (s, e) => Uygula(false), 130);
            AddButton("Gri Karşılaştır", (s, e) => Hepsi(true), 150);
            AddButton("Renkli Karşılaştır", (s, e) => Hepsi(false), 160);
            AddLabel("İstenen gri seviye sayısı:", 190);
            nudSeviye = AddNumeric(2, 256, 10, 70);
            AddButton("Bu Seviyede Göster", (s, e) => IstenenSeviye(), 170);

            Build(BuildTwoPane("Orijinal", "Seviyesi azaltılmış"));
            Info.Text = "Başlamak için bir resim yükleyin. m bit = 2^m seviye (renk).";
        }

        private void Uygula(bool gri)
        {
            if (!Hazir()) return;
            int m = (int)cmbBit.SelectedItem;
            int levels = 1 << m;

            ShowLeft(true);
            SetImage(RightBox, Kanal.Seviye(Original, m, gri));

            if (gri)
            {
                RightCap.Text = string.Format("Gri ton: m = {0} bit, G = {1} renk", m, levels);
                Info.Text = string.Format("m = {0} bit → {1} gri seviye. Seviye azaldıkça yapay çizgisel hatlar (kontur) belirginleşir.", m, levels);
            }
            else
            {
                long toplam = (long)levels * levels * levels;
                RightCap.Text = string.Format("Renkli: her kanal {0} bit ({1} seviye)", m, levels);
                Info.Text = string.Format("m = {0} bit → her kanalda {1} seviye, toplam {2:N0} olası renk.", m, levels, toplam);
            }
        }

        // Slayttaki son istek: resmi istenen gri skala (seviye) sayısında göster
        private void IstenenSeviye()
        {
            if (!Hazir()) return;
            int L = (int)nudSeviye.Value;
            ShowLeft(true);
            SetImage(RightBox, Kanal.SeviyeSayisi(Original, L, true));
            RightCap.Text = string.Format("İstenen gri skala: {0} seviye", L);
            Info.Text = string.Format("Gri değer v → v·{0}/256 (tam kısım) → 0-255 aralığına geri ölçeklenir; resimde en çok {0} farklı gri ton kalır.", L);
        }

        private void Hepsi(bool gri)
        {
            if (!Hazir()) return;
            var items = new List<KeyValuePair<string, Bitmap>>();
            var gecici = new List<Bitmap>();

            for (int m = 8; m >= 1; m--)
            {
                Bitmap b = Kanal.Seviye(Original, m, gri);
                gecici.Add(b);
                string baslik = gri
                    ? string.Format("m = {0} bit, G = {1} renk", m, 1 << m)
                    : string.Format("m = {0} bit, her kanal {1} seviye", m, 1 << m);
                items.Add(KV(baslik, b));
            }
            TabloGoster(items, gecici, 4, 330, gri ? "Gri ton seviye karşılaştırması (8 bit → 1 bit)" : "Renkli seviye karşılaştırması (8 bit → 1 bit)");
            Info.Text = gri
                ? "Gri seviye sayısı azaldıkça görüntü içerisinde yapay çizgisel hatlar ortaya çıkar; 1 bitte resim siyah-beyaza döner."
                : "Renkli resimde de seviye azaldıkça renk geçişleri bantlaşır; 1 bitte her kanal yalnızca 0 veya 255 olur (8 renk).";
        }
    }
}
