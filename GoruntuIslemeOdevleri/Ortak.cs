//using System;
//using System.Collections.Generic;
//using System.Drawing;
//using System.Drawing.Drawing2D;
//using System.Drawing.Imaging;
//using System.Runtime.InteropServices;
//using System.Windows.Forms;

//namespace GoruntuIslemeOdevleri
//{
//    // ───────────────────────── PİKSEL NET GÖSTEREN PICTUREBOX ─────────────────────────
//    // Küçük resimleri büyütürken bulanıklaştırmaz, pikselleri keskin gösterir.
//    public class PixelBox : PictureBox
//    {
//        public PixelBox()
//        {
//            SizeMode = PictureBoxSizeMode.Zoom;
//            BackColor = Color.FromArgb(248, 250, 252);
//            BorderStyle = BorderStyle.FixedSingle;
//        }

//        protected override void OnPaint(PaintEventArgs pe)
//        {
//            pe.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
//            pe.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
//            base.OnPaint(pe);
//        }

//        /// <summary>Fare konumunu (Zoom modunda) resim içindeki piksel koordinatına çevirir.</summary>
//        public bool TryGetImagePoint(Point p, out int ix, out int iy)
//        {
//            ix = -1; iy = -1;
//            if (Image == null) return false;

//            float s = Math.Min((float)ClientSize.Width / Image.Width, (float)ClientSize.Height / Image.Height);
//            if (s <= 0) return false;
//            float w = Image.Width * s, h = Image.Height * s;
//            float ox = (ClientSize.Width - w) / 2f, oy = (ClientSize.Height - h) / 2f;
//            float fx = (p.X - ox) / s, fy = (p.Y - oy) / s;

//            if (fx < 0 || fy < 0 || fx >= Image.Width || fy >= Image.Height) return false;
//            ix = (int)fx; iy = (int)fy;
//            return true;
//        }
//    }

//    // ───────────────────────── GÖRÜNTÜ İŞLEME YARDIMCILARI ─────────────────────────
//    // Tüm piksel işlemleri LockBits ile yapılır (GetPixel/SetPixel'den çok daha hızlı).
//    // Byte dizisi sırası: B, G, R, A  (her piksel 4 byte)
//    public static class ImageTools
//    {
//        public static byte[] GetBytes(Bitmap bmp, out int w, out int h)
//        {
//            w = bmp.Width; h = bmp.Height;
//            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
//            byte[] bytes = new byte[w * h * 4];
//            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
//            bmp.UnlockBits(data);
//            return bytes;
//        }

//        public static Bitmap FromBytes(byte[] bytes, int w, int h)
//        {
//            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
//            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
//            Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
//            bmp.UnlockBits(data);
//            return bmp;
//        }

//        /// <summary>Dosya seçtirir. width/height verilirse o boyuta ölçekler. İptal edilirse null döner.</summary>
//        public static Bitmap LoadBitmap(int width = 0, int height = 0)
//        {
//            using (var dlg = new OpenFileDialog())
//            {
//                dlg.Filter = "Resimler|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff|Tüm dosyalar|*.*";
//                if (dlg.ShowDialog() != DialogResult.OK) return null;

//                using (var tmp = new Bitmap(dlg.FileName))
//                {
//                    int w = width > 0 ? width : tmp.Width;
//                    int h = height > 0 ? height : tmp.Height;
//                    var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
//                    using (var g = Graphics.FromImage(bmp))
//                    {
//                        g.Clear(Color.White);
//                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
//                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
//                        g.DrawImage(tmp, new Rectangle(0, 0, w, h));
//                    }
//                    return bmp;
//                }
//            }
//        }

//        /// <summary>Renkli resmi gri seviyeye çevirir (0.299R + 0.587G + 0.114B).</summary>
//        public static Bitmap ToGray(Bitmap src)
//        {
//            int w, h;
//            byte[] d = GetBytes(src, out w, out h);
//            for (int i = 0; i < d.Length; i += 4)
//            {
//                byte g = (byte)(0.299 * d[i + 2] + 0.587 * d[i + 1] + 0.114 * d[i]);
//                d[i] = d[i + 1] = d[i + 2] = g;
//                d[i + 3] = 255;
//            }
//            return FromBytes(d, w, h);
//        }

//        /// <summary>Her k. pikseli alarak yeni (küçük) resim oluşturur.</summary>
//        public static Bitmap Sample(Bitmap src, int k)
//        {
//            int w, h;
//            byte[] d = GetBytes(src, out w, out h);
//            int nw = (w + k - 1) / k, nh = (h + k - 1) / k;
//            byte[] o = new byte[nw * nh * 4];
//            for (int y = 0; y < nh; y++)
//            {
//                for (int x = 0; x < nw; x++)
//                {
//                    int si = ((y * k) * w + (x * k)) * 4;
//                    int di = (y * nw + x) * 4;
//                    o[di] = d[si]; o[di + 1] = d[si + 1]; o[di + 2] = d[si + 2]; o[di + 3] = 255;
//                }
//            }
//            return FromBytes(o, nw, nh);
//        }

//        private static byte RoundTo(int v, int step)
//        {
//            int r = (v + step / 2) / step * step;   // en yakın katına yuvarla (63 -> 60)
//            return (byte)Math.Min(255, r);
//        }

//        /// <summary>Her renk kanalını (R,G,B) en yakın "step" katına yuvarlar.</summary>
//        public static Bitmap Quantize(Bitmap src, int step, out int uniqueColors)
//        {
//            int w, h;
//            byte[] d = GetBytes(src, out w, out h);
//            var set = new HashSet<int>();
//            for (int i = 0; i < d.Length; i += 4)
//            {
//                d[i] = RoundTo(d[i], step);
//                d[i + 1] = RoundTo(d[i + 1], step);
//                d[i + 2] = RoundTo(d[i + 2], step);
//                d[i + 3] = 255;
//                set.Add(d[i] | (d[i + 1] << 8) | (d[i + 2] << 16));
//            }
//            uniqueColors = set.Count;
//            return FromBytes(d, w, h);
//        }

//        public static int CountColors(Bitmap src)
//        {
//            int w, h;
//            byte[] d = GetBytes(src, out w, out h);
//            var set = new HashSet<int>();
//            for (int i = 0; i < d.Length; i += 4)
//                set.Add(d[i] | (d[i + 1] << 8) | (d[i + 2] << 16));
//            return set.Count;
//        }

//        /// <summary>Gri resmi kxk bloklara böler, her bloğun ortalamasından yeni (küçük) resim üretir.</summary>
//        public static Bitmap GrayMosaic(Bitmap gray, int k, out byte[,] values)
//        {
//            int w, h;
//            byte[] d = GetBytes(gray, out w, out h);
//            int nw = (w + k - 1) / k, nh = (h + k - 1) / k;
//            values = new byte[nh, nw];
//            byte[] o = new byte[nw * nh * 4];

//            for (int by = 0; by < nh; by++)
//            {
//                for (int bx = 0; bx < nw; bx++)
//                {
//                    int sum = 0, cnt = 0;
//                    for (int y = by * k; y < Math.Min(h, (by + 1) * k); y++)
//                        for (int x = bx * k; x < Math.Min(w, (bx + 1) * k); x++)
//                        {
//                            sum += d[(y * w + x) * 4];
//                            cnt++;
//                        }
//                    byte avg = (byte)Math.Round((double)sum / cnt);
//                    values[by, bx] = avg;
//                    int idx = (by * nw + bx) * 4;
//                    o[idx] = o[idx + 1] = o[idx + 2] = avg;
//                    o[idx + 3] = 255;
//                }
//            }
//            return FromBytes(o, nw, nh);
//        }

//        /// <summary>Resmin kopyasına kxk blok ızgarası çizer.</summary>
//        public static Bitmap WithGrid(Bitmap src, int k)
//        {
//            var b = new Bitmap(src);
//            using (var g = Graphics.FromImage(b))
//            using (var p = new Pen(Color.FromArgb(200, 255, 255, 255), 1))
//            {
//                for (int x = 0; x <= b.Width; x += k) g.DrawLine(p, x, 0, x, b.Height);
//                for (int y = 0; y <= b.Height; y += k) g.DrawLine(p, 0, y, b.Width, y);
//            }
//            return b;
//        }

//        /// <summary>Birden fazla resmi başlıklarıyla tek bir karşılaştırma tablosunda toplar.</summary>
//        public static Bitmap MakeSheet(List<KeyValuePair<string, Bitmap>> items, int cols, int cell)
//        {
//            int rows = (items.Count + cols - 1) / cols;
//            int capH = 36, pad = 10;
//            var sheet = new Bitmap(cols * (cell + pad) + pad, rows * (cell + capH + pad) + pad);

//            using (var g = Graphics.FromImage(sheet))
//            using (var f = Theme.F(13f, FontStyle.Bold))
//            using (var br = new SolidBrush(Theme.Text))
//            {
//                g.Clear(Color.White);
//                g.PixelOffsetMode = PixelOffsetMode.Half;
//                for (int i = 0; i < items.Count; i++)
//                {
//                    int c = i % cols, r = i / cols;
//                    int x = pad + c * (cell + pad);
//                    int y = pad + r * (cell + capH + pad);

//                    g.DrawString(items[i].Key, f, br, x, y + 4);

//                    Bitmap bmp = items[i].Value;
//                    float s = Math.Min((float)cell / bmp.Width, (float)cell / bmp.Height);
//                    int w = (int)(bmp.Width * s), h = (int)(bmp.Height * s);
//                    g.InterpolationMode = s < 1f ? InterpolationMode.HighQualityBilinear : InterpolationMode.NearestNeighbor;
//                    g.DrawImage(bmp, new Rectangle(x, y + capH, w, h));
//                }
//            }
//            return sheet;
//        }
//    }

//    // ───────────────────────── ÖDEV SAYFALARI İÇİN TEMEL SINIF ─────────────────────────
//    // Üstte buton çubuğu, altta bilgi satırı, ortada içerik. Yeni ödevlerde de bunu kullanacağız.
//    public abstract class OdevBase : UserControl
//    {
//        protected readonly FlowLayoutPanel Bar = new FlowLayoutPanel();
//        protected readonly Label Info = new Label();

//        protected PixelBox LeftBox, RightBox;
//        protected Panel LeftPanel, RightPanel;
//        protected Label LeftCap, RightCap;

//        protected OdevBase()
//        {
//            BackColor = Color.White;

//            Bar.Dock = DockStyle.Top;
//            Bar.AutoSize = true;
//            Bar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
//            Bar.MinimumSize = new Size(0, 64);
//            Bar.WrapContents = true;
//            Bar.Padding = new Padding(12, 10, 12, 4);
//            Bar.BackColor = Color.White;

//            Info.Dock = DockStyle.Bottom;
//            Info.Height = 38;
//            Info.BackColor = Color.FromArgb(241, 245, 249);
//            Info.ForeColor = Theme.Text;
//            Info.Font = Theme.F(10f);
//            Info.TextAlign = ContentAlignment.MiddleLeft;
//            Info.Padding = new Padding(12, 0, 0, 0);
//        }

//        // ── Üst çubuğa kontrol ekleme yardımcıları ──
//        protected Button AddButton(string text, EventHandler click, int width = 150)
//        {
//            var b = new Button { Text = text, Size = new Size(width, 44), Margin = new Padding(0, 0, 10, 6) };
//            Theme.StylePrimary(b);
//            b.Click += click;
//            Bar.Controls.Add(b);
//            return b;
//        }

//        protected Label AddLabel(string text, int width)
//        {
//            var l = new Label
//            {
//                Text = text,
//                Size = new Size(width, 44),
//                TextAlign = ContentAlignment.MiddleLeft,
//                Font = Theme.F(10f, FontStyle.Bold),
//                ForeColor = Theme.Text,
//                Margin = new Padding(0, 0, 4, 6)
//            };
//            Bar.Controls.Add(l);
//            return l;
//        }

//        protected ComboBox AddCombo(int[] values, int selectedIndex)
//        {
//            var c = new ComboBox
//            {
//                DropDownStyle = ComboBoxStyle.DropDownList,
//                Width = 80,
//                Font = Theme.F(11f),
//                Margin = new Padding(0, 7, 14, 6)
//            };
//            foreach (int v in values) c.Items.Add(v);
//            c.SelectedIndex = selectedIndex;
//            Bar.Controls.Add(c);
//            return c;
//        }

//        protected NumericUpDown AddNumeric(int min, int max, int value, int width = 90)
//        {
//            var n = new NumericUpDown
//            {
//                Minimum = min,
//                Maximum = max,
//                Value = value,
//                Width = width,
//                Font = Theme.F(11f),
//                Margin = new Padding(0, 7, 14, 6)
//            };
//            Bar.Controls.Add(n);
//            return n;
//        }

//        // ── Yerleşim ──
//        protected void Build(Control body)
//        {
//            body.Dock = DockStyle.Fill;
//            Controls.Add(body);   // Fill önce
//            Controls.Add(Info);   // Bottom
//            Controls.Add(Bar);    // Top
//        }

//        /// <summary>Solda orijinal, sağda sonuç gösteren çift panel oluşturur.</summary>
//        protected Panel BuildTwoPane(string leftTitle, string rightTitle)
//        {
//            var host = new Panel { BackColor = Theme.Bg };
//            LeftPanel = MakePane(leftTitle, out LeftBox, out LeftCap);
//            RightPanel = MakePane(rightTitle, out RightBox, out RightCap);
//            RightPanel.Dock = DockStyle.Fill;
//            LeftPanel.Dock = DockStyle.Left;
//            host.Controls.Add(RightPanel);
//            host.Controls.Add(LeftPanel);
//            host.Resize += (s, e) => LeftPanel.Width = Math.Max(1, host.ClientSize.Width / 2);
//            return host;
//        }

//        private Panel MakePane(string title, out PixelBox box, out Label cap)
//        {
//            var p = new Panel { BackColor = Color.White };
//            box = new PixelBox { Dock = DockStyle.Fill };
//            cap = new Label
//            {
//                Dock = DockStyle.Top,
//                Height = 34,
//                Text = title,
//                Font = Theme.F(10.5f, FontStyle.Bold),
//                ForeColor = Theme.Text,
//                TextAlign = ContentAlignment.MiddleCenter,
//                BackColor = Color.White
//            };
//            p.Controls.Add(box);  // Fill önce
//            p.Controls.Add(cap);  // Top sonra
//            return p;
//        }

//        protected void ShowLeft(bool visible)
//        {
//            if (LeftPanel.Visible == visible) return;
//            LeftPanel.Visible = visible;
//            if (visible && LeftPanel.Parent != null)
//                LeftPanel.Width = Math.Max(1, LeftPanel.Parent.ClientSize.Width / 2);
//        }

//        protected static void SetImage(PictureBox pb, Bitmap bmp)
//        {
//            var old = pb.Image;
//            pb.Image = bmp;
//            if (old != null) old.Dispose();
//        }

//        protected bool ResimVarMi(Bitmap bmp)
//        {
//            if (bmp != null) return true;
//            MessageBox.Show("Önce bir resim yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
//            return false;
//        }

//        protected override void Dispose(bool disposing)
//        {
//            if (disposing) DisposeImages(this);
//            base.Dispose(disposing);
//        }

//        private static void DisposeImages(Control c)
//        {
//            var pb = c as PictureBox;
//            if (pb != null && pb.Image != null)
//            {
//                var im = pb.Image;
//                pb.Image = null;
//                im.Dispose();
//            }
//            foreach (Control child in c.Controls) DisposeImages(child);
//        }
//    }
//}
#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ───────────────────────── PİKSEL NET GÖSTEREN PICTUREBOX ─────────────────────────
    // Küçük resimleri büyütürken bulanıklaştırmaz, pikselleri keskin gösterir.
    public class PixelBox : PictureBox
    {
        public PixelBox()
        {
            SizeMode = PictureBoxSizeMode.Zoom;
            BackColor = Color.FromArgb(248, 250, 252);
            BorderStyle = BorderStyle.FixedSingle;
        }

        protected override void OnPaint(PaintEventArgs pe)
        {
            pe.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            pe.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            base.OnPaint(pe);
        }

        /// <summary>Fare konumunu (Zoom modunda) resim içindeki piksel koordinatına çevirir.</summary>
        public bool TryGetImagePoint(Point p, out int ix, out int iy)
        {
            ix = -1; iy = -1;
            if (Image == null) return false;

            float s = Math.Min((float)ClientSize.Width / Image.Width, (float)ClientSize.Height / Image.Height);
            if (s <= 0) return false;
            float w = Image.Width * s, h = Image.Height * s;
            float ox = (ClientSize.Width - w) / 2f, oy = (ClientSize.Height - h) / 2f;
            float fx = (p.X - ox) / s, fy = (p.Y - oy) / s;

            if (fx < 0 || fy < 0 || fx >= Image.Width || fy >= Image.Height) return false;
            ix = (int)fx; iy = (int)fy;
            return true;
        }
    }

    // ───────────────────────── GÖRÜNTÜ İŞLEME YARDIMCILARI ─────────────────────────
    // Tüm piksel işlemleri LockBits ile yapılır (GetPixel/SetPixel'den çok daha hızlı).
    // Byte dizisi sırası: B, G, R, A  (her piksel 4 byte)
    public static class ImageTools
    {
        public static byte[] GetBytes(Bitmap bmp, out int w, out int h)
        {
            w = bmp.Width; h = bmp.Height;
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            byte[] bytes = new byte[w * h * 4];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            bmp.UnlockBits(data);
            return bytes;
        }

        public static Bitmap FromBytes(byte[] bytes, int w, int h)
        {
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
            bmp.UnlockBits(data);
            return bmp;
        }

        /// <summary>Dosya seçtirir. width/height verilirse o boyuta ölçekler. İptal edilirse null döner.</summary>
        public static Bitmap LoadBitmap(int width = 0, int height = 0)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Filter = "Resimler|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff|Tüm dosyalar|*.*";
                if (dlg.ShowDialog() != DialogResult.OK) return null;

                using (var tmp = new Bitmap(dlg.FileName))
                {
                    int w = width > 0 ? width : tmp.Width;
                    int h = height > 0 ? height : tmp.Height;
                    var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.White);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(tmp, new Rectangle(0, 0, w, h));
                    }
                    return bmp;
                }
            }
        }

        /// <summary>Renkli resmi gri seviyeye çevirir (0.299R + 0.587G + 0.114B).</summary>
        public static Bitmap ToGray(Bitmap src)
        {
            int w, h;
            byte[] d = GetBytes(src, out w, out h);
            for (int i = 0; i < d.Length; i += 4)
            {
                byte g = (byte)(0.299 * d[i + 2] + 0.587 * d[i + 1] + 0.114 * d[i]);
                d[i] = d[i + 1] = d[i + 2] = g;
                d[i + 3] = 255;
            }
            return FromBytes(d, w, h);
        }

        /// <summary>Her k. pikseli alarak yeni (küçük) resim oluşturur.</summary>
        public static Bitmap Sample(Bitmap src, int k)
        {
            int w, h;
            byte[] d = GetBytes(src, out w, out h);
            int nw = (w + k - 1) / k, nh = (h + k - 1) / k;
            byte[] o = new byte[nw * nh * 4];
            for (int y = 0; y < nh; y++)
            {
                for (int x = 0; x < nw; x++)
                {
                    int si = ((y * k) * w + (x * k)) * 4;
                    int di = (y * nw + x) * 4;
                    o[di] = d[si]; o[di + 1] = d[si + 1]; o[di + 2] = d[si + 2]; o[di + 3] = 255;
                }
            }
            return FromBytes(o, nw, nh);
        }

        private static byte RoundTo(int v, int step)
        {
            int r = (v + step / 2) / step * step;   // en yakın katına yuvarla (63 -> 60)
            return (byte)Math.Min(255, r);
        }

        /// <summary>Her renk kanalını (R,G,B) en yakın "step" katına yuvarlar.</summary>
        public static Bitmap Quantize(Bitmap src, int step, out int uniqueColors)
        {
            int w, h;
            byte[] d = GetBytes(src, out w, out h);
            var set = new HashSet<int>();
            for (int i = 0; i < d.Length; i += 4)
            {
                d[i] = RoundTo(d[i], step);
                d[i + 1] = RoundTo(d[i + 1], step);
                d[i + 2] = RoundTo(d[i + 2], step);
                d[i + 3] = 255;
                set.Add(d[i] | (d[i + 1] << 8) | (d[i + 2] << 16));
            }
            uniqueColors = set.Count;
            return FromBytes(d, w, h);
        }

        public static int CountColors(Bitmap src)
        {
            int w, h;
            byte[] d = GetBytes(src, out w, out h);
            var set = new HashSet<int>();
            for (int i = 0; i < d.Length; i += 4)
                set.Add(d[i] | (d[i + 1] << 8) | (d[i + 2] << 16));
            return set.Count;
        }

        /// <summary>Gri resmi kxk bloklara böler, her bloğun ortalamasından yeni (küçük) resim üretir.</summary>
        public static Bitmap GrayMosaic(Bitmap gray, int k, out byte[,] values)
        {
            int w, h;
            byte[] d = GetBytes(gray, out w, out h);
            int nw = (w + k - 1) / k, nh = (h + k - 1) / k;
            values = new byte[nh, nw];
            byte[] o = new byte[nw * nh * 4];

            for (int by = 0; by < nh; by++)
            {
                for (int bx = 0; bx < nw; bx++)
                {
                    int sum = 0, cnt = 0;
                    for (int y = by * k; y < Math.Min(h, (by + 1) * k); y++)
                        for (int x = bx * k; x < Math.Min(w, (bx + 1) * k); x++)
                        {
                            sum += d[(y * w + x) * 4];
                            cnt++;
                        }
                    byte avg = (byte)Math.Round((double)sum / cnt);
                    values[by, bx] = avg;
                    int idx = (by * nw + bx) * 4;
                    o[idx] = o[idx + 1] = o[idx + 2] = avg;
                    o[idx + 3] = 255;
                }
            }
            return FromBytes(o, nw, nh);
        }

        /// <summary>Resmin kopyasına kxk blok ızgarası çizer.</summary>
        public static Bitmap WithGrid(Bitmap src, int k)
        {
            var b = new Bitmap(src);
            using (var g = Graphics.FromImage(b))
            using (var p = new Pen(Color.FromArgb(200, 255, 255, 255), 1))
            {
                for (int x = 0; x <= b.Width; x += k) g.DrawLine(p, x, 0, x, b.Height);
                for (int y = 0; y <= b.Height; y += k) g.DrawLine(p, 0, y, b.Width, y);
            }
            return b;
        }

        /// <summary>Birden fazla resmi başlıklarıyla tek bir karşılaştırma tablosunda toplar.</summary>
        public static Bitmap MakeSheet(List<KeyValuePair<string, Bitmap>> items, int cols, int cell)
        {
            int rows = (items.Count + cols - 1) / cols;
            int capH = 36, pad = 10;
            var sheet = new Bitmap(cols * (cell + pad) + pad, rows * (cell + capH + pad) + pad);

            using (var g = Graphics.FromImage(sheet))
            using (var f = Theme.F(13f, FontStyle.Bold))
            using (var br = new SolidBrush(Theme.Text))
            {
                g.Clear(Color.White);
                g.PixelOffsetMode = PixelOffsetMode.Half;
                for (int i = 0; i < items.Count; i++)
                {
                    int c = i % cols, r = i / cols;
                    int x = pad + c * (cell + pad);
                    int y = pad + r * (cell + capH + pad);

                    g.DrawString(items[i].Key, f, br, x, y + 4);

                    Bitmap bmp = items[i].Value;
                    float s = Math.Min((float)cell / bmp.Width, (float)cell / bmp.Height);
                    int w = (int)(bmp.Width * s), h = (int)(bmp.Height * s);
                    g.InterpolationMode = s < 1f ? InterpolationMode.HighQualityBilinear : InterpolationMode.NearestNeighbor;
                    g.DrawImage(bmp, new Rectangle(x, y + capH, w, h));
                }
            }
            return sheet;
        }
    }

    // ───────────────────────── ÖDEV SAYFALARI İÇİN TEMEL SINIF ─────────────────────────
    // Üstte buton çubuğu, altta bilgi satırı, ortada içerik. Yeni ödevlerde de bunu kullanacağız.
    public abstract class OdevBase : UserControl
    {
        protected readonly FlowLayoutPanel Bar = new FlowLayoutPanel();
        protected readonly Label Info = new Label();

        protected PixelBox LeftBox, RightBox;
        protected Panel LeftPanel, RightPanel;
        protected Label LeftCap, RightCap;

        protected OdevBase()
        {
            BackColor = Color.White;

            Bar.Dock = DockStyle.Top;
            Bar.AutoSize = true;
            Bar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Bar.MinimumSize = new Size(0, 64);
            Bar.WrapContents = true;
            Bar.Padding = new Padding(12, 10, 12, 4);
            Bar.BackColor = Color.White;

            Info.Dock = DockStyle.Bottom;
            Info.Height = 38;
            Info.BackColor = Color.FromArgb(241, 245, 249);
            Info.ForeColor = Theme.Text;
            Info.Font = Theme.F(10f);
            Info.TextAlign = ContentAlignment.MiddleLeft;
            Info.Padding = new Padding(12, 0, 0, 0);
        }

        // ── Üst çubuğa kontrol ekleme yardımcıları ──
        protected Button AddButton(string text, EventHandler click, int width = 150)
        {
            var b = new Button { Text = text, Size = new Size(width, 44), Margin = new Padding(0, 0, 10, 6) };
            Theme.StylePrimary(b);
            b.Click += click;
            Bar.Controls.Add(b);
            return b;
        }

        protected Label AddLabel(string text, int width)
        {
            var l = new Label
            {
                Text = text,
                Size = new Size(width, 44),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Theme.F(10f, FontStyle.Bold),
                ForeColor = Theme.Text,
                Margin = new Padding(0, 0, 4, 6)
            };
            Bar.Controls.Add(l);
            return l;
        }

        protected ComboBox AddCombo(int[] values, int selectedIndex)
        {
            var c = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 80,
                Font = Theme.F(11f),
                Margin = new Padding(0, 7, 14, 6)
            };
            foreach (int v in values) c.Items.Add(v);
            c.SelectedIndex = selectedIndex;
            Bar.Controls.Add(c);
            return c;
        }

        protected NumericUpDown AddNumeric(int min, int max, int value, int width = 90)
        {
            var n = new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Value = value,
                Width = width,
                Font = Theme.F(11f),
                Margin = new Padding(0, 7, 14, 6)
            };
            Bar.Controls.Add(n);
            return n;
        }

        // ── Yerleşim ──
        protected void Build(Control body)
        {
            body.Dock = DockStyle.Fill;
            Controls.Add(body);   // Fill önce
            Controls.Add(Info);   // Bottom
            Controls.Add(Bar);    // Top
        }

        /// <summary>Solda orijinal, sağda sonuç gösteren çift panel oluşturur.</summary>
        protected Panel BuildTwoPane(string leftTitle, string rightTitle)
        {
            var host = new Panel { BackColor = Theme.Bg };
            LeftPanel = MakePane(leftTitle, out LeftBox, out LeftCap);
            RightPanel = MakePane(rightTitle, out RightBox, out RightCap);
            RightPanel.Dock = DockStyle.Fill;
            LeftPanel.Dock = DockStyle.Left;
            host.Controls.Add(RightPanel);
            host.Controls.Add(LeftPanel);
            host.Resize += (s, e) => LeftPanel.Width = Math.Max(1, host.ClientSize.Width / 2);
            return host;
        }

        private Panel MakePane(string title, out PixelBox box, out Label cap)
        {
            var p = new Panel { BackColor = Color.White };
            box = new PixelBox { Dock = DockStyle.Fill };
            cap = new Label
            {
                Dock = DockStyle.Top,
                Height = 34,
                Text = title,
                Font = Theme.F(10.5f, FontStyle.Bold),
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.White
            };
            p.Controls.Add(box);  // Fill önce
            p.Controls.Add(cap);  // Top sonra
            return p;
        }

        protected void ShowLeft(bool visible)
        {
            if (LeftPanel.Visible == visible) return;
            LeftPanel.Visible = visible;
            if (visible && LeftPanel.Parent != null)
                LeftPanel.Width = Math.Max(1, LeftPanel.Parent.ClientSize.Width / 2);
        }

        protected static void SetImage(PictureBox pb, Bitmap bmp)
        {
            var old = pb.Image;
            pb.Image = bmp;
            if (old != null) old.Dispose();
        }

        protected bool ResimVarMi(Bitmap bmp)
        {
            if (bmp != null) return true;
            MessageBox.Show("Önce bir resim yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) DisposeImages(this);
            base.Dispose(disposing);
        }

        private static void DisposeImages(Control c)
        {
            var pb = c as PictureBox;
            if (pb != null && pb.Image != null)
            {
                var im = pb.Image;
                pb.Image = null;
                im.Dispose();
            }
            foreach (Control child in c.Controls) DisposeImages(child);
        }
    }
}
