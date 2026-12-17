#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    // ───────────────────────── GİRİŞ SAYFASI ─────────────────────────
    public class LoginPage : UserControl
    {
        private readonly MainForm main;
        private readonly Panel card = new Panel();
        private readonly TextBox txtUser = new TextBox();
        private readonly TextBox txtPass = new TextBox();
        private readonly Label lblError = new Label();

        // Geçerli kullanıcılar (kullanıcı adı -> parola)
        private static readonly Dictionary<string, string> Users = new Dictionary<string, string>
        {
            { "sena", "sena" },
            { "admin", "admin" }
        };

        public LoginPage(MainForm main)
        {
            this.main = main;
            BackColor = Theme.Dark;

            card.Size = new Size(380, 420);
            card.BackColor = Color.White;

            var lblTitle = new Label
            {
                Text = "Görüntü İşleme",
                Font = Theme.F(20f, FontStyle.Bold),
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 30),
                Size = new Size(380, 44)
            };
            var lblSub = new Label
            {
                Text = "Ödev Portalı",
                Font = Theme.F(11f),
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 74),
                Size = new Size(380, 26)
            };

            var lblU = MakeLabel("Kullanıcı Adı", 120);
            StyleBox(txtUser, 144);

            var lblP = MakeLabel("Parola", 196);
            StyleBox(txtPass, 220);
            txtPass.UseSystemPasswordChar = true;

            lblError.Location = new Point(40, 268);
            lblError.Size = new Size(300, 22);
            lblError.ForeColor = Theme.Error;
            lblError.Font = Theme.F(9.5f);

            var btnLogin = new Button
            {
                Text = "Giriş Yap",
                Location = new Point(40, 304),
                Size = new Size(300, 46)
            };
            Theme.StylePrimary(btnLogin);
            btnLogin.Click += (s, e) => DoLogin();

            var lblHint = new Label
            {
                Text = "Demo giriş:  admin / admin   (veya  sena / sena)\nEnter: giriş   |   ESC: geri",
                Font = Theme.F(9f),
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 362),
                Size = new Size(380, 44)
            };

            KeyEventHandler enter = (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    DoLogin();
                }
            };
            txtUser.KeyDown += enter;
            txtPass.KeyDown += enter;

            card.Controls.AddRange(new Control[]
            {
                lblTitle, lblSub, lblU, txtUser, lblP, txtPass, lblError, btnLogin, lblHint
            });
            Controls.Add(card);

            Resize += (s, e) => CenterCard();
            Load += (s, e) => { CenterCard(); txtUser.Focus(); };
        }

        private Label MakeLabel(string text, int y)
        {
            return new Label
            {
                Text = text,
                Font = Theme.F(9.5f, FontStyle.Bold),
                ForeColor = Theme.Text,
                Location = new Point(40, y),
                Size = new Size(300, 22)
            };
        }

        private void StyleBox(TextBox t, int y)
        {
            t.Location = new Point(40, y);
            t.Size = new Size(300, 30);
            t.Font = Theme.F(12f);
            t.BorderStyle = BorderStyle.FixedSingle;
        }

        private void CenterCard()
        {
            card.Left = Math.Max(0, (Width - card.Width) / 2);
            card.Top = Math.Max(0, (Height - card.Height) / 2);
        }

        private void DoLogin()
        {
            string user = txtUser.Text.Trim().ToLower();
            string pass = txtPass.Text;

            string expected;
            if (Users.TryGetValue(user, out expected) && expected == pass)
            {
                main.CurrentUser = user;
                main.NavigateRoot(new WeeksPage(main), "Haftalar");
            }
            else
            {
                lblError.Text = "Kullanıcı adı veya parola hatalı!";
                txtPass.Clear();
                txtPass.Focus();
            }
        }
    }

    // ───────────────────────── HAFTA SEÇME SAYFASI ─────────────────────────
    public class WeeksPage : UserControl
    {
        public const int HaftaSayisi = 12;

        public WeeksPage(MainForm main)
        {
            BackColor = Theme.Bg;

            var lblTitle = new Label
            {
                Text = "Hafta Seçin",
                Dock = DockStyle.Top,
                Height = 90,
                Font = Theme.F(22f, FontStyle.Bold),
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(40, 10, 0, 0)
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(36, 10, 20, 20),
                BackColor = Theme.Bg
            };

            for (int w = 1; w <= HaftaSayisi; w++)
            {
                int hafta = w;
                var btn = new Button
                {
                    Size = new Size(200, 110),
                    Margin = new Padding(8),
                    Text = string.Format("Hafta {0}\n{1} / {2} ödev hazır",
                        hafta, OdevKayit.EklenenSayisi(hafta), OdevKayit.SlotSayisi(hafta))
                };
                Theme.StyleCard(btn);
                btn.Click += (s, e) => main.NavigateTo(new WeekPage(main, hafta), "Hafta " + hafta);
                flow.Controls.Add(btn);
            }

            Controls.Add(flow);      // Fill önce
            Controls.Add(lblTitle);  // Top sonra
        }
    }

    // ───────────────────────── HAFTANIN ÖDEVLERİ SAYFASI ─────────────────────────
    public class WeekPage : UserControl
    {
        public WeekPage(MainForm main, int hafta)
        {
            BackColor = Theme.Bg;

            var lblTitle = new Label
            {
                Text = "Hafta " + hafta + " Ödevleri",
                Dock = DockStyle.Top,
                Height = 90,
                Font = Theme.F(22f, FontStyle.Bold),
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(40, 10, 0, 0)
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(36, 10, 20, 20),
                BackColor = Theme.Bg
            };

            int slot = OdevKayit.SlotSayisi(hafta);
            for (int n = 1; n <= slot; n++)
            {
                int no = n;
                OdevBilgi bilgi = OdevKayit.Bul(hafta, no);
                string etiket = OdevKayit.EtiketBul(hafta, no);

                var btn = new Button
                {
                    Size = new Size(260, 120),
                    Margin = new Padding(8),
                    Text = bilgi != null
                        ? etiket + "\n" + bilgi.Baslik
                        : etiket + "\nHenüz eklenmedi"
                };
                Theme.StyleCard(btn);
                if (bilgi == null) btn.ForeColor = Theme.Muted;

                btn.Click += (s, e) =>
                {
                    string baslik = etiket;
                    if (bilgi != null)
                        main.NavigateTo(bilgi.Olustur(), baslik);
                    else
                        main.NavigateTo(new OdevBos(hafta, no), baslik);
                };
                flow.Controls.Add(btn);
            }

            if (slot == 0)
                flow.Controls.Add(new Label
                {
                    AutoSize = true,
                    Margin = new Padding(8, 24, 8, 8),
                    Text = "Bu hafta ders / ödev yok.",
                    Font = Theme.F(15f),
                    ForeColor = Theme.Muted
                });

            Controls.Add(flow);
            Controls.Add(lblTitle);
        }
    }

    // Henüz eklenmemiş ödevler için boş sayfa
    public class OdevBos : UserControl
    {
        public OdevBos(int hafta, int no)
        {
            BackColor = Color.White;
            Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = string.Format("Hafta {0} - {1}. Ödev\n\nBu ödev henüz eklenmedi.", hafta, no),
                Font = Theme.F(16f),
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.MiddleCenter
            });
        }
    }
}
