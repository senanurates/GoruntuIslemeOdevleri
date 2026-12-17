////////////////////////////////////using System;
////////////////////////////////////using System.Collections.Generic;
////////////////////////////////////using System.Drawing;
////////////////////////////////////using System.Linq;
////////////////////////////////////using System.Windows.Forms;

////////////////////////////////////namespace GoruntuIslemeOdevleri
////////////////////////////////////{
////////////////////////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
////////////////////////////////////    public class OdevBilgi
////////////////////////////////////    {
////////////////////////////////////        public int Hafta;
////////////////////////////////////        public int No;
////////////////////////////////////        public string Baslik;
////////////////////////////////////        public Func<UserControl> Olustur;
////////////////////////////////////    }

////////////////////////////////////    public static class OdevKayit
////////////////////////////////////    {
////////////////////////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

////////////////////////////////////        static OdevKayit()
////////////////////////////////////        {
////////////////////////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
////////////////////////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

////////////////////////////////////            Ekle(1, 1, "Resim Yükle ve Gri Yap", () => new Hafta01_Odev01());
////////////////////////////////////        }

////////////////////////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur)
////////////////////////////////////        {
////////////////////////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur });
////////////////////////////////////        }

////////////////////////////////////        public static OdevBilgi Bul(int hafta, int no)
////////////////////////////////////        {
////////////////////////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
////////////////////////////////////        }

////////////////////////////////////        public static int EklenenSayisi(int hafta)
////////////////////////////////////        {
////////////////////////////////////            return Liste.Count(o => o.Hafta == hafta);
////////////////////////////////////        }

////////////////////////////////////        // Her hafta en az 4 slot gösterilir; daha fazla ödev eklenirse otomatik artar
////////////////////////////////////        public static int SlotSayisi(int hafta)
////////////////////////////////////        {
////////////////////////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
////////////////////////////////////            return Math.Max(4, max);
////////////////////////////////////        }
////////////////////////////////////    }

////////////////////////////////////    // ───────────────────────── ÖRNEK ÖDEV (ŞABLON) ─────────────────────────
////////////////////////////////////    // Her ödev bir UserControl'dür. Yeni ödev = bu yapıyı kopyalayıp içini değiştirmek.
////////////////////////////////////    public class Hafta01_Odev01 : UserControl
////////////////////////////////////    {
////////////////////////////////////        private readonly PictureBox pic = new PictureBox();
////////////////////////////////////        private Bitmap original;

////////////////////////////////////        public Hafta01_Odev01()
////////////////////////////////////        {
////////////////////////////////////            BackColor = Color.White;

////////////////////////////////////            pic.Dock = DockStyle.Fill;
////////////////////////////////////            pic.SizeMode = PictureBoxSizeMode.Zoom;
////////////////////////////////////            pic.BackColor = Color.FromArgb(248, 250, 252);

////////////////////////////////////            var bar = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White, Padding = new Padding(12) };

////////////////////////////////////            var btnLoad = MakeBtn("Resim Yükle", 12);
////////////////////////////////////            var btnGray = MakeBtn("Gri Yap", 172);
////////////////////////////////////            var btnReset = MakeBtn("Orijinal", 332);

////////////////////////////////////            btnLoad.Click += (s, e) => LoadImage();
////////////////////////////////////            btnGray.Click += (s, e) => ToGray();
////////////////////////////////////            btnReset.Click += (s, e) => Reset();

////////////////////////////////////            bar.Controls.AddRange(new Control[] { btnLoad, btnGray, btnReset });

////////////////////////////////////            Controls.Add(pic);  // Fill önce
////////////////////////////////////            Controls.Add(bar);  // Top sonra
////////////////////////////////////        }

////////////////////////////////////        private Button MakeBtn(string text, int x)
////////////////////////////////////        {
////////////////////////////////////            var b = new Button { Text = text, Location = new Point(x, 10), Size = new Size(150, 42) };
////////////////////////////////////            Theme.StylePrimary(b);
////////////////////////////////////            return b;
////////////////////////////////////        }

////////////////////////////////////        private void LoadImage()
////////////////////////////////////        {
////////////////////////////////////            using (var dlg = new OpenFileDialog())
////////////////////////////////////            {
////////////////////////////////////                dlg.Filter = "Resimler|*.jpg;*.jpeg;*.png;*.bmp";
////////////////////////////////////                if (dlg.ShowDialog() != DialogResult.OK) return;

////////////////////////////////////                using (var tmp = new Bitmap(dlg.FileName))
////////////////////////////////////                    original = new Bitmap(tmp);   // dosyayı kilitlememek için kopya
////////////////////////////////////                Reset();
////////////////////////////////////            }
////////////////////////////////////        }

////////////////////////////////////        private void Reset()
////////////////////////////////////        {
////////////////////////////////////            if (original == null) return;
////////////////////////////////////            SetImage(new Bitmap(original));
////////////////////////////////////        }

////////////////////////////////////        private void ToGray()
////////////////////////////////////        {
////////////////////////////////////            if (original == null) { MessageBox.Show("Önce bir resim yükleyin."); return; }

////////////////////////////////////            var res = new Bitmap(original.Width, original.Height);
////////////////////////////////////            for (int y = 0; y < original.Height; y++)
////////////////////////////////////            {
////////////////////////////////////                for (int x = 0; x < original.Width; x++)
////////////////////////////////////                {
////////////////////////////////////                    Color c = original.GetPixel(x, y);
////////////////////////////////////                    int g = (int)(0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
////////////////////////////////////                    res.SetPixel(x, y, Color.FromArgb(g, g, g));
////////////////////////////////////                }
////////////////////////////////////            }
////////////////////////////////////            SetImage(res);
////////////////////////////////////        }

////////////////////////////////////        private void SetImage(Bitmap bmp)
////////////////////////////////////        {
////////////////////////////////////            var old = pic.Image;
////////////////////////////////////            pic.Image = bmp;
////////////////////////////////////            if (old != null) old.Dispose();
////////////////////////////////////        }
////////////////////////////////////    }
////////////////////////////////////}

//////////////////////////////////using System;
//////////////////////////////////using System.Collections.Generic;
//////////////////////////////////using System.Linq;
//////////////////////////////////using System.Windows.Forms;

//////////////////////////////////namespace GoruntuIslemeOdevleri
//////////////////////////////////{
//////////////////////////////////    public class OdevBilgi
//////////////////////////////////    {
//////////////////////////////////        public int Hafta;
//////////////////////////////////        public int No;
//////////////////////////////////        public string Baslik;
//////////////////////////////////        public Func<UserControl> Olustur;
//////////////////////////////////    }

//////////////////////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
//////////////////////////////////    public static class OdevKayit
//////////////////////////////////    {
//////////////////////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

//////////////////////////////////        static OdevKayit()
//////////////////////////////////        {
//////////////////////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
//////////////////////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

//////////////////////////////////            // ── HAFTA 1 ──
//////////////////////////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
//////////////////////////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
//////////////////////////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
//////////////////////////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
//////////////////////////////////        }

//////////////////////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur)
//////////////////////////////////        {
//////////////////////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur });
//////////////////////////////////        }

//////////////////////////////////        public static OdevBilgi Bul(int hafta, int no)
//////////////////////////////////        {
//////////////////////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
//////////////////////////////////        }

//////////////////////////////////        public static int EklenenSayisi(int hafta)
//////////////////////////////////        {
//////////////////////////////////            return Liste.Count(o => o.Hafta == hafta);
//////////////////////////////////        }

//////////////////////////////////        // Her hafta en az 4 slot gösterilir; daha fazla ödev eklenirse otomatik artar
//////////////////////////////////        public static int SlotSayisi(int hafta)
//////////////////////////////////        {
//////////////////////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
//////////////////////////////////            return Math.Max(4, max);
//////////////////////////////////        }
//////////////////////////////////    }
//////////////////////////////////}
////////////////////////////////using System;
////////////////////////////////using System.Collections.Generic;
////////////////////////////////using System.Linq;
////////////////////////////////using System.Windows.Forms;

////////////////////////////////namespace GoruntuIslemeOdevleri
////////////////////////////////{
////////////////////////////////    public class OdevBilgi
////////////////////////////////    {
////////////////////////////////        public int Hafta;
////////////////////////////////        public int No;
////////////////////////////////        public string Baslik;
////////////////////////////////        public Func<UserControl> Olustur;
////////////////////////////////    }

////////////////////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
////////////////////////////////    public static class OdevKayit
////////////////////////////////    {
////////////////////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

////////////////////////////////        static OdevKayit()
////////////////////////////////        {
////////////////////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
////////////////////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

////////////////////////////////            // ── HAFTA 1 ──
////////////////////////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
////////////////////////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
////////////////////////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
////////////////////////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
////////////////////////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
////////////////////////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
////////////////////////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
////////////////////////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());
////////////////////////////////        }

////////////////////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur)
////////////////////////////////        {
////////////////////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur });
////////////////////////////////        }

////////////////////////////////        public static OdevBilgi Bul(int hafta, int no)
////////////////////////////////        {
////////////////////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
////////////////////////////////        }

////////////////////////////////        public static int EklenenSayisi(int hafta)
////////////////////////////////        {
////////////////////////////////            return Liste.Count(o => o.Hafta == hafta);
////////////////////////////////        }

////////////////////////////////        // Her hafta en az 4 slot gösterilir; daha fazla ödev eklenirse otomatik artar
////////////////////////////////        public static int SlotSayisi(int hafta)
////////////////////////////////        {
////////////////////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
////////////////////////////////            return Math.Max(4, max);
////////////////////////////////        }
////////////////////////////////    }
////////////////////////////////}
//////////////////////////////#nullable disable
//////////////////////////////using System;
//////////////////////////////using System.Collections.Generic;
//////////////////////////////using System.Linq;
//////////////////////////////using System.Windows.Forms;

//////////////////////////////namespace GoruntuIslemeOdevleri
//////////////////////////////{
//////////////////////////////    public class OdevBilgi
//////////////////////////////    {
//////////////////////////////        public int Hafta;
//////////////////////////////        public int No;
//////////////////////////////        public string Baslik;
//////////////////////////////        public Func<UserControl> Olustur;
//////////////////////////////    }

//////////////////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
//////////////////////////////    public static class OdevKayit
//////////////////////////////    {
//////////////////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

//////////////////////////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
//////////////////////////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
//////////////////////////////        {
//////////////////////////////            { 1, 8 },
//////////////////////////////            { 2, 10 }
//////////////////////////////        };

//////////////////////////////        static OdevKayit()
//////////////////////////////        {
//////////////////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
//////////////////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

//////////////////////////////            // ── HAFTA 1 ──
//////////////////////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
//////////////////////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
//////////////////////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
//////////////////////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
//////////////////////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
//////////////////////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
//////////////////////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
//////////////////////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

//////////////////////////////            // ── HAFTA 2 ──
//////////////////////////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
//////////////////////////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
//////////////////////////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
//////////////////////////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
//////////////////////////////        }

//////////////////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur)
//////////////////////////////        {
//////////////////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur });
//////////////////////////////        }

//////////////////////////////        public static OdevBilgi Bul(int hafta, int no)
//////////////////////////////        {
//////////////////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
//////////////////////////////        }

//////////////////////////////        public static int EklenenSayisi(int hafta)
//////////////////////////////        {
//////////////////////////////            return Liste.Count(o => o.Hafta == hafta);
//////////////////////////////        }

//////////////////////////////        // En az 4 slot gösterilir; planlanan sayı veya eklenen en büyük ödev numarası daha büyükse o kadar olur
//////////////////////////////        public static int SlotSayisi(int hafta)
//////////////////////////////        {
//////////////////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
//////////////////////////////            int plan;
//////////////////////////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
//////////////////////////////            return Math.Max(4, Math.Max(max, plan));
//////////////////////////////        }
//////////////////////////////    }
//////////////////////////////}
////////////////////////////#nullable disable
////////////////////////////using System;
////////////////////////////using System.Collections.Generic;
////////////////////////////using System.Linq;
////////////////////////////using System.Windows.Forms;

////////////////////////////namespace GoruntuIslemeOdevleri
////////////////////////////{
////////////////////////////    public class OdevBilgi
////////////////////////////    {
////////////////////////////        public int Hafta;
////////////////////////////        public int No;
////////////////////////////        public string Baslik;
////////////////////////////        public Func<UserControl> Olustur;
////////////////////////////    }

////////////////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
////////////////////////////    public static class OdevKayit
////////////////////////////    {
////////////////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

////////////////////////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
////////////////////////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
////////////////////////////        {
////////////////////////////            { 1, 8 },
////////////////////////////            { 2, 10 }
////////////////////////////        };

////////////////////////////        static OdevKayit()
////////////////////////////        {
////////////////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
////////////////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

////////////////////////////            // ── HAFTA 1 ──
////////////////////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
////////////////////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
////////////////////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
////////////////////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
////////////////////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
////////////////////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
////////////////////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
////////////////////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

////////////////////////////            // ── HAFTA 2 ──
////////////////////////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
////////////////////////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
////////////////////////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
////////////////////////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
////////////////////////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
////////////////////////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
////////////////////////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
////////////////////////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
////////////////////////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
////////////////////////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
////////////////////////////        }

////////////////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur)
////////////////////////////        {
////////////////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur });
////////////////////////////        }

////////////////////////////        public static OdevBilgi Bul(int hafta, int no)
////////////////////////////        {
////////////////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
////////////////////////////        }

////////////////////////////        public static int EklenenSayisi(int hafta)
////////////////////////////        {
////////////////////////////            return Liste.Count(o => o.Hafta == hafta);
////////////////////////////        }

////////////////////////////        // En az 4 slot gösterilir; planlanan sayı veya eklenen en büyük ödev numarası daha büyükse o kadar olur
////////////////////////////        public static int SlotSayisi(int hafta)
////////////////////////////        {
////////////////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
////////////////////////////            int plan;
////////////////////////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
////////////////////////////            return Math.Max(4, Math.Max(max, plan));
////////////////////////////        }
////////////////////////////    }
////////////////////////////}
//////////////////////////#nullable disable
//////////////////////////using System;
//////////////////////////using System.Collections.Generic;
//////////////////////////using System.Linq;
//////////////////////////using System.Windows.Forms;

//////////////////////////namespace GoruntuIslemeOdevleri
//////////////////////////{
//////////////////////////    public class OdevBilgi
//////////////////////////    {
//////////////////////////        public int Hafta;
//////////////////////////        public int No;
//////////////////////////        public string Baslik;
//////////////////////////        public Func<UserControl> Olustur;
//////////////////////////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
//////////////////////////    }

//////////////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
//////////////////////////    public static class OdevKayit
//////////////////////////    {
//////////////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

//////////////////////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
//////////////////////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
//////////////////////////        {
//////////////////////////            { 1, 8 },
//////////////////////////            { 2, 12 },
//////////////////////////            { 3, 14 }
//////////////////////////        };

//////////////////////////        static OdevKayit()
//////////////////////////        {
//////////////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
//////////////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

//////////////////////////            // ── HAFTA 1 ──
//////////////////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
//////////////////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
//////////////////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
//////////////////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
//////////////////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
//////////////////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
//////////////////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
//////////////////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

//////////////////////////            // ── HAFTA 2 ──
//////////////////////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
//////////////////////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
//////////////////////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
//////////////////////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
//////////////////////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
//////////////////////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
//////////////////////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
//////////////////////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
//////////////////////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
//////////////////////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
//////////////////////////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
//////////////////////////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

//////////////////////////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
//////////////////////////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
//////////////////////////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
//////////////////////////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
//////////////////////////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
//////////////////////////        }

//////////////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
//////////////////////////        {
//////////////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
//////////////////////////        }

//////////////////////////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
//////////////////////////        public static string EtiketBul(int hafta, int no)
//////////////////////////        {
//////////////////////////            OdevBilgi b = Bul(hafta, no);
//////////////////////////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
//////////////////////////        }

//////////////////////////        public static OdevBilgi Bul(int hafta, int no)
//////////////////////////        {
//////////////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
//////////////////////////        }

//////////////////////////        public static int EklenenSayisi(int hafta)
//////////////////////////        {
//////////////////////////            return Liste.Count(o => o.Hafta == hafta);
//////////////////////////        }

//////////////////////////        // En az 4 slot gösterilir; planlanan sayı veya eklenen en büyük ödev numarası daha büyükse o kadar olur
//////////////////////////        public static int SlotSayisi(int hafta)
//////////////////////////        {
//////////////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
//////////////////////////            int plan;
//////////////////////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
//////////////////////////            return Math.Max(4, Math.Max(max, plan));
//////////////////////////        }
//////////////////////////    }
//////////////////////////}
////////////////////////#nullable disable
////////////////////////using System;
////////////////////////using System.Collections.Generic;
////////////////////////using System.Linq;
////////////////////////using System.Windows.Forms;

////////////////////////namespace GoruntuIslemeOdevleri
////////////////////////{
////////////////////////    public class OdevBilgi
////////////////////////    {
////////////////////////        public int Hafta;
////////////////////////        public int No;
////////////////////////        public string Baslik;
////////////////////////        public Func<UserControl> Olustur;
////////////////////////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
////////////////////////    }

////////////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
////////////////////////    public static class OdevKayit
////////////////////////    {
////////////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

////////////////////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
////////////////////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
////////////////////////        {
////////////////////////            { 1, 8 },
////////////////////////            { 2, 12 },
////////////////////////            { 3, 14 }
////////////////////////        };

////////////////////////        static OdevKayit()
////////////////////////        {
////////////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
////////////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

////////////////////////            // ── HAFTA 1 ──
////////////////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
////////////////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
////////////////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
////////////////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
////////////////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
////////////////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
////////////////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
////////////////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

////////////////////////            // ── HAFTA 2 ──
////////////////////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
////////////////////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
////////////////////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
////////////////////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
////////////////////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
////////////////////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
////////////////////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
////////////////////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
////////////////////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
////////////////////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
////////////////////////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
////////////////////////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

////////////////////////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
////////////////////////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
////////////////////////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
////////////////////////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
////////////////////////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
////////////////////////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
////////////////////////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
////////////////////////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
////////////////////////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
////////////////////////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
////////////////////////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
////////////////////////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
////////////////////////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
////////////////////////            Ekle(3, 14, "Eğme Formülleri (Tüm Yönler)", () => new Hafta03_EgmeFormulleri());
////////////////////////        }

////////////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
////////////////////////        {
////////////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
////////////////////////        }

////////////////////////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
////////////////////////        public static string EtiketBul(int hafta, int no)
////////////////////////        {
////////////////////////            OdevBilgi b = Bul(hafta, no);
////////////////////////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
////////////////////////        }

////////////////////////        public static OdevBilgi Bul(int hafta, int no)
////////////////////////        {
////////////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
////////////////////////        }

////////////////////////        public static int EklenenSayisi(int hafta)
////////////////////////        {
////////////////////////            return Liste.Count(o => o.Hafta == hafta);
////////////////////////        }

////////////////////////        // En az 4 slot gösterilir; planlanan sayı veya eklenen en büyük ödev numarası daha büyükse o kadar olur
////////////////////////        public static int SlotSayisi(int hafta)
////////////////////////        {
////////////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
////////////////////////            int plan;
////////////////////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
////////////////////////            return Math.Max(4, Math.Max(max, plan));
////////////////////////        }
////////////////////////    }
////////////////////////}
//////////////////////#nullable disable
//////////////////////using System;
//////////////////////using System.Collections.Generic;
//////////////////////using System.Linq;
//////////////////////using System.Windows.Forms;

//////////////////////namespace GoruntuIslemeOdevleri
//////////////////////{
//////////////////////    public class OdevBilgi
//////////////////////    {
//////////////////////        public int Hafta;
//////////////////////        public int No;
//////////////////////        public string Baslik;
//////////////////////        public Func<UserControl> Olustur;
//////////////////////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
//////////////////////    }

//////////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
//////////////////////    public static class OdevKayit
//////////////////////    {
//////////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

//////////////////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
//////////////////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
//////////////////////        {
//////////////////////            { 1, 8 },
//////////////////////            { 2, 12 },
//////////////////////            { 3, 14 },
//////////////////////            { 4, 3 }
//////////////////////        };

//////////////////////        static OdevKayit()
//////////////////////        {
//////////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
//////////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

//////////////////////            // ── HAFTA 1 ──
//////////////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
//////////////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
//////////////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
//////////////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
//////////////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
//////////////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
//////////////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
//////////////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

//////////////////////            // ── HAFTA 2 ──
//////////////////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
//////////////////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
//////////////////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
//////////////////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
//////////////////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
//////////////////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
//////////////////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
//////////////////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
//////////////////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
//////////////////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
//////////////////////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
//////////////////////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

//////////////////////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
//////////////////////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
//////////////////////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
//////////////////////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
//////////////////////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
//////////////////////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
//////////////////////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
//////////////////////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
//////////////////////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
//////////////////////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
//////////////////////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
//////////////////////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
//////////////////////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
//////////////////////            Ekle(3, 14, "Eğme Formülleri (Tüm Yönler)", () => new Hafta03_EgmeFormulleri());

//////////////////////            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
//////////////////////            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
//////////////////////            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");
//////////////////////        }

//////////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
//////////////////////        {
//////////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
//////////////////////        }

//////////////////////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
//////////////////////        public static string EtiketBul(int hafta, int no)
//////////////////////        {
//////////////////////            OdevBilgi b = Bul(hafta, no);
//////////////////////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
//////////////////////        }

//////////////////////        public static OdevBilgi Bul(int hafta, int no)
//////////////////////        {
//////////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
//////////////////////        }

//////////////////////        public static int EklenenSayisi(int hafta)
//////////////////////        {
//////////////////////            return Liste.Count(o => o.Hafta == hafta);
//////////////////////        }

//////////////////////        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
//////////////////////        public static int SlotSayisi(int hafta)
//////////////////////        {
//////////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
//////////////////////            int plan;
//////////////////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
//////////////////////            if (plan > 0) return Math.Max(max, plan);
//////////////////////            return Math.Max(4, max);
//////////////////////        }
//////////////////////    }
//////////////////////}
////////////////////#nullable disable
////////////////////using System;
////////////////////using System.Collections.Generic;
////////////////////using System.Linq;
////////////////////using System.Windows.Forms;

////////////////////namespace GoruntuIslemeOdevleri
////////////////////{
////////////////////    public class OdevBilgi
////////////////////    {
////////////////////        public int Hafta;
////////////////////        public int No;
////////////////////        public string Baslik;
////////////////////        public Func<UserControl> Olustur;
////////////////////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
////////////////////    }

////////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
////////////////////    public static class OdevKayit
////////////////////    {
////////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

////////////////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
////////////////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
////////////////////        {
////////////////////            { 1, 8 },
////////////////////            { 2, 12 },
////////////////////            { 3, 14 },
////////////////////            { 4, 3 },
////////////////////            { 5, 9 }
////////////////////        };

////////////////////        static OdevKayit()
////////////////////        {
////////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
////////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

////////////////////            // ── HAFTA 1 ──
////////////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
////////////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
////////////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
////////////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
////////////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
////////////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
////////////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
////////////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

////////////////////            // ── HAFTA 2 ──
////////////////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
////////////////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
////////////////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
////////////////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
////////////////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
////////////////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
////////////////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
////////////////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
////////////////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
////////////////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
////////////////////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
////////////////////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

////////////////////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
////////////////////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
////////////////////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
////////////////////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
////////////////////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
////////////////////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
////////////////////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
////////////////////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
////////////////////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
////////////////////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
////////////////////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
////////////////////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
////////////////////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
////////////////////            Ekle(3, 14, "Eğme Formülleri (Tüm Yönler)", () => new Hafta03_EgmeFormulleri());

////////////////////            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
////////////////////            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
////////////////////            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

////////////////////            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
////////////////////            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
////////////////////            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
////////////////////            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
////////////////////            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
////////////////////            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
////////////////////            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
////////////////////            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
////////////////////            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");
////////////////////        }

////////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
////////////////////        {
////////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
////////////////////        }

////////////////////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
////////////////////        public static string EtiketBul(int hafta, int no)
////////////////////        {
////////////////////            OdevBilgi b = Bul(hafta, no);
////////////////////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
////////////////////        }

////////////////////        public static OdevBilgi Bul(int hafta, int no)
////////////////////        {
////////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
////////////////////        }

////////////////////        public static int EklenenSayisi(int hafta)
////////////////////        {
////////////////////            return Liste.Count(o => o.Hafta == hafta);
////////////////////        }

////////////////////        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
////////////////////        public static int SlotSayisi(int hafta)
////////////////////        {
////////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
////////////////////            int plan;
////////////////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
////////////////////            if (plan > 0) return Math.Max(max, plan);
////////////////////            return Math.Max(4, max);
////////////////////        }
////////////////////    }
////////////////////}
//////////////////#nullable disable
//////////////////using System;
//////////////////using System.Collections.Generic;
//////////////////using System.Linq;
//////////////////using System.Windows.Forms;

//////////////////namespace GoruntuIslemeOdevleri
//////////////////{
//////////////////    public class OdevBilgi
//////////////////    {
//////////////////        public int Hafta;
//////////////////        public int No;
//////////////////        public string Baslik;
//////////////////        public Func<UserControl> Olustur;
//////////////////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
//////////////////    }

//////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
//////////////////    public static class OdevKayit
//////////////////    {
//////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

//////////////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
//////////////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
//////////////////        {
//////////////////            { 1, 8 },
//////////////////            { 2, 12 },
//////////////////            { 3, 14 },
//////////////////            { 4, 3 },
//////////////////            { 5, 9 },
//////////////////            { 6, 6 }
//////////////////        };

//////////////////        static OdevKayit()
//////////////////        {
//////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
//////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

//////////////////            // ── HAFTA 1 ──
//////////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
//////////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
//////////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
//////////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
//////////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
//////////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
//////////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
//////////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

//////////////////            // ── HAFTA 2 ──
//////////////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
//////////////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
//////////////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
//////////////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
//////////////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
//////////////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
//////////////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
//////////////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
//////////////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
//////////////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
//////////////////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
//////////////////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

//////////////////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
//////////////////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
//////////////////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
//////////////////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
//////////////////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
//////////////////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
//////////////////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
//////////////////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
//////////////////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
//////////////////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
//////////////////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
//////////////////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
//////////////////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
//////////////////            Ekle(3, 14, "Eğme Formülleri (Tüm Yönler)", () => new Hafta03_EgmeFormulleri());

//////////////////            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
//////////////////            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
//////////////////            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

//////////////////            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
//////////////////            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
//////////////////            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
//////////////////            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
//////////////////            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
//////////////////            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
//////////////////            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
//////////////////            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
//////////////////            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");

//////////////////            Ekle(6, 1, "Median ve Gauss ile Netleştirme", () => new Hafta06_Odev01());
//////////////////            Ekle(6, 2, "Matris Boyutunun Netliğe Etkisi", () => new Hafta06_Odev02());
//////////////////            Ekle(6, 3, "Normalizasyon", () => new Hafta06_Odev03());
//////////////////            Ekle(6, 4, "Bölge: İç Net, Dış Bulanık (RadioButton)", () => new Hafta06_Odev04());
//////////////////            Ekle(6, 5, "Sharpen Aracı (Fare ile Netleştirme)", () => new Hafta06_Odev05());
//////////////////            Ekle(6, 6, "Bölge: Menülerle Otomatik Net/Bulanık", () => new Hafta06_Odev06());
//////////////////        }

//////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
//////////////////        {
//////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
//////////////////        }

//////////////////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
//////////////////        public static string EtiketBul(int hafta, int no)
//////////////////        {
//////////////////            OdevBilgi b = Bul(hafta, no);
//////////////////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
//////////////////        }

//////////////////        public static OdevBilgi Bul(int hafta, int no)
//////////////////        {
//////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
//////////////////        }

//////////////////        public static int EklenenSayisi(int hafta)
//////////////////        {
//////////////////            return Liste.Count(o => o.Hafta == hafta);
//////////////////        }

//////////////////        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
//////////////////        public static int SlotSayisi(int hafta)
//////////////////        {
//////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
//////////////////            int plan;
//////////////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
//////////////////            if (plan > 0) return Math.Max(max, plan);
//////////////////            return Math.Max(4, max);
//////////////////        }
//////////////////    }
//////////////////}
////////////////#nullable disable
////////////////using System;
////////////////using System.Collections.Generic;
////////////////using System.Linq;
////////////////using System.Windows.Forms;

////////////////namespace GoruntuIslemeOdevleri
////////////////{
////////////////    public class OdevBilgi
////////////////    {
////////////////        public int Hafta;
////////////////        public int No;
////////////////        public string Baslik;
////////////////        public Func<UserControl> Olustur;
////////////////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
////////////////    }

////////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
////////////////    public static class OdevKayit
////////////////    {
////////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

////////////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
////////////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
////////////////        {
////////////////            { 1, 8 },
////////////////            { 2, 12 },
////////////////            { 3, 14 },
////////////////            { 4, 3 },
////////////////            { 5, 9 },
////////////////            { 6, 6 },
////////////////            { 7, 7 }
////////////////        };

////////////////        static OdevKayit()
////////////////        {
////////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
////////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

////////////////            // ── HAFTA 1 ──
////////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
////////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
////////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
////////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
////////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
////////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
////////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
////////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

////////////////            // ── HAFTA 2 ──
////////////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
////////////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
////////////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
////////////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
////////////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
////////////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
////////////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
////////////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
////////////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
////////////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
////////////////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
////////////////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

////////////////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
////////////////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
////////////////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
////////////////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
////////////////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
////////////////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
////////////////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
////////////////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
////////////////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
////////////////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
////////////////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
////////////////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
////////////////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
////////////////            Ekle(3, 14, "Eğme Formülleri (Tüm Yönler)", () => new Hafta03_EgmeFormulleri());

////////////////            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
////////////////            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
////////////////            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

////////////////            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
////////////////            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
////////////////            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
////////////////            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
////////////////            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
////////////////            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
////////////////            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
////////////////            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
////////////////            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");

////////////////            Ekle(6, 1, "Median ve Gauss ile Netleştirme", () => new Hafta06_Odev01());
////////////////            Ekle(6, 2, "Matris Boyutunun Netliğe Etkisi", () => new Hafta06_Odev02());
////////////////            Ekle(6, 3, "Normalizasyon", () => new Hafta06_Odev03());
////////////////            Ekle(6, 4, "Bölge: İç Net, Dış Bulanık (RadioButton)", () => new Hafta06_Odev04());
////////////////            Ekle(6, 5, "Sharpen Aracı (Fare ile Netleştirme)", () => new Hafta06_Odev05());
////////////////            Ekle(6, 6, "Bölge: Menülerle Otomatik Net/Bulanık", () => new Hafta06_Odev06());
////////////////            Ekle(7, 1, "5 Kenar Bulma Algoritması Karşılaştırması", () => new Hafta07_Odev01());
////////////////            Ekle(7, 2, "Compass Kenar + Açıya Göre Renklendirme", () => new Hafta07_Odev02());
////////////////            Ekle(7, 3, "Tüm Algoritmalar: En İyi Resim ve Neden", () => new Hafta07_Odev03());
////////////////            Ekle(7, 4, "Bölge Seçip Kenar Doğrultusu Bulma", () => new Hafta07_Odev04());
////////////////            Ekle(7, 5, "Parabolik Enterpolasyonla İnce Açı", () => new Hafta07_Odev05());
////////////////            Ekle(7, 6, "Matris Listesi (List<int[,]>) Programı", () => new Hafta07_Odev06());
////////////////            Ekle(7, 7, "Seam Carving (İçeriğe Duyarlı Küçültme)", () => new Hafta07_Arastirma01(), "Araştırma");
////////////////        }

////////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
////////////////        {
////////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
////////////////        }

////////////////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
////////////////        public static string EtiketBul(int hafta, int no)
////////////////        {
////////////////            OdevBilgi b = Bul(hafta, no);
////////////////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
////////////////        }

////////////////        public static OdevBilgi Bul(int hafta, int no)
////////////////        {
////////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
////////////////        }

////////////////        public static int EklenenSayisi(int hafta)
////////////////        {
////////////////            return Liste.Count(o => o.Hafta == hafta);
////////////////        }

////////////////        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
////////////////        public static int SlotSayisi(int hafta)
////////////////        {
////////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
////////////////            int plan;
////////////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
////////////////            if (plan > 0) return Math.Max(max, plan);
////////////////            return Math.Max(4, max);
////////////////        }
////////////////    }
////////////////}
//////////////#nullable disable
//////////////using System;
//////////////using System.Collections.Generic;
//////////////using System.Linq;
//////////////using System.Windows.Forms;

//////////////namespace GoruntuIslemeOdevleri
//////////////{
//////////////    public class OdevBilgi
//////////////    {
//////////////        public int Hafta;
//////////////        public int No;
//////////////        public string Baslik;
//////////////        public Func<UserControl> Olustur;
//////////////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
//////////////    }

//////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
//////////////    public static class OdevKayit
//////////////    {
//////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

//////////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
//////////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
//////////////        {
//////////////            { 1, 8 },
//////////////            { 2, 12 },
//////////////            { 3, 14 },
//////////////            { 4, 3 },
//////////////            { 5, 9 },
//////////////            { 6, 6 },
//////////////            { 7, 7 },
//////////////            { 8, 4 }
//////////////        };

//////////////        static OdevKayit()
//////////////        {
//////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
//////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

//////////////            // ── HAFTA 1 ──
//////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
//////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
//////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
//////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
//////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
//////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
//////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
//////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

//////////////            // ── HAFTA 2 ──
//////////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
//////////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
//////////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
//////////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
//////////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
//////////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
//////////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
//////////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
//////////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
//////////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
//////////////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
//////////////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

//////////////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
//////////////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
//////////////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
//////////////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
//////////////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
//////////////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
//////////////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
//////////////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
//////////////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
//////////////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
//////////////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
//////////////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
//////////////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
//////////////            Ekle(3, 14, "Eğme Formülleri (Tüm Yönler)", () => new Hafta03_EgmeFormulleri());

//////////////            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
//////////////            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
//////////////            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

//////////////            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
//////////////            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
//////////////            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
//////////////            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
//////////////            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
//////////////            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
//////////////            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
//////////////            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
//////////////            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");

//////////////            Ekle(6, 1, "Median ve Gauss ile Netleştirme", () => new Hafta06_Odev01());
//////////////            Ekle(6, 2, "Matris Boyutunun Netliğe Etkisi", () => new Hafta06_Odev02());
//////////////            Ekle(6, 3, "Normalizasyon", () => new Hafta06_Odev03());
//////////////            Ekle(6, 4, "Bölge: İç Net, Dış Bulanık (RadioButton)", () => new Hafta06_Odev04());
//////////////            Ekle(6, 5, "Sharpen Aracı (Fare ile Netleştirme)", () => new Hafta06_Odev05());
//////////////            Ekle(6, 6, "Bölge: Menülerle Otomatik Net/Bulanık", () => new Hafta06_Odev06());
//////////////            Ekle(7, 1, "5 Kenar Bulma Algoritması Karşılaştırması", () => new Hafta07_Odev01());
//////////////            Ekle(7, 2, "Compass Kenar + Açıya Göre Renklendirme", () => new Hafta07_Odev02());
//////////////            Ekle(7, 3, "Tüm Algoritmalar: En İyi Resim ve Neden", () => new Hafta07_Odev03());
//////////////            Ekle(7, 4, "Bölge Seçip Kenar Doğrultusu Bulma", () => new Hafta07_Odev04());
//////////////            Ekle(7, 5, "Parabolik Enterpolasyonla İnce Açı", () => new Hafta07_Odev05());
//////////////            Ekle(7, 6, "Matris Listesi (List<int[,]>) Programı", () => new Hafta07_Odev06());
//////////////            Ekle(7, 7, "Seam Carving (İçeriğe Duyarlı Küçültme)", () => new Hafta07_Arastirma01(), "Araştırma");
//////////////            Ekle(8, 1, "Bant Üzerinde Ceviz / Fındık Sayma", () => new Hafta08_Odev01());
//////////////            Ekle(8, 2, "Arka Planı Çıkarma (Kişi + Manzara)", () => new Hafta08_Odev02());
//////////////            Ekle(8, 3, "Tuz-Biber Şablonları ve Kenar Boşluğu Kapatma", () => new Hafta08_Odev03());
//////////////            Ekle(8, 4, "Para Sayma ve Yazı / Tura Tespiti", () => new Hafta08_Odev04());
//////////////        }

//////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
//////////////        {
//////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
//////////////        }

//////////////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
//////////////        public static string EtiketBul(int hafta, int no)
//////////////        {
//////////////            OdevBilgi b = Bul(hafta, no);
//////////////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
//////////////        }

//////////////        public static OdevBilgi Bul(int hafta, int no)
//////////////        {
//////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
//////////////        }

//////////////        public static int EklenenSayisi(int hafta)
//////////////        {
//////////////            return Liste.Count(o => o.Hafta == hafta);
//////////////        }

//////////////        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
//////////////        public static int SlotSayisi(int hafta)
//////////////        {
//////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
//////////////            int plan;
//////////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
//////////////            if (plan > 0) return Math.Max(max, plan);
//////////////            return Math.Max(4, max);
//////////////        }
//////////////    }
//////////////}
////////////#nullable disable
////////////using System;
////////////using System.Collections.Generic;
////////////using System.Linq;
////////////using System.Windows.Forms;

////////////namespace GoruntuIslemeOdevleri
////////////{
////////////    public class OdevBilgi
////////////    {
////////////        public int Hafta;
////////////        public int No;
////////////        public string Baslik;
////////////        public Func<UserControl> Olustur;
////////////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
////////////    }

////////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
////////////    public static class OdevKayit
////////////    {
////////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

////////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
////////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
////////////        {
////////////            { 1, 8 },
////////////            { 2, 12 },
////////////            { 3, 14 },
////////////            { 4, 3 },
////////////            { 5, 9 },
////////////            { 6, 6 },
////////////            { 7, 7 },
////////////            { 8, 4 },
////////////            { 9, 14 },
////////////        };

////////////        static OdevKayit()
////////////        {
////////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
////////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

////////////            // ── HAFTA 1 ──
////////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
////////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
////////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
////////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
////////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
////////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
////////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
////////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

////////////            // ── HAFTA 2 ──
////////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
////////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
////////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
////////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
////////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
////////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
////////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
////////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
////////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
////////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
////////////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
////////////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

////////////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
////////////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
////////////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
////////////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
////////////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
////////////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
////////////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
////////////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
////////////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
////////////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
////////////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
////////////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
////////////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
////////////            Ekle(3, 14, "Eğme Formülleri (Tüm Yönler)", () => new Hafta03_EgmeFormulleri());

////////////            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
////////////            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
////////////            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

////////////            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
////////////            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
////////////            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
////////////            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
////////////            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
////////////            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
////////////            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
////////////            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
////////////            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");

////////////            Ekle(6, 1, "Median ve Gauss ile Netleştirme", () => new Hafta06_Odev01());
////////////            Ekle(6, 2, "Matris Boyutunun Netliğe Etkisi", () => new Hafta06_Odev02());
////////////            Ekle(6, 3, "Normalizasyon", () => new Hafta06_Odev03());
////////////            Ekle(6, 4, "Bölge: İç Net, Dış Bulanık (RadioButton)", () => new Hafta06_Odev04());
////////////            Ekle(6, 5, "Sharpen Aracı (Fare ile Netleştirme)", () => new Hafta06_Odev05());
////////////            Ekle(6, 6, "Bölge: Menülerle Otomatik Net/Bulanık", () => new Hafta06_Odev06());
////////////            Ekle(7, 1, "5 Kenar Bulma Algoritması Karşılaştırması", () => new Hafta07_Odev01());
////////////            Ekle(7, 2, "Compass Kenar + Açıya Göre Renklendirme", () => new Hafta07_Odev02());
////////////            Ekle(7, 3, "Tüm Algoritmalar: En İyi Resim ve Neden", () => new Hafta07_Odev03());
////////////            Ekle(7, 4, "Bölge Seçip Kenar Doğrultusu Bulma", () => new Hafta07_Odev04());
////////////            Ekle(7, 5, "Parabolik Enterpolasyonla İnce Açı", () => new Hafta07_Odev05());
////////////            Ekle(7, 6, "Matris Listesi (List<int[,]>) Programı", () => new Hafta07_Odev06());
////////////            Ekle(7, 7, "Seam Carving (İçeriğe Duyarlı Küçültme)", () => new Hafta07_Arastirma01(), "Araştırma");
////////////            Ekle(8, 1, "Bant Üzerinde Ceviz / Fındık Sayma", () => new Hafta08_Odev01());
////////////            Ekle(8, 2, "Arka Planı Çıkarma (Kişi + Manzara)", () => new Hafta08_Odev02());
////////////            Ekle(8, 3, "Tuz-Biber Şablonları ve Kenar Boşluğu Kapatma", () => new Hafta08_Odev03());
////////////            Ekle(8, 4, "Para Sayma ve Yazı / Tura Tespiti", () => new Hafta08_Odev04());
////////////            Ekle(9, 1, "Gece Görüş Kamerası (Değer Ekleme / Normalize)", () => new Hafta09_Odev01());
////////////            Ekle(9, 2, "Arka Plan Çıkarmayla Yazı Okuma", () => new Hafta09_Odev02());
////////////            Ekle(9, 3, "İki Resmi Toplama (Elle / Otomatik / Normalize)", () => new Hafta09_Odev03());
////////////            Ekle(9, 4, "Konveyör Bant: Işığa Dayanıklı Siyah-Beyaz", () => new Hafta09_Odev04());
////////////            Ekle(9, 5, "Hareket Sensörü: Kamera Ekseni Döndürme", () => new Hafta09_Odev05());
////////////            Ekle(9, 6, "Ağaç mı İnsan mı? Hareketli Cisim Takibi", () => new Hafta09_Odev06());
////////////            Ekle(9, 7, "Fabrika Kamerası: Işık Değişimine Dayanıklılık", () => new Hafta09_Odev07());
////////////            Ekle(9, 8, "Çapraz ve Saydam Yazı Ekleme", () => new Hafta09_Odev08());
////////////            Ekle(9, 9, "Gölgeli Yazıyı Okunur Yapma", () => new Hafta09_Odev09());
////////////            Ekle(9, 10, "Fotokapan (Hareket + Otomatik Yakınlaştırma)", () => new Hafta09_Odev10());
////////////            Ekle(9, 11, "Cam Yansımasını Kaldırma", () => new Hafta09_Odev11());
////////////            Ekle(9, 12, "Küçük Hareketleri Eleyen Hareket Algılama", () => new Hafta09_Odev12());
////////////            Ekle(9, 13, "Gamma Düzeltmesi ile Yazı Okuma", () => new Hafta09_Arastirma01(), "Araştırma 1");
////////////            Ekle(9, 14, "Fourier, Logaritma, Histogram Eşitleme, Frekans Filtresi", () => new Hafta09_Arastirma02(), "Araştırma 2");
////////////        }

////////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
////////////        {
////////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
////////////        }

////////////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
////////////        public static string EtiketBul(int hafta, int no)
////////////        {
////////////            OdevBilgi b = Bul(hafta, no);
////////////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
////////////        }

////////////        public static OdevBilgi Bul(int hafta, int no)
////////////        {
////////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
////////////        }

////////////        public static int EklenenSayisi(int hafta)
////////////        {
////////////            return Liste.Count(o => o.Hafta == hafta);
////////////        }

////////////        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
////////////        public static int SlotSayisi(int hafta)
////////////        {
////////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
////////////            int plan;
////////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
////////////            if (plan > 0) return Math.Max(max, plan);
////////////            return Math.Max(4, max);
////////////        }
////////////    }
////////////}
//////////#nullable disable
//////////using System;
//////////using System.Collections.Generic;
//////////using System.Linq;
//////////using System.Windows.Forms;

//////////namespace GoruntuIslemeOdevleri
//////////{
//////////    public class OdevBilgi
//////////    {
//////////        public int Hafta;
//////////        public int No;
//////////        public string Baslik;
//////////        public Func<UserControl> Olustur;
//////////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
//////////    }

//////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
//////////    public static class OdevKayit
//////////    {
//////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

//////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
//////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
//////////        {
//////////            { 1, 8 },
//////////            { 2, 12 },
//////////            { 3, 14 },
//////////            { 4, 3 },
//////////            { 5, 9 },
//////////            { 6, 6 },
//////////            { 7, 7 },
//////////            { 8, 4 },
//////////            { 9, 14 },
//////////            { 10, 4 },
//////////        };

//////////        static OdevKayit()
//////////        {
//////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
//////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

//////////            // ── HAFTA 1 ──
//////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
//////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
//////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
//////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
//////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
//////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
//////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
//////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

//////////            // ── HAFTA 2 ──
//////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
//////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
//////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
//////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
//////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
//////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
//////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
//////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
//////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
//////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
//////////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
//////////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

//////////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
//////////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
//////////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
//////////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
//////////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
//////////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
//////////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
//////////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
//////////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
//////////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
//////////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
//////////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
//////////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
//////////            Ekle(3, 14, "Eğme Formülleri (Tüm Yönler)", () => new Hafta03_EgmeFormulleri());

//////////            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
//////////            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
//////////            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

//////////            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
//////////            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
//////////            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
//////////            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
//////////            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
//////////            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
//////////            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
//////////            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
//////////            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");

//////////            Ekle(6, 1, "Median ve Gauss ile Netleştirme", () => new Hafta06_Odev01());
//////////            Ekle(6, 2, "Matris Boyutunun Netliğe Etkisi", () => new Hafta06_Odev02());
//////////            Ekle(6, 3, "Normalizasyon", () => new Hafta06_Odev03());
//////////            Ekle(6, 4, "Bölge: İç Net, Dış Bulanık (RadioButton)", () => new Hafta06_Odev04());
//////////            Ekle(6, 5, "Sharpen Aracı (Fare ile Netleştirme)", () => new Hafta06_Odev05());
//////////            Ekle(6, 6, "Bölge: Menülerle Otomatik Net/Bulanık", () => new Hafta06_Odev06());
//////////            Ekle(7, 1, "5 Kenar Bulma Algoritması Karşılaştırması", () => new Hafta07_Odev01());
//////////            Ekle(7, 2, "Compass Kenar + Açıya Göre Renklendirme", () => new Hafta07_Odev02());
//////////            Ekle(7, 3, "Tüm Algoritmalar: En İyi Resim ve Neden", () => new Hafta07_Odev03());
//////////            Ekle(7, 4, "Bölge Seçip Kenar Doğrultusu Bulma", () => new Hafta07_Odev04());
//////////            Ekle(7, 5, "Parabolik Enterpolasyonla İnce Açı", () => new Hafta07_Odev05());
//////////            Ekle(7, 6, "Matris Listesi (List<int[,]>) Programı", () => new Hafta07_Odev06());
//////////            Ekle(7, 7, "Seam Carving (İçeriğe Duyarlı Küçültme)", () => new Hafta07_Arastirma01(), "Araştırma");
//////////            Ekle(8, 1, "Bant Üzerinde Ceviz / Fındık Sayma", () => new Hafta08_Odev01());
//////////            Ekle(8, 2, "Arka Planı Çıkarma (Kişi + Manzara)", () => new Hafta08_Odev02());
//////////            Ekle(8, 3, "Tuz-Biber Şablonları ve Kenar Boşluğu Kapatma", () => new Hafta08_Odev03());
//////////            Ekle(8, 4, "Para Sayma ve Yazı / Tura Tespiti", () => new Hafta08_Odev04());
//////////            Ekle(9, 1, "Gece Görüş Kamerası (Değer Ekleme / Normalize)", () => new Hafta09_Odev01());
//////////            Ekle(9, 2, "Arka Plan Çıkarmayla Yazı Okuma", () => new Hafta09_Odev02());
//////////            Ekle(9, 3, "İki Resmi Toplama (Elle / Otomatik / Normalize)", () => new Hafta09_Odev03());
//////////            Ekle(9, 4, "Konveyör Bant: Işığa Dayanıklı Siyah-Beyaz", () => new Hafta09_Odev04());
//////////            Ekle(9, 5, "Hareket Sensörü: Kamera Ekseni Döndürme", () => new Hafta09_Odev05());
//////////            Ekle(9, 6, "Ağaç mı İnsan mı? Hareketli Cisim Takibi", () => new Hafta09_Odev06());
//////////            Ekle(9, 7, "Fabrika Kamerası: Işık Değişimine Dayanıklılık", () => new Hafta09_Odev07());
//////////            Ekle(9, 8, "Çapraz ve Saydam Yazı Ekleme", () => new Hafta09_Odev08());
//////////            Ekle(9, 9, "Gölgeli Yazıyı Okunur Yapma", () => new Hafta09_Odev09());
//////////            Ekle(9, 10, "Fotokapan (Hareket + Otomatik Yakınlaştırma)", () => new Hafta09_Odev10());
//////////            Ekle(9, 11, "Cam Yansımasını Kaldırma", () => new Hafta09_Odev11());
//////////            Ekle(9, 12, "Küçük Hareketleri Eleyen Hareket Algılama", () => new Hafta09_Odev12());
//////////            Ekle(9, 13, "Gamma Düzeltmesi ile Yazı Okuma", () => new Hafta09_Arastirma01(), "Araştırma 1");
//////////            Ekle(9, 14, "Fourier, Logaritma, Histogram Eşitleme, Frekans Filtresi", () => new Hafta09_Arastirma02(), "Araştırma 2");
//////////            Ekle(10, 1, "Mantıksal Operatörlerin Günlük Kullanımı", () => new Hafta10_Odev01());
//////////            Ekle(10, 2, "Bit Düzlemi Çıkarma ve Ekleme", () => new Hafta10_Odev02());
//////////            Ekle(10, 3, "Ters Bit Yansıtma (0. Bit Hariç)", () => new Hafta10_Odev03());
//////////            Ekle(10, 4, "Bit Kaydırma (Shift)", () => new Hafta10_Odev04());
//////////        }

//////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
//////////        {
//////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
//////////        }

//////////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
//////////        public static string EtiketBul(int hafta, int no)
//////////        {
//////////            OdevBilgi b = Bul(hafta, no);
//////////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
//////////        }

//////////        public static OdevBilgi Bul(int hafta, int no)
//////////        {
//////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
//////////        }

//////////        public static int EklenenSayisi(int hafta)
//////////        {
//////////            return Liste.Count(o => o.Hafta == hafta);
//////////        }

//////////        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
//////////        public static int SlotSayisi(int hafta)
//////////        {
//////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
//////////            int plan;
//////////            if (!Planlanan.TryGetValue(hafta, out plan)) plan = 0;
//////////            if (plan > 0) return Math.Max(max, plan);
//////////            return Math.Max(4, max);
//////////        }
//////////    }
//////////}
////////#nullable disable
////////using System;
////////using System.Collections.Generic;
////////using System.Linq;
////////using System.Windows.Forms;

////////namespace GoruntuIslemeOdevleri
////////{
////////    public class OdevBilgi
////////    {
////////        public int Hafta;
////////        public int No;
////////        public string Baslik;
////////        public Func<UserControl> Olustur;
////////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
////////    }

////////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
////////    public static class OdevKayit
////////    {
////////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

////////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
////////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
////////        {
////////            { 1, 8 },
////////            { 2, 12 },
////////            { 3, 14 },
////////            { 4, 3 },
////////            { 5, 9 },
////////            { 6, 6 },
////////            { 7, 7 },
////////            { 8, 4 },
////////            { 9, 14 },
////////            { 10, 4 },
////////            { 11, 0 },
////////            { 12, 0 },
////////        };

////////        static OdevKayit()
////////        {
////////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
////////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

////////            // ── HAFTA 1 ──
////////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
////////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
////////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
////////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
////////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
////////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
////////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
////////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

////////            // ── HAFTA 2 ──
////////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
////////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
////////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
////////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
////////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
////////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
////////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
////////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
////////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
////////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
////////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
////////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

////////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
////////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
////////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
////////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
////////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
////////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
////////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
////////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
////////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
////////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
////////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
////////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
////////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
////////            Ekle(3, 14, "Eğme Formülleri (Tüm Yönler)", () => new Hafta03_EgmeFormulleri());

////////            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
////////            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
////////            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

////////            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
////////            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
////////            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
////////            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
////////            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
////////            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
////////            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
////////            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
////////            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");

////////            Ekle(6, 1, "Median ve Gauss ile Netleştirme", () => new Hafta06_Odev01());
////////            Ekle(6, 2, "Matris Boyutunun Netliğe Etkisi", () => new Hafta06_Odev02());
////////            Ekle(6, 3, "Normalizasyon", () => new Hafta06_Odev03());
////////            Ekle(6, 4, "Bölge: İç Net, Dış Bulanık (RadioButton)", () => new Hafta06_Odev04());
////////            Ekle(6, 5, "Sharpen Aracı (Fare ile Netleştirme)", () => new Hafta06_Odev05());
////////            Ekle(6, 6, "Bölge: Menülerle Otomatik Net/Bulanık", () => new Hafta06_Odev06());
////////            Ekle(7, 1, "5 Kenar Bulma Algoritması Karşılaştırması", () => new Hafta07_Odev01());
////////            Ekle(7, 2, "Compass Kenar + Açıya Göre Renklendirme", () => new Hafta07_Odev02());
////////            Ekle(7, 3, "Tüm Algoritmalar: En İyi Resim ve Neden", () => new Hafta07_Odev03());
////////            Ekle(7, 4, "Bölge Seçip Kenar Doğrultusu Bulma", () => new Hafta07_Odev04());
////////            Ekle(7, 5, "Parabolik Enterpolasyonla İnce Açı", () => new Hafta07_Odev05());
////////            Ekle(7, 6, "Matris Listesi (List<int[,]>) Programı", () => new Hafta07_Odev06());
////////            Ekle(7, 7, "Seam Carving (İçeriğe Duyarlı Küçültme)", () => new Hafta07_Arastirma01(), "Araştırma");
////////            Ekle(8, 1, "Bant Üzerinde Ceviz / Fındık Sayma", () => new Hafta08_Odev01());
////////            Ekle(8, 2, "Arka Planı Çıkarma (Kişi + Manzara)", () => new Hafta08_Odev02());
////////            Ekle(8, 3, "Tuz-Biber Şablonları ve Kenar Boşluğu Kapatma", () => new Hafta08_Odev03());
////////            Ekle(8, 4, "Para Sayma ve Yazı / Tura Tespiti", () => new Hafta08_Odev04());
////////            Ekle(9, 1, "Gece Görüş Kamerası (Değer Ekleme / Normalize)", () => new Hafta09_Odev01());
////////            Ekle(9, 2, "Arka Plan Çıkarmayla Yazı Okuma", () => new Hafta09_Odev02());
////////            Ekle(9, 3, "İki Resmi Toplama (Elle / Otomatik / Normalize)", () => new Hafta09_Odev03());
////////            Ekle(9, 4, "Konveyör Bant: Işığa Dayanıklı Siyah-Beyaz", () => new Hafta09_Odev04());
////////            Ekle(9, 5, "Hareket Sensörü: Kamera Ekseni Döndürme", () => new Hafta09_Odev05());
////////            Ekle(9, 6, "Ağaç mı İnsan mı? Hareketli Cisim Takibi", () => new Hafta09_Odev06());
////////            Ekle(9, 7, "Fabrika Kamerası: Işık Değişimine Dayanıklılık", () => new Hafta09_Odev07());
////////            Ekle(9, 8, "Çapraz ve Saydam Yazı Ekleme", () => new Hafta09_Odev08());
////////            Ekle(9, 9, "Gölgeli Yazıyı Okunur Yapma", () => new Hafta09_Odev09());
////////            Ekle(9, 10, "Fotokapan (Hareket + Otomatik Yakınlaştırma)", () => new Hafta09_Odev10());
////////            Ekle(9, 11, "Cam Yansımasını Kaldırma", () => new Hafta09_Odev11());
////////            Ekle(9, 12, "Küçük Hareketleri Eleyen Hareket Algılama", () => new Hafta09_Odev12());
////////            Ekle(9, 13, "Gamma Düzeltmesi ile Yazı Okuma", () => new Hafta09_Arastirma01(), "Araştırma 1");
////////            Ekle(9, 14, "Fourier, Logaritma, Histogram Eşitleme, Frekans Filtresi", () => new Hafta09_Arastirma02(), "Araştırma 2");
////////            Ekle(10, 1, "Mantıksal Operatörlerin Günlük Kullanımı", () => new Hafta10_Odev01());
////////            Ekle(10, 2, "Bit Düzlemi Çıkarma ve Ekleme", () => new Hafta10_Odev02());
////////            Ekle(10, 3, "Ters Bit Yansıtma (0. Bit Hariç)", () => new Hafta10_Odev03());
////////            Ekle(10, 4, "Bit Kaydırma (Shift)", () => new Hafta10_Odev04());
////////        }

////////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
////////        {
////////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
////////        }

////////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
////////        public static string EtiketBul(int hafta, int no)
////////        {
////////            OdevBilgi b = Bul(hafta, no);
////////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
////////        }

////////        public static OdevBilgi Bul(int hafta, int no)
////////        {
////////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
////////        }

////////        public static int EklenenSayisi(int hafta)
////////        {
////////            return Liste.Count(o => o.Hafta == hafta);
////////        }

////////        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
////////        public static int SlotSayisi(int hafta)
////////        {
////////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
////////            int plan;
////////            if (Planlanan.TryGetValue(hafta, out plan)) return Math.Max(max, plan);   // 0 yazılan haftada hiç kart gösterilmez
////////            return Math.Max(4, max);
////////        }
////////    }
////////}
//////#nullable disable
//////using System;
//////using System.Collections.Generic;
//////using System.Linq;
//////using System.Windows.Forms;

//////namespace GoruntuIslemeOdevleri
//////{
//////    public class OdevBilgi
//////    {
//////        public int Hafta;
//////        public int No;
//////        public string Baslik;
//////        public Func<UserControl> Olustur;
//////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
//////    }

//////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
//////    public static class OdevKayit
//////    {
//////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

//////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
//////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
//////        {
//////            { 1, 8 },
//////            { 2, 12 },
//////            { 3, 14 },
//////            { 4, 3 },
//////            { 5, 9 },
//////            { 6, 6 },
//////            { 7, 7 },
//////            { 8, 4 },
//////            { 9, 14 },
//////            { 10, 4 },
//////            { 11, 0 },
//////            { 12, 0 },
//////        };

//////        static OdevKayit()
//////        {
//////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
//////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

//////            // ── HAFTA 1 ──
//////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
//////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
//////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
//////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
//////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
//////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
//////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
//////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

//////            // ── HAFTA 2 ──
//////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
//////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
//////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
//////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
//////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
//////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
//////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
//////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
//////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
//////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
//////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
//////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

//////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
//////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
//////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
//////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
//////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
//////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
//////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
//////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
//////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
//////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
//////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
//////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
//////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
//////            Ekle(3, 14, "Eğme (Shearing) - Kenardan Sürükle: Formüller", () => new Hafta03_EgmeFormulleri(), "Ödev 14 (Formüller-Pdf içindeki)");

//////            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
//////            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
//////            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

//////            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
//////            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
//////            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
//////            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
//////            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
//////            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
//////            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
//////            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
//////            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");

//////            Ekle(6, 1, "Median ve Gauss ile Netleştirme", () => new Hafta06_Odev01());
//////            Ekle(6, 2, "Matris Boyutunun Netliğe Etkisi", () => new Hafta06_Odev02());
//////            Ekle(6, 3, "Normalizasyon", () => new Hafta06_Odev03());
//////            Ekle(6, 4, "Bölge: İç Net, Dış Bulanık (RadioButton)", () => new Hafta06_Odev04());
//////            Ekle(6, 5, "Sharpen Aracı (Fare ile Netleştirme)", () => new Hafta06_Odev05());
//////            Ekle(6, 6, "Bölge: Menülerle Otomatik Net/Bulanık", () => new Hafta06_Odev06());
//////            Ekle(7, 1, "5 Kenar Bulma Algoritması Karşılaştırması", () => new Hafta07_Odev01());
//////            Ekle(7, 2, "Compass Kenar + Açıya Göre Renklendirme", () => new Hafta07_Odev02());
//////            Ekle(7, 3, "Tüm Algoritmalar: En İyi Resim ve Neden", () => new Hafta07_Odev03());
//////            Ekle(7, 4, "Bölge Seçip Kenar Doğrultusu Bulma", () => new Hafta07_Odev04());
//////            Ekle(7, 5, "Parabolik Enterpolasyonla İnce Açı", () => new Hafta07_Odev05());
//////            Ekle(7, 6, "Matris Listesi (List<int[,]>) Programı", () => new Hafta07_Odev06());
//////            Ekle(7, 7, "Seam Carving (İçeriğe Duyarlı Küçültme)", () => new Hafta07_Arastirma01(), "Araştırma");
//////            Ekle(8, 1, "Bant Üzerinde Ceviz / Fındık Sayma", () => new Hafta08_Odev01());
//////            Ekle(8, 2, "Arka Planı Çıkarma (Kişi + Manzara)", () => new Hafta08_Odev02());
//////            Ekle(8, 3, "Tuz-Biber Şablonları ve Kenar Boşluğu Kapatma", () => new Hafta08_Odev03());
//////            Ekle(8, 4, "Para Sayma ve Yazı / Tura Tespiti", () => new Hafta08_Odev04());
//////            Ekle(9, 1, "Gece Görüş Kamerası (Değer Ekleme / Normalize)", () => new Hafta09_Odev01());
//////            Ekle(9, 2, "Arka Plan Çıkarmayla Yazı Okuma", () => new Hafta09_Odev02());
//////            Ekle(9, 3, "İki Resmi Toplama (Elle / Otomatik / Normalize)", () => new Hafta09_Odev03());
//////            Ekle(9, 4, "Konveyör Bant: Işığa Dayanıklı Siyah-Beyaz", () => new Hafta09_Odev04());
//////            Ekle(9, 5, "Hareket Sensörü: Kamera Ekseni Döndürme", () => new Hafta09_Odev05());
//////            Ekle(9, 6, "Ağaç mı İnsan mı? Hareketli Cisim Takibi", () => new Hafta09_Odev06());
//////            Ekle(9, 7, "Fabrika Kamerası: Işık Değişimine Dayanıklılık", () => new Hafta09_Odev07());
//////            Ekle(9, 8, "Çapraz ve Saydam Yazı Ekleme", () => new Hafta09_Odev08());
//////            Ekle(9, 9, "Gölgeli Yazıyı Okunur Yapma", () => new Hafta09_Odev09());
//////            Ekle(9, 10, "Fotokapan (Hareket + Otomatik Yakınlaştırma)", () => new Hafta09_Odev10());
//////            Ekle(9, 11, "Cam Yansımasını Kaldırma", () => new Hafta09_Odev11());
//////            Ekle(9, 12, "Küçük Hareketleri Eleyen Hareket Algılama", () => new Hafta09_Odev12());
//////            Ekle(9, 13, "Gamma Düzeltmesi ile Yazı Okuma", () => new Hafta09_Arastirma01(), "Araştırma 1");
//////            Ekle(9, 14, "Fourier, Logaritma, Histogram Eşitleme, Frekans Filtresi", () => new Hafta09_Arastirma02(), "Araştırma 2");
//////            Ekle(10, 1, "Mantıksal Operatörlerin Günlük Kullanımı", () => new Hafta10_Odev01());
//////            Ekle(10, 2, "Bit Düzlemi Çıkarma ve Ekleme", () => new Hafta10_Odev02());
//////            Ekle(10, 3, "Ters Bit Yansıtma (0. Bit Hariç)", () => new Hafta10_Odev03());
//////            Ekle(10, 4, "Bit Kaydırma (Shift)", () => new Hafta10_Odev04());
//////        }

//////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
//////        {
//////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
//////        }

//////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
//////        public static string EtiketBul(int hafta, int no)
//////        {
//////            OdevBilgi b = Bul(hafta, no);
//////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
//////        }

//////        public static OdevBilgi Bul(int hafta, int no)
//////        {
//////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
//////        }

//////        public static int EklenenSayisi(int hafta)
//////        {
//////            return Liste.Count(o => o.Hafta == hafta);
//////        }

//////        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
//////        public static int SlotSayisi(int hafta)
//////        {
//////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
//////            int plan;
//////            if (Planlanan.TryGetValue(hafta, out plan)) return Math.Max(max, plan);   // 0 yazılan haftada hiç kart gösterilmez
//////            return Math.Max(4, max);
//////        }
//////    }
//////}
////#nullable disable
////using System;
////using System.Collections.Generic;
////using System.Linq;
////using System.Windows.Forms;

////namespace GoruntuIslemeOdevleri
////{
////    public class OdevBilgi
////    {
////        public int Hafta;
////        public int No;
////        public string Baslik;
////        public Func<UserControl> Olustur;
////        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
////    }

////    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
////    public static class OdevKayit
////    {
////        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

////        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
////        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
////        {
////            { 1, 8 },
////            { 2, 12 },
////            { 3, 14 },
////            { 4, 3 },
////            { 5, 9 },
////            { 6, 6 },
////            { 7, 7 },
////            { 8, 4 },
////            { 9, 14 },
////            { 10, 4 },
////            { 11, 0 },
////            { 12, 0 },
////        };

////        static OdevKayit()
////        {
////            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
////            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

////            // ── HAFTA 1 ──
////            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
////            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
////            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
////            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
////            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
////            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
////            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
////            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

////            // ── HAFTA 2 ──
////            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
////            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
////            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
////            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
////            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
////            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
////            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
////            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
////            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
////            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
////            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
////            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

////            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
////            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
////            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
////            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
////            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
////            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
////            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
////            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
////            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
////            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
////            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
////            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
////            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
////            Ekle(3, 14, "Eğme (Shearing) - Kenardan Sürükle: Formüller", () => new Hafta03_EgmeFormulleri(), "Ödev 14 (Formüller-Pdf içindeki)");

////            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
////            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
////            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

////            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
////            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
////            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
////            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
////            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
////            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
////            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
////            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
////            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");

////            Ekle(6, 1, "Median ve Gauss ile Netleştirme", () => new Hafta06_Odev01());
////            Ekle(6, 2, "Matris Boyutunun Netliğe Etkisi", () => new Hafta06_Odev02());
////            Ekle(6, 3, "Normalizasyon", () => new Hafta06_Odev03());
////            Ekle(6, 4, "Bölge: İç Net, Dış Bulanık (RadioButton)", () => new Hafta06_Odev04());
////            Ekle(6, 5, "Sharpen Aracı (Fare ile Netleştirme)", () => new Hafta06_Odev05());
////            Ekle(6, 6, "Bölge: Menülerle Otomatik Net/Bulanık", () => new Hafta06_Odev06());
////            Ekle(7, 1, "5 Kenar Bulma Algoritması Karşılaştırması", () => new Hafta07_Odev01());
////            Ekle(7, 2, "Sobel / Compass ile Açıya Göre Renklendirme", () => new Hafta07_Odev02());
////            Ekle(7, 3, "Tüm Algoritmalar: En İyi Resim ve Neden", () => new Hafta07_Odev03());
////            Ekle(7, 4, "Bölge Seçip Kenar Doğrultusu Bulma", () => new Hafta07_Odev04());
////            Ekle(7, 5, "Düz Çizginin Açısı: Sobel (2 matris) / Compass (8 matris)", () => new Hafta07_Odev05());
////            Ekle(7, 6, "Matris Listesi (List<int[,]>) Programı", () => new Hafta07_Odev06());
////            Ekle(7, 7, "Seam Carving (İçeriğe Duyarlı Küçültme)", () => new Hafta07_Arastirma01(), "Araştırma");
////            Ekle(8, 1, "Bant Üzerinde Ceviz / Fındık Sayma", () => new Hafta08_Odev01());
////            Ekle(8, 2, "Arka Planı Çıkarma (Kişi + Manzara)", () => new Hafta08_Odev02());
////            Ekle(8, 3, "Tuz-Biber Şablonları ve Kenar Boşluğu Kapatma", () => new Hafta08_Odev03());
////            Ekle(8, 4, "Para Sayma ve Yazı / Tura Tespiti", () => new Hafta08_Odev04());
////            Ekle(9, 1, "Gece Görüş Kamerası (Değer Ekleme / Normalize)", () => new Hafta09_Odev01());
////            Ekle(9, 2, "Arka Plan Çıkarmayla Yazı Okuma", () => new Hafta09_Odev02());
////            Ekle(9, 3, "İki Resmi Toplama (Elle / Otomatik / Normalize)", () => new Hafta09_Odev03());
////            Ekle(9, 4, "Konveyör Bant: Işığa Dayanıklı Siyah-Beyaz", () => new Hafta09_Odev04());
////            Ekle(9, 5, "Hareket Sensörü: Kamera Ekseni Döndürme", () => new Hafta09_Odev05());
////            Ekle(9, 6, "Ağaç mı İnsan mı? Hareketli Cisim Takibi", () => new Hafta09_Odev06());
////            Ekle(9, 7, "Fabrika Kamerası: Işık Değişimine Dayanıklılık", () => new Hafta09_Odev07());
////            Ekle(9, 8, "Çapraz ve Saydam Yazı Ekleme", () => new Hafta09_Odev08());
////            Ekle(9, 9, "Gölgeli Yazıyı Okunur Yapma", () => new Hafta09_Odev09());
////            Ekle(9, 10, "Fotokapan (Hareket + Otomatik Yakınlaştırma)", () => new Hafta09_Odev10());
////            Ekle(9, 11, "Cam Yansımasını Kaldırma", () => new Hafta09_Odev11());
////            Ekle(9, 12, "Küçük Hareketleri Eleyen Hareket Algılama", () => new Hafta09_Odev12());
////            Ekle(9, 13, "Gamma Düzeltmesi ile Yazı Okuma", () => new Hafta09_Arastirma01(), "Araştırma 1");
////            Ekle(9, 14, "Fourier, Logaritma, Histogram Eşitleme, Frekans Filtresi", () => new Hafta09_Arastirma02(), "Araştırma 2");
////            Ekle(10, 1, "Mantıksal Operatörlerin Günlük Kullanımı", () => new Hafta10_Odev01());
////            Ekle(10, 2, "Bit Düzlemi Çıkarma ve Ekleme", () => new Hafta10_Odev02());
////            Ekle(10, 3, "Ters Bit Yansıtma (0. Bit Hariç)", () => new Hafta10_Odev03());
////            Ekle(10, 4, "Bit Kaydırma (Shift)", () => new Hafta10_Odev04());
////        }

////        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
////        {
////            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
////        }

////        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
////        public static string EtiketBul(int hafta, int no)
////        {
////            OdevBilgi b = Bul(hafta, no);
////            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
////        }

////        public static OdevBilgi Bul(int hafta, int no)
////        {
////            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
////        }

////        public static int EklenenSayisi(int hafta)
////        {
////            return Liste.Count(o => o.Hafta == hafta);
////        }

////        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
////        public static int SlotSayisi(int hafta)
////        {
////            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
////            int plan;
////            if (Planlanan.TryGetValue(hafta, out plan)) return Math.Max(max, plan);   // 0 yazılan haftada hiç kart gösterilmez
////            return Math.Max(4, max);
////        }
////    }
////}
//#nullable disable
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Windows.Forms;

//namespace GoruntuIslemeOdevleri
//{
//    public class OdevBilgi
//    {
//        public int Hafta;
//        public int No;
//        public string Baslik;
//        public Func<UserControl> Olustur;
//        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
//    }

//    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
//    public static class OdevKayit
//    {
//        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

//        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
//        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
//        {
//            { 1, 8 },
//            { 2, 12 },
//            { 3, 14 },
//            { 4, 3 },
//            { 5, 9 },
//            { 6, 6 },
//            { 7, 7 },
//            { 8, 4 },
//            { 9, 14 },
//            { 10, 4 },
//            { 11, 0 },
//            { 12, 1 },
//        };

//        static OdevKayit()
//        {
//            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
//            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

//            // ── HAFTA 1 ──
//            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
//            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
//            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
//            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
//            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
//            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
//            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
//            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

//            // ── HAFTA 2 ──
//            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
//            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
//            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
//            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
//            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
//            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
//            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
//            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
//            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
//            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
//            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
//            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

//            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
//            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
//            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
//            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
//            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
//            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
//            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
//            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
//            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
//            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
//            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
//            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
//            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
//            Ekle(3, 14, "Eğme (Shearing) - Kenardan Sürükle: Formüller", () => new Hafta03_EgmeFormulleri(), "Ödev 14 (Formüller-Pdf içindeki)");

//            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
//            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
//            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

//            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
//            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
//            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
//            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
//            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
//            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
//            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
//            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
//            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");

//            Ekle(6, 1, "Median ve Gauss ile Netleştirme", () => new Hafta06_Odev01());
//            Ekle(6, 2, "Matris Boyutunun Netliğe Etkisi", () => new Hafta06_Odev02());
//            Ekle(6, 3, "Normalizasyon", () => new Hafta06_Odev03());
//            Ekle(6, 4, "Bölge: İç Net, Dış Bulanık (RadioButton)", () => new Hafta06_Odev04());
//            Ekle(6, 5, "Sharpen Aracı (Fare ile Netleştirme)", () => new Hafta06_Odev05());
//            Ekle(6, 6, "Bölge: Menülerle Otomatik Net/Bulanık", () => new Hafta06_Odev06());
//            Ekle(7, 1, "5 Kenar Bulma Algoritması Karşılaştırması", () => new Hafta07_Odev01());
//            Ekle(7, 2, "Sobel / Compass ile Açıya Göre Renklendirme", () => new Hafta07_Odev02());
//            Ekle(7, 3, "Tüm Algoritmalar: En İyi Resim ve Neden", () => new Hafta07_Odev03());
//            Ekle(7, 4, "Bölge Seçip Kenar Doğrultusu Bulma", () => new Hafta07_Odev04());
//            Ekle(7, 5, "Düz Çizginin Açısı: Sobel (2 matris) / Compass (8 matris)", () => new Hafta07_Odev05());
//            Ekle(7, 6, "Matris Listesi (List<int[,]>) Programı", () => new Hafta07_Odev06());
//            Ekle(7, 7, "Seam Carving (İçeriğe Duyarlı Küçültme)", () => new Hafta07_Arastirma01(), "Araştırma");
//            Ekle(8, 1, "Bant Üzerinde Ceviz / Fındık Sayma", () => new Hafta08_Odev01());
//            Ekle(8, 2, "Arka Planı Çıkarma (Kişi + Manzara)", () => new Hafta08_Odev02());
//            Ekle(8, 3, "Tuz-Biber Şablonları ve Kenar Boşluğu Kapatma", () => new Hafta08_Odev03());
//            Ekle(8, 4, "Para Sayma ve Yazı / Tura Tespiti", () => new Hafta08_Odev04());
//            Ekle(9, 1, "Gece Görüş Kamerası (Değer Ekleme / Normalize)", () => new Hafta09_Odev01());
//            Ekle(9, 2, "Arka Plan Çıkarmayla Yazı Okuma", () => new Hafta09_Odev02());
//            Ekle(9, 3, "İki Resmi Toplama (Elle / Otomatik / Normalize)", () => new Hafta09_Odev03());
//            Ekle(9, 4, "Konveyör Bant: Işığa Dayanıklı Siyah-Beyaz", () => new Hafta09_Odev04());
//            Ekle(9, 5, "Hareket Sensörü: Kamera Ekseni Döndürme", () => new Hafta09_Odev05());
//            Ekle(9, 6, "Ağaç mı İnsan mı? Hareketli Cisim Takibi", () => new Hafta09_Odev06());
//            Ekle(9, 7, "Fabrika Kamerası: Işık Değişimine Dayanıklılık", () => new Hafta09_Odev07());
//            Ekle(9, 8, "Çapraz ve Saydam Yazı Ekleme", () => new Hafta09_Odev08());
//            Ekle(9, 9, "Gölgeli Yazıyı Okunur Yapma", () => new Hafta09_Odev09());
//            Ekle(9, 10, "Fotokapan (Hareket + Otomatik Yakınlaştırma)", () => new Hafta09_Odev10());
//            Ekle(9, 11, "Cam Yansımasını Kaldırma", () => new Hafta09_Odev11());
//            Ekle(9, 12, "Küçük Hareketleri Eleyen Hareket Algılama", () => new Hafta09_Odev12());
//            Ekle(9, 13, "Gamma Düzeltmesi ile Yazı Okuma", () => new Hafta09_Arastirma01(), "Araştırma 1");
//            Ekle(9, 14, "Fourier, Logaritma, Histogram Eşitleme, Frekans Filtresi", () => new Hafta09_Arastirma02(), "Araştırma 2");
//            Ekle(10, 1, "Mantıksal Operatörlerin Günlük Kullanımı", () => new Hafta10_Odev01());
//            Ekle(10, 2, "Bit Düzlemi Çıkarma ve Ekleme", () => new Hafta10_Odev02());
//            Ekle(10, 3, "Ters Bit Yansıtma (0. Bit Hariç)", () => new Hafta10_Odev03());
//            Ekle(10, 4, "Bit Kaydırma (Shift)", () => new Hafta10_Odev04());
//            Ekle(12, 1, "XOR Problemini Yapay Sinir Ağı ile Çözme", () => new Hafta12_Odev01());
//        }

//        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
//        {
//            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
//        }

//        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
//        public static string EtiketBul(int hafta, int no)
//        {
//            OdevBilgi b = Bul(hafta, no);
//            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
//        }

//        public static OdevBilgi Bul(int hafta, int no)
//        {
//            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
//        }

//        public static int EklenenSayisi(int hafta)
//        {
//            return Liste.Count(o => o.Hafta == hafta);
//        }

//        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
//        public static int SlotSayisi(int hafta)
//        {
//            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
//            int plan;
//            if (Planlanan.TryGetValue(hafta, out plan)) return Math.Max(max, plan);   // 0 yazılan haftada hiç kart gösterilmez
//            return Math.Max(4, max);
//        }
//    }
//}
#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    public class OdevBilgi
    {
        public int Hafta;
        public int No;
        public string Baslik;
        public Func<UserControl> Olustur;
        public string Etiket;       // boşsa "N. Ödev" yazılır (örn. "Araştırma 1")
    }

    // ───────────────────────── ÖDEV KAYIT DEFTERİ ─────────────────────────
    public static class OdevKayit
    {
        private static readonly List<OdevBilgi> Liste = new List<OdevBilgi>();

        // Her haftada toplam kaç ödev olduğu (henüz eklenmeyenler "Henüz eklenmedi" olarak görünür)
        private static readonly Dictionary<int, int> Planlanan = new Dictionary<int, int>
        {
            { 1, 8 },
            { 2, 12 },
            { 3, 16 },
            { 4, 3 },
            { 5, 9 },
            { 6, 6 },
            { 7, 7 },
            { 8, 4 },
            { 9, 14 },
            { 10, 4 },
            { 11, 0 },
            { 12, 1 },
        };

        static OdevKayit()
        {
            // ➜ YENİ ÖDEV EKLEMEK İÇİN SADECE BURAYA BİR SATIR EKLE:
            //   Ekle(hafta, ödevNo, "Başlık", () => new SinifAdi());

            // ── HAFTA 1 ──
            Ekle(1, 1, "Gri Ton Matrisi (0 - 255)", () => new Hafta01_Odev01());
            Ekle(1, 2, "Daire Matrisi", () => new Hafta01_Odev02());
            Ekle(1, 3, "Örnekleme ve Renk Yuvarlama", () => new Hafta01_Odev03());
            Ekle(1, 4, "Gri Mozaik", () => new Hafta01_Odev04());
            Ekle(1, 5, "Yapay Renklendirme (R00, 0G0, 00B)", () => new Hafta01_Odev05());
            Ekle(1, 6, "Bantların Gri Ton Gösterimi", () => new Hafta01_Odev06());
            Ekle(1, 7, "Yapay Renkli Görüntüler", () => new Hafta01_Odev07());
            Ekle(1, 8, "Gri Seviye (Bit) Azaltma", () => new Hafta01_Odev08());

            // ── HAFTA 2 ──
            Ekle(2, 1, "Parlaklık (Sürgü)", () => new Hafta02_Odev01());
            Ekle(2, 2, "Eşikleme (Gri ve Renkli)", () => new Hafta02_Odev02());
            Ekle(2, 3, "Histogram ile Resim Sıkıştırma", () => new Hafta02_Odev03());
            Ekle(2, 4, "Histogram ile Kontrast Arttırma", () => new Hafta02_Odev04());
            Ekle(2, 5, "Renkli Resimde Kontrast Arttırma", () => new Hafta02_Odev05());
            Ekle(2, 6, "Mouse ile Bölge Seçip Renk Değiştirme", () => new Hafta02_Odev06());
            Ekle(2, 7, "Renk Kanallarının Histogramları", () => new Hafta02_Odev07());
            Ekle(2, 8, "Siyah-Beyaz Resmi Renklendirme", () => new Hafta02_Odev08());
            Ekle(2, 9, "Gece Görüş Algoritması", () => new Hafta02_Odev09());
            Ekle(2, 10, "Kişiye Özel Renk Paleti", () => new Hafta02_Odev10());
            Ekle(2, 11, "24 Bit Resim 8 Bit Nasıl Saklanır?", () => new Hafta02_Arastirma01(), "Araştırma 1");
            Ekle(2, 12, "Gri Resim Renkliye Nasıl Dönüşür?", () => new Hafta02_Arastirma02(), "Araştırma 2");

            Ekle(3, 1, "Taşıma ve Aynalama Formülü", () => new Hafta03_Odev01());
            Ekle(3, 2, "Eğme (Shearing) - Kenardan Sürükle", () => new Hafta03_Odev02());
            Ekle(3, 3, "İki Noktalı Eksene Göre Aynalama", () => new Hafta03_Odev03());
            Ekle(3, 4, "Resim Büyütme ve Alias", () => new Hafta03_Odev04());
            Ekle(3, 5, "Resim Kırpma", () => new Hafta03_Odev05());
            Ekle(3, 6, "Belli Oranda Küçültme", () => new Hafta03_Odev06());
            Ekle(3, 7, "Tıklanan Nokta Etrafında Döndürme", () => new Hafta03_Odev07());
            Ekle(3, 8, "Mouse ile Ölçekleme", () => new Hafta03_Odev08());
            Ekle(3, 9, "Piksel Değiştirme / İnterpolasyon", () => new Hafta03_Odev09());
            Ekle(3, 10, "Mouse ile Döndürme", () => new Hafta03_Odev10());
            Ekle(3, 11, "Kaydırarak Döndürme (Açısız)", () => new Hafta03_Odev11());
            Ekle(3, 12, "Döndürme: Geometrik Dönüşüm (a) ve Kaydırma (b)", () => new Hafta03_Odev12());
            Ekle(3, 13, "Kırpma (Mouse Takip Eden Çizgi)", () => new Hafta03_Odev13());
            Ekle(3, 14, "Eğme (Shearing) - Kenardan Sürükle: Formüller", () => new Hafta03_EgmeFormulleri(), "Ödev 14 (Formüller-Pdf içindeki)");
            Ekle(3, 15, "Kaydırma ile Döndürme Arasındaki Bağlantı", () => new Hafta03_Arastirma01(), "Araştırma 1");
            Ekle(3, 16, "Alias Düzeltme Yapılsa da 30°'de Neden Boşluk Çıkar?", () => new Hafta03_Arastirma02(), "Araştırma 2");

            Ekle(4, 1, "Perspektif Alanı Mouse ile Seçme", () => new Hafta04_Odev01(), "Ödev 1");
            Ekle(4, 2, "Homojen Koordinatlara Neden İhtiyaç Var?", () => new Hafta04_Arastirma01(), "Araştırma 1");
            Ekle(4, 3, "Gauss-Jordan Yöntemi", () => new Hafta04_Arastirma02(), "Araştırma 2");

            Ekle(5, 1, "Mean / Median / Gauss Karşılaştırması", () => new Hafta05_Odev01());
            Ekle(5, 2, "Kendi Bulanıklaştırma Algoritmam", () => new Hafta05_Odev02());
            Ekle(5, 3, "Reklamı Buzlu Cama Çevirme", () => new Hafta05_Odev03());
            Ekle(5, 4, "Gauss'ta Standart Sapmanın Etkisi", () => new Hafta05_Odev04());
            Ekle(5, 5, "Bina Net, Arka Plan Bulanık", () => new Hafta05_Odev05());
            Ekle(5, 6, "Blur Aracı (Fare ile Bulanıklaştırma)", () => new Hafta05_Odev06());
            Ekle(5, 7, "En Çok Tekrar Eden Renk (Mode) Filtresi", () => new Hafta05_Odev07());
            Ekle(5, 8, "Piramit Şeklinde Çekirdek", () => new Hafta05_Odev08());
            Ekle(5, 9, "Eski mi, Değişmiş Pikseller mi?", () => new Hafta05_Arastirma01(), "Araştırma");

            Ekle(6, 1, "Median ve Gauss ile Netleştirme", () => new Hafta06_Odev01());
            Ekle(6, 2, "Matris Boyutunun Netliğe Etkisi", () => new Hafta06_Odev02());
            Ekle(6, 3, "Normalizasyon", () => new Hafta06_Odev03());
            Ekle(6, 4, "Bölge: İç Net, Dış Bulanık (RadioButton)", () => new Hafta06_Odev04());
            Ekle(6, 5, "Sharpen Aracı (Fare ile Netleştirme)", () => new Hafta06_Odev05());
            Ekle(6, 6, "Bölge: Menülerle Otomatik Net/Bulanık", () => new Hafta06_Odev06());
            Ekle(7, 1, "5 Kenar Bulma Algoritması Karşılaştırması", () => new Hafta07_Odev01());
            Ekle(7, 2, "Sobel / Compass ile Açıya Göre Renklendirme", () => new Hafta07_Odev02());
            Ekle(7, 3, "Tüm Algoritmalar: En İyi Resim ve Neden", () => new Hafta07_Odev03());
            Ekle(7, 4, "Bölge Seçip Kenar Doğrultusu Bulma", () => new Hafta07_Odev04());
            Ekle(7, 5, "Düz Çizginin Açısı: Sobel (2 matris) / Compass (8 matris)", () => new Hafta07_Odev05());
            Ekle(7, 6, "Matris Listesi (List<int[,]>) Programı", () => new Hafta07_Odev06());
            Ekle(7, 7, "Seam Carving (İçeriğe Duyarlı Küçültme)", () => new Hafta07_Arastirma01(), "Araştırma");
            Ekle(8, 1, "Bant Üzerinde Ceviz / Fındık Sayma", () => new Hafta08_Odev01());
            Ekle(8, 2, "Arka Planı Çıkarma (Kişi + Manzara)", () => new Hafta08_Odev02());
            Ekle(8, 3, "Tuz-Biber Şablonları ve Kenar Boşluğu Kapatma", () => new Hafta08_Odev03());
            Ekle(8, 4, "Para Sayma ve Yazı / Tura Tespiti", () => new Hafta08_Odev04());
            Ekle(9, 1, "Gece Görüş Kamerası (Değer Ekleme / Normalize)", () => new Hafta09_Odev01());
            Ekle(9, 2, "Arka Plan Çıkarmayla Yazı Okuma", () => new Hafta09_Odev02());
            Ekle(9, 3, "İki Resmi Toplama (Elle / Otomatik / Normalize)", () => new Hafta09_Odev03());
            Ekle(9, 4, "Konveyör Bant: Işığa Dayanıklı Siyah-Beyaz", () => new Hafta09_Odev04());
            Ekle(9, 5, "Hareket Sensörü: Kamera Ekseni Döndürme", () => new Hafta09_Odev05());
            Ekle(9, 6, "Ağaç mı İnsan mı? Hareketli Cisim Takibi", () => new Hafta09_Odev06());
            Ekle(9, 7, "Fabrika Kamerası: Işık Değişimine Dayanıklılık", () => new Hafta09_Odev07());
            Ekle(9, 8, "Çapraz ve Saydam Yazı Ekleme", () => new Hafta09_Odev08());
            Ekle(9, 9, "Gölgeli Yazıyı Okunur Yapma", () => new Hafta09_Odev09());
            Ekle(9, 10, "Fotokapan (Hareket + Otomatik Yakınlaştırma)", () => new Hafta09_Odev10());
            Ekle(9, 11, "Cam Yansımasını Kaldırma", () => new Hafta09_Odev11());
            Ekle(9, 12, "Küçük Hareketleri Eleyen Hareket Algılama", () => new Hafta09_Odev12());
            Ekle(9, 13, "Gamma Düzeltmesi ile Yazı Okuma", () => new Hafta09_Arastirma01(), "Araştırma 1");
            Ekle(9, 14, "Fourier, Logaritma, Histogram Eşitleme, Frekans Filtresi", () => new Hafta09_Arastirma02(), "Araştırma 2");
            Ekle(10, 1, "Mantıksal Operatörlerin Günlük Kullanımı", () => new Hafta10_Odev01());
            Ekle(10, 2, "Bit Düzlemi Çıkarma ve Ekleme", () => new Hafta10_Odev02());
            Ekle(10, 3, "Ters Bit Yansıtma (0. Bit Hariç)", () => new Hafta10_Odev03());
            Ekle(10, 4, "Bit Kaydırma (Shift)", () => new Hafta10_Odev04());
            Ekle(12, 1, "XOR Problemini Yapay Sinir Ağı ile Çözme", () => new Hafta12_Odev01());
        }

        private static void Ekle(int hafta, int no, string baslik, Func<UserControl> olustur, string etiket = null)
        {
            Liste.Add(new OdevBilgi { Hafta = hafta, No = no, Baslik = baslik, Olustur = olustur, Etiket = etiket });
        }

        // Kartta ve üstteki yolda görünen ad: "3. Ödev" ya da "Araştırma 1"
        public static string EtiketBul(int hafta, int no)
        {
            OdevBilgi b = Bul(hafta, no);
            return (b != null && !string.IsNullOrEmpty(b.Etiket)) ? b.Etiket : no + ". Ödev";
        }

        public static OdevBilgi Bul(int hafta, int no)
        {
            return Liste.FirstOrDefault(o => o.Hafta == hafta && o.No == no);
        }

        public static int EklenenSayisi(int hafta)
        {
            return Liste.Count(o => o.Hafta == hafta);
        }

        // Planlanan sayı belirtilmişse tam o kadar slot gösterilir (ör. Hafta 4: 3). Belirtilmemiş haftalarda en az 4 slot gösterilir.
        public static int SlotSayisi(int hafta)
        {
            int max = Liste.Where(o => o.Hafta == hafta).Select(o => o.No).DefaultIfEmpty(0).Max();
            int plan;
            if (Planlanan.TryGetValue(hafta, out plan)) return Math.Max(max, plan);   // 0 yazılan haftada hiç kart gösterilmez
            return Math.Max(4, max);
        }
    }
}