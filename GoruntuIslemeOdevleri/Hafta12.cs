#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ═════════════════════════ XOR İÇİN 2-2-1 YAPAY SİNİR AĞI (slayttaki örnek: Öztemel, YSA) ═════════════════════════
    // Giriş katmanı: Ç1, Ç2 ve Eşik değeri 1 (sabit 1).  Ara katman: Ç4, Ç5 ve Eşik değeri 2 (sabit 1).  Çıkış: Ç7.
    // Ağırlıklar (slayttaki adlarla):  A11, A21, A31 → Ç4'e;  A12, A22, A32 → Ç5'e;  A41, A51, A61 → Ç7'ye.
    public class XorAg
    {
        public double[,] Ah = new double[3, 2];   // Ah[i, j]: i. girişten (Ç1, Ç2, eşik1) j. ara hücreye (Ç4, Ç5) ağırlık
        public double[] Ao = new double[3];       // ara katmandan (Ç4, Ç5, eşik2) çıkışa
        public double[,] dAh = new double[3, 2];  // bir önceki ağırlık değişimi (momentum için)
        public double[] dAo = new double[3];
        public double Lambda = 0.5, Alfa = 0.8;

        // Forward sonuçları
        public double Net1, Net2, C4, C5, Net3, C7;

        public static double F(double net) { return 1.0 / (1.0 + Math.Exp(-net)); }

        public void SlaytAgirliklari()
        {
            Ah[0, 0] = 0.129952; Ah[1, 0] = -0.923123; Ah[2, 0] = 0.341232;       // A11, A21, A31
            Ah[0, 1] = 0.570345; Ah[1, 1] = -0.328932; Ah[2, 1] = -0.115223;      // A12, A22, A32
            Ao[0] = 0.164732; Ao[1] = 0.752621; Ao[2] = -0.993423;                 // A41, A51, A61
            Sifirla();
        }

        public void Rastgele(Random r)
        {
            for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) Ah[i, j] = r.NextDouble() * 2 - 1;
            for (int k = 0; k < 3; k++) Ao[k] = r.NextDouble() * 2 - 1;
            Sifirla();
        }

        private void Sifirla() { Array.Clear(dAh, 0, dAh.Length); Array.Clear(dAo, 0, dAo.Length); }

        public double Ileri(double g1, double g2)
        {
            Net1 = g1 * Ah[0, 0] + g2 * Ah[1, 0] + 1 * Ah[2, 0];
            Net2 = g1 * Ah[0, 1] + g2 * Ah[1, 1] + 1 * Ah[2, 1];
            C4 = F(Net1); C5 = F(Net2);
            Net3 = C4 * Ao[0] + C5 * Ao[1] + 1 * Ao[2];
            C7 = F(Net3);
            return C7;
        }

        /// <summary>Bir örnek için ileri + geri hesaplama ve ağırlık güncelleme. Hata = beklenen − çıktı.</summary>
        public double Egit(double g1, double g2, double hedef, StringBuilder log)
        {
            Ileri(g1, g2);
            double E = hedef - C7;
            double dm = C7 * (1 - C7) * E;                              // çıkış katmanı değişim miktarı
            double[] giris = { g1, g2, 1 }, ara = { C4, C5, 1 };
            double[] eskiAo = (double[])Ao.Clone();
            double[] d = { C4 * (1 - C4) * dm * eskiAo[0], C5 * (1 - C5) * dm * eskiAo[1] };   // ara katman değişim miktarları (eski A ile)

            double[] yeniDAo = new double[3]; double[,] yeniDAh = new double[3, 2];
            for (int k = 0; k < 3; k++) yeniDAo[k] = Lambda * dm * ara[k] + Alfa * dAo[k];
            for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) yeniDAh[i, j] = Lambda * d[j] * giris[i] + Alfa * dAh[i, j];

            if (log != null)
            {
                string[] ad = { "A41", "A51", "A61" };
                log.AppendLine("GERİYE DOĞRU HESAPLAMA");
                log.AppendLine(string.Format("  Hata E = beklenen − çıktı = {0} − {1:0.000000} = {2:0.000000}", hedef, C7, E));
                log.AppendLine(string.Format("  Çıkış değişim miktarı = Ç7·(1−Ç7)·E = {0:0.000000}·(1−{0:0.000000})·({1:0.000000}) = {2:0.000000}", C7, E, dm));
                log.AppendLine("  Ara katman ↔ çıkış ağırlıkları:  ΔA = λ·değişim·Çönceki + α·ΔA(t−1)");
                for (int k = 0; k < 3; k++)
                    log.AppendLine(string.Format("    Δ{0} = {1}·({2:0.000000})·{3:0.000000} + {4}·{5:0.000000} = {6:0.000000}   →  {0} = {7:0.000000} + ({6:0.000000}) = {8:0.000000}",
                        ad[k], Lambda, dm, ara[k], Alfa, dAo[k], yeniDAo[k], Ao[k], Ao[k] + yeniDAo[k]));
                log.AppendLine("  Ara katmandaki değişim miktarları:  δ = Ç·(1−Ç)·δ_çıkış·A_eski");
                log.AppendLine(string.Format("    δ4 = {0:0.000000}·(1−{0:0.000000})·({1:0.000000})·{2:0.000000} = {3:0.000000}", C4, dm, eskiAo[0], d[0]));
                log.AppendLine(string.Format("    δ5 = {0:0.000000}·(1−{0:0.000000})·({1:0.000000})·{2:0.000000} = {3:0.000000}", C5, dm, eskiAo[1], d[1]));
                log.AppendLine("  Giriş ↔ ara katman ağırlıkları:");
                string[,] an = { { "A11", "A12" }, { "A21", "A22" }, { "A31", "A32" } };
                for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++)
                        log.AppendLine(string.Format("    Δ{0} = {1}·({2:0.000000})·{3} + {4}·{5:0.000000} = {6:0.000000}   →  {0} = {7:0.000000} + ({6:0.000000}) = {8:0.000000}",
                            an[i, j], Lambda, d[j], giris[i], Alfa, dAh[i, j], yeniDAh[i, j], Ah[i, j], Ah[i, j] + yeniDAh[i, j]));
            }
            for (int k = 0; k < 3; k++) { Ao[k] += yeniDAo[k]; dAo[k] = yeniDAo[k]; }
            for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) { Ah[i, j] += yeniDAh[i, j]; dAh[i, j] = yeniDAh[i, j]; }
            return E;
        }
    }

    // ═════════════════════════ HAFTA 12 - ÖDEV 1 (XOR PROBLEMİNİ YAPAY SİNİR AĞI İLE ÇÖZME) ═════════════════════════
    public class Hafta12_Odev01 : Hafta05Taban
    {
        private static readonly double[,] Veri = { { 0, 0, 0 }, { 0, 1, 1 }, { 1, 0, 1 }, { 1, 1, 0 } };
        private readonly XorAg ag = new XorAg();
        private readonly PixelBox picAg = new PixelBox(), picHata = new PixelBox();
        private readonly RichTextBox metin = MetinKutusu();
        private readonly NumericUpDown nudLam = Ondalik(0.5m), nudAlfa = Ondalik(0.8m);
        private NumericUpDown nudTur, nudG1, nudG2;
        private readonly List<double> hataGecmisi = new List<double>();
        private int tur;
        private readonly Random rnd = new Random();

        private static NumericUpDown Ondalik(decimal v)
        {
            return new NumericUpDown { DecimalPlaces = 2, Increment = 0.05m, Minimum = 0.01m, Maximum = 2m, Value = v, Width = 70, Font = Theme.F(11f), Margin = new Padding(0, 7, 14, 6) };
        }

        public Hafta12_Odev01()
        {
            AddLabel("Öğrenme λ:", 90); Bar.Controls.Add(nudLam);
            AddLabel("Momentum α:", 105); Bar.Controls.Add(nudAlfa);
            AddLabel("Giriş Ç1:", 70); nudG1 = AddNumeric(0, 1, 0, 50);
            AddLabel("Ç2:", 35); nudG2 = AddNumeric(0, 1, 0, 50);
            AddButton("Slayt Ağırlıkları", (s, e) => Baslat(false), 150);
            AddButton("Rastgele Ağırlık", (s, e) => Baslat(true), 150);
            AddButton("1 İterasyon (adım adım)", (s, e) => Adim(), 200);
            AddLabel("Tur:", 40); nudTur = AddNumeric(100, 200000, 20000, 90);
            AddButton("Eğit (4 örnek)", (s, e) => Egit(), 130);

            TableLayoutPanel t = Izgara(2, 2, 52f, 48f);
            t.Controls.Add(Kart("Ağ yapısı: 2 giriş + eşik → 2 ara hücre + eşik → 1 çıkış (ağırlıklar ve son hesaplanan Ç değerleri)", picAg, null), 0, 0);
            Panel sag = Kart("Çözüm adımları ve XOR sonucu", metin, null);
            t.Controls.Add(sag, 1, 0); t.SetRowSpan(sag, 2);
            t.Controls.Add(Kart("Hata grafiği (ortalama kare hata)", picHata, null), 0, 1);
            t.ColumnStyles[0].Width = 50; t.ColumnStyles[1].Width = 50;
            Build(t);
            Baslat(false);
        }

        private void Baslat(bool rastgele)
        {
            ag.Lambda = (double)nudLam.Value; ag.Alfa = (double)nudAlfa.Value;
            if (rastgele) ag.Rastgele(rnd); else ag.SlaytAgirliklari();
            hataGecmisi.Clear(); tur = 0;
            ag.Ileri(0, 0);
            Cizim(0, 0);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("XOR PROBLEMİ (YSA)   λ = " + ag.Lambda + ",  α = " + ag.Alfa + ",  F(NET) = 1 / (1 + e^−NET)");
            sb.AppendLine(rastgele ? "Başlangıç ağırlıkları rastgele alındı." : "Başlangıç ağırlıkları slayttakiyle aynı (Öztemel örneği).");
            sb.AppendLine();
            sb.AppendLine("• \"1 İterasyon (adım adım)\": seçilen giriş için ileri + geri hesaplamayı tüm sayılarla gösterir (slayttaki gibi giriş 0,0 → beklenen 0).");
            sb.AppendLine("• \"Eğit (4 örnek)\": 4 XOR örneğini tur tur eğitir, hata grafiği çizilir.");
            metin.Text = sb.ToString();
            SetImage(picHata, null);
            Info.Text = "Ağ hazır. Önce adım adım bir iterasyon, sonra tam eğitim deneyin.";
        }

        private double Hedef(int g1, int g2) { return g1 ^ g2; }

        private void Adim()
        {
            ag.Lambda = (double)nudLam.Value; ag.Alfa = (double)nudAlfa.Value;
            int g1 = (int)nudG1.Value, g2 = (int)nudG2.Value; double hedef = Hedef(g1, g2);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("İTERASYON {0}:  giriş ({1}, {2}),  beklenen çıktı = {3}", ++tur, g1, g2, hedef));
            sb.AppendLine();
            sb.AppendLine("İLERİYE DOĞRU HESAPLAMA");
            double Ah11 = ag.Ah[0, 0], Ah21 = ag.Ah[1, 0], Ah31 = ag.Ah[2, 0], Ah12 = ag.Ah[0, 1], Ah22 = ag.Ah[1, 1], Ah32 = ag.Ah[2, 1];
            ag.Ileri(g1, g2);
            sb.AppendLine(string.Format("  Giriş katmanı çıkışları: Ç1 = {0}, Ç2 = {1}, eşik değeri 1 = 1", g1, g2));
            sb.AppendLine(string.Format("  NET1 = Ç1·A11 + Ç2·A21 + 1·A31 = {0}·({1:0.000000}) + {2}·({3:0.000000}) + 1·({4:0.000000}) = {5:0.000000}", g1, Ah11, g2, Ah21, Ah31, ag.Net1));
            sb.AppendLine(string.Format("  NET2 = Ç1·A12 + Ç2·A22 + 1·A32 = {0}·({1:0.000000}) + {2}·({3:0.000000}) + 1·({4:0.000000}) = {5:0.000000}", g1, Ah12, g2, Ah22, Ah32, ag.Net2));
            sb.AppendLine(string.Format("  Ç4 = F(NET1) = 1/(1+e^−({0:0.000000})) = {1:0.000000}", ag.Net1, ag.C4));
            sb.AppendLine(string.Format("  Ç5 = F(NET2) = 1/(1+e^−({0:0.000000})) = {1:0.000000}", ag.Net2, ag.C5));
            sb.AppendLine(string.Format("  NET3 = Ç4·A41 + Ç5·A51 + 1·A61 = {0:0.000000}·({1:0.000000}) + {2:0.000000}·({3:0.000000}) + 1·({4:0.000000}) = {5:0.000000}", ag.C4, ag.Ao[0], ag.C5, ag.Ao[1], ag.Ao[2], ag.Net3));
            sb.AppendLine(string.Format("  Ç7 = F(NET3) = {0:0.000000}   (ağın çıktısı)", ag.C7));
            sb.AppendLine();
            ag.Egit(g1, g2, hedef, sb);
            sb.AppendLine();
            ag.Ileri(g1, g2);
            sb.AppendLine(string.Format("Güncellemeden sonra aynı girişle yeni çıktı: {0:0.000000}  (beklenen {1}) — hata azaldı.", ag.C7, hedef));
            metin.Text = sb.ToString();
            Cizim(g1, g2);
            Info.Text = "Bir iterasyon tamamlandı, ağırlıklar güncellendi (slayttaki birinci iterasyon).";
        }

        private void Egit()
        {
            ag.Lambda = (double)nudLam.Value; ag.Alfa = (double)nudAlfa.Value;
            int tekrar = (int)nudTur.Value; int ilk = tur;
            Cursor.Current = Cursors.WaitCursor;
            double enBuyuk = 1; int bitis = -1;
            for (int t = 0; t < tekrar; t++)
            {
                double top = 0; enBuyuk = 0;
                for (int k = 0; k < 4; k++)
                {
                    double e = ag.Egit(Veri[k, 0], Veri[k, 1], Veri[k, 2], null);
                    top += e * e;
                }
                tur++; hataGecmisi.Add(top / 4);
                enBuyuk = 0; for (int k = 0; k < 4; k++) enBuyuk = Math.Max(enBuyuk, Math.Abs(Veri[k, 2] - ag.Ileri(Veri[k, 0], Veri[k, 1])));
                if (enBuyuk < 0.1) { bitis = tur; break; }
            }
            Cursor.Current = Cursors.Default;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("EĞİTİM:  λ = {0},  α = {1},  {2} tur çalıştı{3}", ag.Lambda, ag.Alfa, tur - ilk, bitis > 0 ? " (tüm çıktılar beklenene 0,1 kadar yaklaşınca durdu)" : " (en büyük hata hâlâ " + enBuyuk.ToString("0.000") + ")"));
            sb.AppendLine(string.Format("Son ortalama kare hata: {0:0.000000}", hataGecmisi[hataGecmisi.Count - 1]));
            sb.AppendLine();
            sb.AppendLine("XOR TABLOSU (ağın verdiği çıktı):");
            sb.AppendLine("   Ç1  Ç2   beklenen   ağın çıktısı   yuvarlanmış");
            bool dogru = true;
            for (int k = 0; k < 4; k++)
            {
                double c = ag.Ileri(Veri[k, 0], Veri[k, 1]); int yuv = c >= 0.5 ? 1 : 0; if (yuv != (int)Veri[k, 2]) dogru = false;
                sb.AppendLine(string.Format("   {0}   {1}      {2}         {3:0.0000}          {4}", Veri[k, 0], Veri[k, 1], Veri[k, 2], c, yuv));
            }
            sb.AppendLine();
            sb.AppendLine(dogru ? "SONUÇ: Ağ XOR problemini doğru çözdü." : "SONUÇ: Ağ henüz XOR'u çözemedi: turu artırın ya da \"Rastgele Ağırlık\" ile yeniden deneyin (ağ yerel bir çözümde takılmış olabilir).");
            sb.AppendLine();
            sb.AppendLine("Eğitilmiş ağırlıklar:");
            sb.AppendLine(string.Format("  A11={0:0.0000}  A21={1:0.0000}  A31={2:0.0000}", ag.Ah[0, 0], ag.Ah[1, 0], ag.Ah[2, 0]));
            sb.AppendLine(string.Format("  A12={0:0.0000}  A22={1:0.0000}  A32={2:0.0000}", ag.Ah[0, 1], ag.Ah[1, 1], ag.Ah[2, 1]));
            sb.AppendLine(string.Format("  A41={0:0.0000}  A51={1:0.0000}  A61={2:0.0000}", ag.Ao[0], ag.Ao[1], ag.Ao[2]));
            metin.Text = sb.ToString();
            Cizim((int)nudG1.Value, (int)nudG2.Value);
            HataCiz();
            Info.Text = dogru ? "Eğitim bitti: XOR doğru çözüldü." : "Eğitim bitti ama XOR tam çözülmedi; tur sayısını artırın veya ağırlıkları değiştirin.";
        }

        private void HataCiz()
        {
            int w = 640, h = 260; Bitmap bm = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(bm))
            using (Font f = Theme.F(9f))
            {
                g.Clear(Color.White); g.SmoothingMode = SmoothingMode.AntiAlias;
                int x0 = 55, y0 = 15, x1 = w - 15, y1 = h - 35;
                g.DrawRectangle(Pens.Gray, x0, y0, x1 - x0, y1 - y0);
                int n = hataGecmisi.Count; if (n < 2) { SetImage(picHata, bm); return; }
                double mx = 0; foreach (double v in hataGecmisi) mx = Math.Max(mx, v); if (mx <= 0) mx = 1;
                List<PointF> p = new List<PointF>();
                int adim = Math.Max(1, n / 600);
                for (int i = 0; i < n; i += adim) p.Add(new PointF(x0 + (x1 - x0) * (float)i / (n - 1), y1 - (y1 - y0) * (float)(hataGecmisi[i] / mx)));
                if (p.Count > 1) using (Pen pen = new Pen(Color.FromArgb(220, 60, 40), 2)) g.DrawLines(pen, p.ToArray());
                g.DrawString(mx.ToString("0.000"), f, Brushes.Black, 2, y0 - 4); g.DrawString("0", f, Brushes.Black, 38, y1 - 8);
                g.DrawString("tur: 1 … " + n, f, Brushes.Black, x0, y1 + 6);
                g.DrawString("ortalama kare hata", f, Brushes.Black, x0 + 200, y1 + 6);
            }
            SetImage(picHata, bm);
        }

        private void Cizim(int g1, int g2)
        {
            int w = 700, h = 360; Bitmap bm = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(bm))
            using (Font f = Theme.F(9f)) using (Font fb = Theme.F(10f, FontStyle.Bold))
            {
                g.Clear(Color.White); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                PointF[] gi = { new PointF(80, 70), new PointF(80, 170), new PointF(80, 280) };       // Ç1, Ç2, eşik1
                PointF[] ar = { new PointF(350, 100), new PointF(350, 200), new PointF(350, 300) };   // Ç4, Ç5, eşik2
                PointF cik = new PointF(620, 160);
                string[,] an = { { "A11", "A12" }, { "A21", "A22" }, { "A31", "A32" } };
                Color[] renk = { Color.FromArgb(60, 100, 200), Color.FromArgb(200, 90, 40) };
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 2; j++)
                    {
                        using (Pen p = new Pen(renk[j], 1.5f)) g.DrawLine(p, gi[i].X + 22, gi[i].Y, ar[j].X - 22, ar[j].Y);
                        float t = j == 0 ? 0.30f : 0.62f;
                        float lx = gi[i].X + 22 + (ar[j].X - gi[i].X - 44) * t, ly = gi[i].Y + (ar[j].Y - gi[i].Y) * t;
                        Yaz(g, f, an[i, j] + "=" + ag.Ah[i, j].ToString("0.000"), lx, ly - 7, renk[j]);
                    }
                string[] ao = { "A41", "A51", "A61" };
                for (int k = 0; k < 3; k++)
                {
                    using (Pen p = new Pen(Color.FromArgb(70, 140, 70), 1.5f)) g.DrawLine(p, ar[k].X + 22, ar[k].Y, cik.X - 22, cik.Y);
                    float t = 0.45f; float lx = ar[k].X + 22 + (cik.X - ar[k].X - 44) * t, ly = ar[k].Y + (cik.Y - ar[k].Y) * t;
                    Yaz(g, f, ao[k] + "=" + ag.Ao[k].ToString("0.000"), lx, ly - 7, Color.FromArgb(40, 110, 40));
                }
                Dugum(g, fb, gi[0], "Ç1", g1.ToString()); Dugum(g, fb, gi[1], "Ç2", g2.ToString()); Dugum(g, fb, gi[2], "Eşik1", "1");
                Dugum(g, fb, ar[0], "Ç4", ag.C4.ToString("0.000")); Dugum(g, fb, ar[1], "Ç5", ag.C5.ToString("0.000")); Dugum(g, fb, ar[2], "Eşik2", "1");
                Dugum(g, fb, cik, "Ç7", ag.C7.ToString("0.000"));
                g.DrawString("NET1=" + ag.Net1.ToString("0.000"), f, Brushes.DimGray, ar[0].X - 30, ar[0].Y - 42);
                g.DrawString("NET2=" + ag.Net2.ToString("0.000"), f, Brushes.DimGray, ar[1].X - 30, ar[1].Y + 26);
                g.DrawString("NET3=" + ag.Net3.ToString("0.000"), f, Brushes.DimGray, cik.X - 40, cik.Y - 44);
                g.DrawString("Giriş katmanı", fb, Brushes.Black, 30, 330); g.DrawString("Ara katman", fb, Brushes.Black, 300, 335); g.DrawString("Çıkış katmanı", fb, Brushes.Black, 565, 215);
            }
            SetImage(picAg, bm);
        }

        private static void Yaz(Graphics g, Font f, string s, float x, float y, Color c)
        {
            SizeF sz = g.MeasureString(s, f);
            g.FillRectangle(Brushes.White, x - 2, y, sz.Width, sz.Height);
            using (SolidBrush b = new SolidBrush(c)) g.DrawString(s, f, b, x, y);
        }

        private static void Dugum(Graphics g, Font f, PointF c, string ad, string deger)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 240, 250))) g.FillEllipse(b, c.X - 22, c.Y - 22, 44, 44);
            g.DrawEllipse(Pens.SlateGray, c.X - 22, c.Y - 22, 44, 44);
            StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(ad, f, Brushes.Black, new RectangleF(c.X - 26, c.Y - 18, 52, 18), sf);
            g.DrawString(deger, f, Brushes.DarkRed, new RectangleF(c.X - 26, c.Y, 52, 18), sf);
        }
    }
}
