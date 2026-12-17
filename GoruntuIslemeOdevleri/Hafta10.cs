#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ BİT / MANTIKSAL OPERATÖR YARDIMCILARI ═════════════════════════
    // Piksel dizisi: B, G, R, A (her piksel 4 bayt).
    public static class Bit
    {
        public static byte[] Kopya(byte[] s) { return (byte[])s.Clone(); }

        /// <summary>Renkli ya da gri (B=G=R=gri) kaynak üretir.</summary>
        public static byte[] Kaynak(byte[] s, bool gri)
        {
            byte[] r = Kopya(s);
            for (int i = 0; i < r.Length; i += 4)
            {
                if (gri) { byte g = (byte)(0.114 * s[i] + 0.587 * s[i + 1] + 0.299 * s[i + 2] + 0.5); r[i] = r[i + 1] = r[i + 2] = g; }
                r[i + 3] = 255;
            }
            return r;
        }

        /// <summary>Her kanala f(değer) uygular.</summary>
        public static byte[] Uygula(byte[] s, Func<int, int> f)
        {
            int[] lut = new int[256]; for (int i = 0; i < 256; i++) lut[i] = Math.Max(0, Math.Min(255, f(i)));
            byte[] r = new byte[s.Length];
            for (int i = 0; i < s.Length; i += 4) { r[i] = (byte)lut[s[i]]; r[i + 1] = (byte)lut[s[i + 1]]; r[i + 2] = (byte)lut[s[i + 2]]; r[i + 3] = 255; }
            return r;
        }

        /// <summary>İki resme kanal kanal f(a, b) uygular.</summary>
        public static byte[] Iki(byte[] a, byte[] b, Func<int, int, int> f)
        {
            byte[] r = new byte[a.Length];
            for (int i = 0; i < a.Length; i += 4)
            {
                for (int k = 0; k < 3; k++) r[i + k] = (byte)Math.Max(0, Math.Min(255, f(a[i + k], b[i + k])));
                r[i + 3] = 255;
            }
            return r;
        }

        /// <summary>k. bit düzlemi. agirlikli=false: 0/255, true: bit·2^k.</summary>
        public static byte[] Duzlem(byte[] s, int k, bool agirlikli)
        {
            return Uygula(s, v => ((v >> k) & 1) == 0 ? 0 : (agirlikli ? (1 << k) : 255));
        }

        public static string Ikili(int v) { return Convert.ToString(v & 255, 2).PadLeft(8, '0'); }

        public static long Say(byte[] a, Func<int, bool> f)
        {
            long n = 0; for (int i = 0; i < a.Length; i += 4) { if (f(a[i]) || f(a[i + 1]) || f(a[i + 2])) n++; }
            return n;
        }

        public static bool Esit(byte[] a, byte[] b)
        {
            for (int i = 0; i < a.Length; i++) { if ((i & 3) == 3) continue; if (a[i] != b[i]) return false; }
            return true;
        }

        public static byte[] Bayt(Bitmap b, out int w, out int h) { return ImageTools.GetBytes(b, out w, out h); }

        // ── LSB gizli mesaj: 32 bit uzunluk + UTF-8 bayt'lar; her pikselin B,G,R kanalının en düşük bitine yazılır ──
        public static int Kapasite(int w, int h) { return Math.Max(0, (w * h * 3 - 32) / 8); }

        public static byte[] Gom(byte[] src, string mesaj, int w, int h, out int yazilan)
        {
            byte[] veri = Encoding.UTF8.GetBytes(mesaj); int kap = Kapasite(w, h);
            if (veri.Length > kap) { byte[] kes = new byte[kap]; Array.Copy(veri, kes, kap); veri = kes; }
            yazilan = veri.Length;
            byte[] r = Kopya(src); long bitNo = 0;
            Action<int> yaz = bit =>
            {
                long px = bitNo / 3; int kn = (int)(bitNo % 3); long idx = px * 4 + kn;
                r[idx] = (byte)((r[idx] & 0xFE) | (bit & 1));     // AND ile en düşük biti sil, OR ile yeni biti koy
                bitNo++;
            };
            for (int i = 31; i >= 0; i--) yaz((veri.Length >> i) & 1);
            foreach (byte b in veri) for (int i = 7; i >= 0; i--) yaz((b >> i) & 1);
            return r;
        }

        public static string Cikar(byte[] src, int w, int h)
        {
            long bitNo = 0;
            Func<int> oku = () => { long px = bitNo / 3; int kn = (int)(bitNo % 3); bitNo++; return src[px * 4 + kn] & 1; };
            int len = 0; for (int i = 0; i < 32; i++) len = (len << 1) | oku();
            if (len < 0 || len > Kapasite(w, h)) return "(Bu resimde gizli mesaj bulunamadı)";
            byte[] veri = new byte[len];
            for (int j = 0; j < len; j++) { int b = 0; for (int i = 0; i < 8; i++) b = (b << 1) | oku(); veri[j] = (byte)b; }
            return Encoding.UTF8.GetString(veri);
        }
    }

    // ═════════════════════════ ORTAK TABAN: resim yükle + 2x2/3x2 kart ═════════════════════════
    public abstract class Hafta10Taban : Hafta05Taban
    {
        protected byte[] Orj; protected int W, H;
        protected readonly ComboBox CbRenk;

        protected Hafta10Taban()
        {
            AddButton("Resim Yükle", (s, e) => ResimYukle(), 120);
            AddLabel("Kanal:", 55); CbRenk = AddCombo2(new[] { "Gri", "Renkli (kanal kanal)" }, 0, 170);
            CbRenk.SelectedIndexChanged += (s, e) => Hesapla();
        }

        protected void ResimYukle()
        {
            byte[] b; int w, h; Bitmap bm = Sec(800, out b, out w, out h);
            if (bm == null) return; bm.Dispose();
            Orj = b; W = w; H = h; Yuklendi(); Hesapla();
        }

        protected virtual void Yuklendi() { }
        protected abstract void Hesapla();
        protected byte[] Kaynak() { return Orj == null ? null : Bit.Kaynak(Orj, CbRenk.SelectedIndex == 0); }
        protected void Goster(PixelBox pb, byte[] s) { SetImage(pb, ImageTools.FromBytes(s, W, H)); }
    }

    // ═════════════════════════ HAFTA 10 - ÖDEV 1 (MANTIKSAL OPERATÖRLERİN GÜNLÜK HAYATTA KULLANIMI) ═════════════════════════
    public class Hafta10_Odev01 : Hafta10Taban
    {
        private readonly PixelBox pA = new PixelBox(), pB = new PixelBox(), pS = new PixelBox(), pD = new PixelBox();
        private readonly ComboBox cbUyg;
        private readonly TextBox txt = new TextBox { Text = "Merhaba! Bu mesaj resmin içinde gizli.", Width = 300, Font = Theme.F(10.5f), Margin = new Padding(0, 10, 10, 6) };
        private readonly RichTextBox metin = MetinKutusu();
        private readonly Label capA, capB, capS, capD;
        private byte[] bUser; private int bw, bh;

        public Hafta10_Odev01()
        {
            AddLabel("Uygulama:", 80);
            cbUyg = AddCombo2(new[] { "AND – Maskeyle bölge kesme (vesikalık)", "OR – Logo / filigran ekleme", "XOR – Resim şifreleme ve çözme", "AND + OR – Resme gizli mesaj saklama (LSB)" }, 0, 380);
            AddButton("Elle B Resmi Seç", (s, e) => BSec(), 150);
            AddLabel("Mesaj:", 55); Bar.Controls.Add(txt);
            cbUyg.SelectedIndexChanged += (s, e) => Hesapla(); txt.TextChanged += (s, e) => { if (cbUyg.SelectedIndex == 3) Hesapla(); };

            TableLayoutPanel t = Izgara(3, 2, 70f, 30f);
            t.Controls.Add(Kart("A", pA, null, out capA), 0, 0);
            t.Controls.Add(Kart("B", pB, null, out capB), 1, 0);
            t.Controls.Add(Kart("Sonuç", pS, null, out capS), 2, 0);
            Panel p1 = Kart("Ters / çözme işlemi", pD, null, out capD); t.Controls.Add(p1, 0, 1);
            Panel p2 = Kart("Açıklama", metin, null); t.Controls.Add(p2, 1, 1); t.SetColumnSpan(p2, 2);
            Build(t);
            Info.Text = "Resim yükleyin, uygulamayı seçin. B resmi otomatik üretilir; isterseniz \"Elle B Resmi Seç\" ile kendi resminizi kullanın.";
            metin.Text = "Mantıksal operatörler günlük hayatta resimlerle şöyle kullanılır:\nAND  → maske: yalnız beyaz (1) olan yerler geçer; vesikalık / bölge kesme, arka plan silme.\nOR   → birleştirme: iki resmin parlak yerleri toplanır; logo ve filigran ekleme.\nXOR  → aynı anahtarla iki kez uygulanınca orijinal geri gelir (A xor B xor B = A); şifreleme ve değişiklik bulma.\nAND + OR → en düşük biti (LSB) AND 0xFE ile silip OR ile mesaj biti koymak; gözle fark edilmeyen gizli mesaj (steganografi).";
        }

        private void BSec()
        {
            if (Orj == null) { Info.Text = "Önce A resmini yükleyin."; return; }
            byte[] b; int w, h; Bitmap bm = Sec(800, out b, out w, out h);
            if (bm == null) return; bm.Dispose(); bUser = b; bw = w; bh = h; Hesapla();
        }

        // B resmini A boyutuna getirir
        private byte[] BUser()
        {
            if (bUser == null) return null;
            if (bw == W && bh == H) return Bit.Kaynak(bUser, CbRenk.SelectedIndex == 0);
            using (Bitmap kk = ImageTools.FromBytes(bUser, bw, bh))
            using (Bitmap yy = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(yy)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(kk, 0, 0, W, H); }
                int w2, h2; return Bit.Kaynak(ImageTools.GetBytes(yy, out w2, out h2), CbRenk.SelectedIndex == 0);
            }
        }

        private byte[] OtoB(int mod)
        {
            using (Bitmap bm = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bm))
                {
                    g.SmoothingMode = SmoothingMode.None;
                    if (mod == 0)
                    {   // beyaz elips (yüz bölgesi) siyah zeminde
                        g.Clear(Color.Black); g.FillEllipse(Brushes.White, W * 0.22f, H * 0.1f, W * 0.56f, H * 0.8f);
                    }
                    else if (mod == 1)
                    {   // sağ alta beyaz logo
                        g.Clear(Color.Black); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
                        using (Font f = new Font("Segoe UI", Math.Max(10f, W / 12f), FontStyle.Bold, GraphicsUnit.Pixel))
                        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Far })
                            g.DrawString("© SENA", f, Brushes.White, new RectangleF(0, 0, W - 10, H - 6), sf);
                    }
                }
                int w, h; byte[] r = ImageTools.GetBytes(bm, out w, out h);
                if (mod == 2)
                {   // sözde-rastgele anahtar resmi
                    Random rnd = new Random(2024);
                    for (int i = 0; i < r.Length; i += 4) { r[i] = (byte)rnd.Next(256); r[i + 1] = (byte)rnd.Next(256); r[i + 2] = (byte)rnd.Next(256); r[i + 3] = 255; }
                }
                return Bit.Kaynak(r, CbRenk.SelectedIndex == 0);
            }
        }

        protected override void Hesapla()
        {
            if (Orj == null) return;
            int m = cbUyg.SelectedIndex; byte[] a = Kaynak();
            byte[] b = m == 3 ? null : (BUser() ?? OtoB(m));
            byte[] s, d = null;
            if (m == 0)
            {
                s = Bit.Iki(a, b, (x, y) => x & y); d = Bit.Iki(a, b, (x, y) => x & (~y & 255));
                capA.Text = "A: resim"; capB.Text = "B: maske (beyaz = 1, siyah = 0)"; capS.Text = "A AND B → yalnız maske içi"; capD.Text = "A AND (NOT B) → maske dışı";
                Info.Text = "AND: maske 255 (11111111) olan pikseller aynen geçer, 0 olan pikseller silinir.  Geçen piksel: " + Bit.Say(b, v => v > 127).ToString("N0");
            }
            else if (m == 1)
            {
                s = Bit.Iki(a, b, (x, y) => x | y);
                d = Bit.Iki(Bit.Iki(a, b, (x, y) => y > 0 ? 0 : x), b, (x, y) => x | y);
                capA.Text = "A: resim"; capB.Text = "B: logo (beyaz yazı)"; capS.Text = "A OR B → logo eklendi"; capD.Text = "(A AND NOT maske) OR B → temiz logo";
                Info.Text = "OR: iki resmin parlak bitleri birleşir. Parlak zeminde logo kaybolabilir; sağdaki yöntem önce logo yerini siler (AND), sonra yazar (OR).";
            }
            else if (m == 2)
            {
                s = Bit.Iki(a, b, (x, y) => x ^ y); d = Bit.Iki(s, b, (x, y) => x ^ y);
                capA.Text = "A: orijinal resim"; capB.Text = "B: anahtar (rastgele gürültü)"; capS.Text = "A XOR B → şifreli resim"; capD.Text = "Şifreli XOR B → çözülmüş resim";
                Info.Text = "XOR: (A xor B) xor B = A.  Çözülen resim orijinalle birebir aynı mı?  " + (Bit.Esit(a, d) ? "EVET (0 piksel fark)" : "HAYIR");
            }
            else
            {
                int yz; s = Bit.Gom(a, txt.Text, W, H, out yz);
                b = Bit.Uygula(s, v => (v & 1) * 255);                         // sonucun LSB düzlemi
                d = Bit.Iki(a, s, (x, y) => Math.Abs(x - y) * 255);           // fark (1 seviyeyi 255'e büyüt)
                capA.Text = "A: orijinal resim"; capB.Text = "Sonucun en düşük bit (LSB) düzlemi"; capS.Text = "Mesaj gömülmüş resim"; capD.Text = "Fark (×255 büyütülmüş)";
                string geri = Bit.Cikar(s, W, H);
                Info.Text = string.Format("Gömülen: {0} bayt (kapasite {1:N0})  |  Çıkarılan mesaj: \"{2}\"  |  Piksel başına en çok 1 seviye değişir, gözle fark edilmez.", yz, Bit.Kapasite(W, H), geri);
            }
            Goster(pA, a); if (m == 3) SetImage(pB, ImageTools.FromBytes(b, W, H)); else Goster(pB, b); Goster(pS, s); Goster(pD, d);
        }
    }

    // ═════════════════════════ HAFTA 10 - ÖDEV 2 (BİT DÜZLEMİ ÇIKARMA / EKLEME) ═════════════════════════
    public class Hafta10_Odev02 : Hafta10Taban
    {
        private readonly PixelBox pO = new PixelBox(), pA = new PixelBox(), pB = new PixelBox(), pT = new PixelBox(), pC1 = new PixelBox(), pC2 = new PixelBox();
        private readonly NumericUpDown nA, nB; private readonly ComboBox cbTur;
        private readonly Label capA, capB, capT, capC1, capC2;

        public Hafta10_Odev02()
        {
            AddLabel("Resim 1 bit:", 90); nA = AddNumeric(0, 7, 0, 60);
            AddLabel("Resim 2 bit:", 90); nB = AddNumeric(0, 7, 5, 60);
            AddLabel("Gösterim:", 70); cbTur = AddCombo2(new[] { "İkili: bit 1 → 255", "Ağırlıklı: bit 1 → 2^k" }, 0, 190);
            nA.ValueChanged += (s, e) => Hesapla(); nB.ValueChanged += (s, e) => Hesapla(); cbTur.SelectedIndexChanged += (s, e) => Hesapla();
            TableLayoutPanel t = Izgara(3, 2);
            t.Controls.Add(Kart("Orijinal", pO, null), 0, 0);
            t.Controls.Add(Kart("0. bit resmi", pA, null, out capA), 1, 0);
            t.Controls.Add(Kart("5. bit resmi", pB, null, out capB), 2, 0);
            t.Controls.Add(Kart("Toplama", pT, null, out capT), 0, 1);
            t.Controls.Add(Kart("1. − 2.", pC1, null, out capC1), 1, 1);
            t.Controls.Add(Kart("2. − 1.", pC2, null, out capC2), 2, 1);
            Build(t);
            Info.Text = "Resim yükleyin. Varsayılan: 0. bit resmi ile 5. bit resmi arasında toplama ve çıkarma. Bit numarası ders notlarındaki gibi soldan sayılır: 0. bit = en anlamlı bit (128), 7. bit = en düşük bit (1).";
        }

        protected override void Hesapla()
        {
            if (Orj == null) return;
            int k1 = (int)nA.Value, k2 = (int)nB.Value; bool ag = cbTur.SelectedIndex == 1;
            byte[] g = Kaynak(), a = Bit.Duzlem(g, 7 - k1, ag), b = Bit.Duzlem(g, 7 - k2, ag);     // slayttaki gibi: 0. bit = ikili sayının EN SOLDAKİ (en anlamlı, 128) biti
            byte[] top = Bit.Iki(a, b, (x, y) => x + y), c1 = Bit.Iki(a, b, (x, y) => x - y), c2 = Bit.Iki(a, b, (x, y) => y - x);
            Goster(pO, g); Goster(pA, a); Goster(pB, b); Goster(pT, top); Goster(pC1, c1); Goster(pC2, c2);
            capA.Text = k1 + ". bit resmi (değeri " + (1 << (7 - k1)) + ")"; capB.Text = k2 + ". bit resmi (değeri " + (1 << (7 - k2)) + ")";
            capT.Text = k1 + ". bit + " + k2 + ". bit (255'te kırpılır)"; capC1.Text = k1 + ". bit − " + k2 + ". bit (0'da kırpılır)"; capC2.Text = k2 + ". bit − " + k1 + ". bit (0'da kırpılır)";
            int n = W * H;
            Info.Text = string.Format("Bit {0} = 1 olan: %{1:0.0}   |   Bit {2} = 1 olan: %{3:0.0}   |   Toplam sonucunda beyaz: %{4:0.0}   |   Çıkarma 1−2 sonucunda beyaz: %{5:0.0}   |   2−1: %{6:0.0}",
                k1, 100.0 * Bit.Say(a, v => v > 0) / n, k2, 100.0 * Bit.Say(b, v => v > 0) / n, 100.0 * Bit.Say(top, v => v > 0) / n, 100.0 * Bit.Say(c1, v => v > 0) / n, 100.0 * Bit.Say(c2, v => v > 0) / n);
        }
    }

    // ═════════════════════════ HAFTA 10 - ÖDEV 3 (TERS BİT YANSITMA) ═════════════════════════
    public class Hafta10_Odev03 : Hafta10Taban
    {
        private readonly PixelBox pO = new PixelBox(), pN = new PixelBox(), pT = new PixelBox(), pK = new PixelBox();
        private readonly CheckBox[] cb = new CheckBox[8]; private readonly CheckBox chNorm;
        private readonly Label capN, capT, capK; private bool kilit;

        public Hafta10_Odev03()
        {
            AddLabel("Yansıtılacak bitler:", 140);
            for (int k = 7; k >= 0; k--)
            {
                CheckBox c = new CheckBox { Text = "bit " + k + " (" + (1 << (7 - k)) + ")", AutoSize = true, Font = Theme.F(10f), Margin = new Padding(0, 14, 8, 6), Checked = k == 0 };
                c.CheckedChanged += (s, e) => { if (!kilit) Hesapla(); }; cb[k] = c; Bar.Controls.Add(c);
            }
            AddButton("Yalnız 0. bit (normal)", (s, e) => Onayar(0x80), 170);
            AddButton("0. bit hariç hepsi (ters)", (s, e) => Onayar(0x7F), 190);
            chNorm = new CheckBox { Text = "Seçili bit resmini parlaklaştır (görünürlük)", Checked = true, AutoSize = true, Font = Theme.F(10f), Margin = new Padding(0, 14, 8, 6) };
            chNorm.CheckedChanged += (s, e) => Hesapla(); Bar.Controls.Add(chNorm);
            TableLayoutPanel t = Izgara(2, 2);
            t.Controls.Add(Kart("Orijinal", pO, null), 0, 0);
            t.Controls.Add(Kart("Normal", pN, null, out capN), 1, 0);
            t.Controls.Add(Kart("Tersi", pT, null, out capT), 0, 1);
            t.Controls.Add(Kart("Kontrol", pK, null, out capK), 1, 1);
            Build(t);
            Info.Text = "Resim yükleyin. Normalde yalnız 0. bit yansıtılır (diğerleri atılır); tersinde 0. bit atılır, diğer yedi bit yansıtılır. (Bit numarası soldan: 0. bit = 128, 7. bit = 1.)";
        }

        private void Onayar(int mask) { kilit = true; for (int k = 0; k < 8; k++) cb[k].Checked = ((mask >> (7 - k)) & 1) == 1; kilit = false; Hesapla(); }

        protected override void Hesapla()
        {
            if (Orj == null) return;
            int mask = 0; for (int k = 0; k < 8; k++) if (cb[k].Checked) mask |= 1 << (7 - k);      // 0. bit = soldaki (128) bit
            int ters = ~mask & 255;
            byte[] g = Kaynak();
            byte[] n = Bit.Uygula(g, v => { int r = v & mask; return chNorm.Checked && mask > 0 ? r * 255 / mask : r; });
            byte[] t = Bit.Uygula(g, v => v & ters);
            byte[] k2 = Bit.Iki(Bit.Uygula(g, v => v & mask), t, (x, y) => x | y);   // normal | ters = orijinal
            Goster(pO, g); Goster(pN, n); Goster(pT, t); Goster(pK, k2);
            capN.Text = "Normal: yansıtılan maske " + Bit.Ikili(mask) + " (AND)";
            capT.Text = "Tersi: yansıtılan maske " + Bit.Ikili(ters) + " (AND)";
            capK.Text = "Normal OR Tersi = Orijinal?  " + (Bit.Esit(g, k2) ? "EVET" : "HAYIR");
            double ps = Psnr(g, t);
            Info.Text = string.Format("Maske {0} (ondalık {1}); tersi {2} (ondalık {3}).  Tersi resmin orijinale benzerliği: PSNR = {4}  (0. bit en anlamlı bit olduğu için atılırsa parlaklık 128 seviye kayar ve resim koyulaşır; yine de kalan 7 bit resmin detayını taşır. Normal resim ise yalnızca 0. bit düzlemidir, siyah-beyaz görünür).",
                Bit.Ikili(mask), mask, Bit.Ikili(ters), ters, double.IsInfinity(ps) ? "∞" : ps.ToString("0.00") + " dB");
        }

        private static double Psnr(byte[] a, byte[] b)
        {
            double s = 0; long n = 0;
            for (int i = 0; i < a.Length; i++) { if ((i & 3) == 3) continue; double d = a[i] - b[i]; s += d * d; n++; }
            if (s == 0) return double.PositiveInfinity; return 10 * Math.Log10(255.0 * 255.0 / (s / n));
        }
    }

    // ═════════════════════════ HAFTA 10 - ÖDEV 4 (BİT KAYDIRMA) ═════════════════════════
    public class Hafta10_Odev04 : Hafta10Taban
    {
        private readonly PixelBox pO = new PixelBox(), pL = new PixelBox(), pR = new PixelBox(), pRl = new PixelBox(), pRr = new PixelBox(), pLs = new PixelBox();
        private readonly SurguSatir srN = new SurguSatir("Kaydırma miktarı n (bit)", 0, 7, 1);
        private readonly Label capL, capR, capRl, capRr, capLs;

        public Hafta10_Odev04()
        {
            srN.Degisti += (s, e) => Hesapla();
            TableLayoutPanel t = Izgara(3, 3, 44f, 44f, 12f);
            t.Controls.Add(Kart("Orijinal", pO, null), 0, 0);
            t.Controls.Add(Kart("Sola kaydır", pL, null, out capL), 1, 0);
            t.Controls.Add(Kart("Sağa kaydır", pR, null, out capR), 2, 0);
            t.Controls.Add(Kart("Sola dairesel", pRl, null, out capRl), 0, 1);
            t.Controls.Add(Kart("Sağa dairesel", pRr, null, out capRr), 1, 1);
            t.Controls.Add(Kart("Sola kaydır + doygun", pLs, null, out capLs), 2, 1);
            Panel p = Kart("Kaydırma miktarı", srN, null); t.Controls.Add(p, 0, 2); t.SetColumnSpan(p, 3);
            Build(t);
            Info.Text = "Resim yükleyin ve kaydırma miktarını (n) sürgüyle değiştirin.";
        }

        protected override void Hesapla()
        {
            if (Orj == null) return;
            int n = srN.Deger; byte[] g = Kaynak();
            byte[] l = Bit.Uygula(g, v => (v << n) & 255), r = Bit.Uygula(g, v => v >> n);
            byte[] rl = Bit.Uygula(g, v => ((v << n) | (v >> (8 - n))) & 255), rr = Bit.Uygula(g, v => ((v >> n) | (v << (8 - n))) & 255);
            byte[] ls = Bit.Uygula(g, v => Math.Min(255, v << n));
            Goster(pO, g); Goster(pL, l); Goster(pR, r); Goster(pRl, rl); Goster(pRr, rr); Goster(pLs, ls);
            capL.Text = "v << " + n + "  (8 bit, taşan bitler atılır)"; capR.Text = "v >> " + n + "  (÷ " + (1 << n) + ", parlaklık azalır)";
            capRl.Text = "Sola dairesel (ROL " + n + ")"; capRr.Text = "Sağa dairesel (ROR " + n + ")"; capLs.Text = "v << " + n + "  (255'te kırpılır, × " + (1 << n) + ")";
            int ornek = 0b10110101;
            Info.Text = string.Format("Örnek v = {0} ({1}):  << {2} → {3} ({4})  |  >> {2} → {5} ({6})  |  ROL → {7} ({8})",
                ornek, Bit.Ikili(ornek), n, (ornek << n) & 255, Bit.Ikili((ornek << n) & 255), ornek >> n, Bit.Ikili(ornek >> n),
                ((ornek << n) | (ornek >> (8 - n))) & 255, Bit.Ikili(((ornek << n) | (ornek >> (8 - n))) & 255));
        }
    }
}
