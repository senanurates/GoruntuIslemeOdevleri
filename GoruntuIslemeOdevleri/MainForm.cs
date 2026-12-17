//using System;
//using System.Collections.Generic;
//using System.Drawing;
//using System.Linq;
//using System.Windows.Forms;

//namespace GoruntuIslemeOdevleri
//{
//    public class MainForm : Form
//    {
//        private class PageEntry
//        {
//            public UserControl Page;
//            public string Title;
//        }

//        private readonly Panel header = new Panel();
//        private readonly Button btnBack = new Button();
//        private readonly Button btnLogout = new Button();
//        private readonly Label lblUser = new Label();
//        private readonly Label lblTitle = new Label();
//        private readonly Panel content = new Panel();

//        private readonly Stack<PageEntry> history = new Stack<PageEntry>();
//        private PageEntry current;

//        public string CurrentUser { get; set; }

//        public MainForm()
//        {
//            Text = "Görüntü İşleme Ödevleri";
//            ClientSize = new Size(1100, 700);
//            MinimumSize = new Size(900, 600);
//            StartPosition = FormStartPosition.CenterScreen;
//            BackColor = Theme.Bg;
//            Font = Theme.F(10f);
//            KeyPreview = true;

//            BuildHeader();

//            content.Dock = DockStyle.Fill;
//            content.BackColor = Theme.Bg;

//            // Fill olan kontrol önce eklenir, Top olan sonra
//            Controls.Add(content);
//            Controls.Add(header);

//            KeyDown += (s, e) =>
//            {
//                if (e.KeyCode == Keys.Escape && history.Count > 0)
//                {
//                    GoBack();
//                    e.Handled = true;
//                }
//            };

//            NavigateRoot(new LoginPage(this), "Giriş");
//        }

//        private void BuildHeader()
//        {
//            header.Dock = DockStyle.Top;
//            header.Height = 64;
//            header.BackColor = Theme.Dark;

//            lblTitle.Dock = DockStyle.Fill;
//            lblTitle.ForeColor = Color.White;
//            lblTitle.Font = Theme.F(13f, FontStyle.Bold);
//            lblTitle.TextAlign = ContentAlignment.MiddleLeft;
//            lblTitle.Padding = new Padding(8, 0, 0, 0);

//            lblUser.Dock = DockStyle.Right;
//            lblUser.Width = 200;
//            lblUser.ForeColor = Color.FromArgb(203, 213, 225);
//            lblUser.TextAlign = ContentAlignment.MiddleRight;

//            btnLogout.Dock = DockStyle.Right;
//            btnLogout.Width = 110;
//            btnLogout.Text = "Çıkış";
//            Theme.StyleHeaderButton(btnLogout);
//            btnLogout.Click += (s, e) => Logout();

//            btnBack.Dock = DockStyle.Left;
//            btnBack.Width = 110;
//            btnBack.Text = "←  Geri";
//            Theme.StyleHeaderButton(btnBack);
//            btnBack.Click += (s, e) => GoBack();

//            // Fill ilk, diğerleri sonra eklenir
//            header.Controls.Add(lblTitle);
//            header.Controls.Add(lblUser);
//            header.Controls.Add(btnLogout);
//            header.Controls.Add(btnBack);
//        }

//        /// <summary>Yeni sayfa açar, mevcut sayfayı geri dönmek için saklar.</summary>
//        public void NavigateTo(UserControl page, string title)
//        {
//            if (current != null)
//            {
//                current.Page.Visible = false;
//                history.Push(current);
//            }
//            Show(new PageEntry { Page = page, Title = title });
//        }

//        /// <summary>Tüm geçmişi temizleyip yeni bir kök sayfa açar (giriş/çıkış için).</summary>
//        public void NavigateRoot(UserControl page, string title)
//        {
//            foreach (var e in history) e.Page.Dispose();
//            history.Clear();
//            if (current != null)
//            {
//                current.Page.Dispose();
//                current = null;
//            }
//            Show(new PageEntry { Page = page, Title = title });
//        }

//        public void GoBack()
//        {
//            if (history.Count == 0) return;
//            var old = current;
//            content.Controls.Remove(old.Page);
//            old.Page.Dispose();
//            Show(history.Pop());
//        }

//        public void Logout()
//        {
//            CurrentUser = null;
//            NavigateRoot(new LoginPage(this), "Giriş");
//        }

//        private void Show(PageEntry entry)
//        {
//            current = entry;
//            entry.Page.Dock = DockStyle.Fill;
//            if (!content.Controls.Contains(entry.Page))
//                content.Controls.Add(entry.Page);
//            entry.Page.Visible = true;
//            entry.Page.BringToFront();

//            bool isLogin = entry.Page is LoginPage;
//            header.Visible = !isLogin;
//            btnBack.Visible = history.Count > 0;
//            lblUser.Text = CurrentUser == null ? "" : "👤  " + CurrentUser;

//            // Yol göstergesi: Haftalar › Hafta 3 › 1. Ödev
//            var parts = history.Reverse().Select(h => h.Title).ToList();
//            parts.Add(entry.Title);
//            lblTitle.Text = string.Join("   ›   ", parts);
//        }
//    }
//}
#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GoruntuIslemeOdevleri
{
    public class MainForm : Form
    {
        private class PageEntry
        {
            public UserControl Page;
            public string Title;
        }

        private readonly Panel header = new Panel();
        private readonly Button btnBack = new Button();
        private readonly Button btnLogout = new Button();
        private readonly Label lblUser = new Label();
        private readonly Label lblTitle = new Label();
        private readonly Panel content = new Panel();

        private readonly Stack<PageEntry> history = new Stack<PageEntry>();
        private PageEntry current;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string CurrentUser { get; set; }

        public MainForm()
        {
            Text = "Görüntü İşleme Ödevleri";
            ClientSize = new Size(1100, 700);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            Font = Theme.F(10f);
            KeyPreview = true;

            BuildHeader();

            content.Dock = DockStyle.Fill;
            content.BackColor = Theme.Bg;

            // Fill olan kontrol önce eklenir, Top olan sonra
            Controls.Add(content);
            Controls.Add(header);

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape && history.Count > 0)
                {
                    GoBack();
                    e.Handled = true;
                }
            };

            NavigateRoot(new LoginPage(this), "Giriş");
        }

        private void BuildHeader()
        {
            header.Dock = DockStyle.Top;
            header.Height = 64;
            header.BackColor = Theme.Dark;

            lblTitle.Dock = DockStyle.Fill;
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = Theme.F(13f, FontStyle.Bold);
            lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblTitle.Padding = new Padding(8, 0, 0, 0);

            lblUser.Dock = DockStyle.Right;
            lblUser.Width = 200;
            lblUser.ForeColor = Color.FromArgb(203, 213, 225);
            lblUser.TextAlign = ContentAlignment.MiddleRight;

            btnLogout.Dock = DockStyle.Right;
            btnLogout.Width = 110;
            btnLogout.Text = "Çıkış";
            Theme.StyleHeaderButton(btnLogout);
            btnLogout.Click += (s, e) => Logout();

            btnBack.Dock = DockStyle.Left;
            btnBack.Width = 110;
            btnBack.Text = "←  Geri";
            Theme.StyleHeaderButton(btnBack);
            btnBack.Click += (s, e) => GoBack();

            // Fill ilk, diğerleri sonra eklenir
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblUser);
            header.Controls.Add(btnLogout);
            header.Controls.Add(btnBack);
        }

        /// <summary>Yeni sayfa açar, mevcut sayfayı geri dönmek için saklar.</summary>
        public void NavigateTo(UserControl page, string title)
        {
            if (current != null)
            {
                current.Page.Visible = false;
                history.Push(current);
            }
            Show(new PageEntry { Page = page, Title = title });
        }

        /// <summary>Tüm geçmişi temizleyip yeni bir kök sayfa açar (giriş/çıkış için).</summary>
        public void NavigateRoot(UserControl page, string title)
        {
            foreach (var e in history) e.Page.Dispose();
            history.Clear();
            if (current != null)
            {
                current.Page.Dispose();
                current = null;
            }
            Show(new PageEntry { Page = page, Title = title });
        }

        public void GoBack()
        {
            if (history.Count == 0) return;
            var old = current;
            content.Controls.Remove(old.Page);
            old.Page.Dispose();
            Show(history.Pop());
        }

        public void Logout()
        {
            CurrentUser = null;
            NavigateRoot(new LoginPage(this), "Giriş");
        }

        private void Show(PageEntry entry)
        {
            current = entry;
            entry.Page.Dock = DockStyle.Fill;
            if (!content.Controls.Contains(entry.Page))
                content.Controls.Add(entry.Page);
            entry.Page.Visible = true;
            entry.Page.BringToFront();

            bool isLogin = entry.Page is LoginPage;
            header.Visible = !isLogin;
            btnBack.Visible = history.Count > 0;
            lblUser.Text = CurrentUser == null ? "" : "👤  " + CurrentUser;

            // Yol göstergesi: Haftalar › Hafta 3 › 1. Ödev
            var parts = history.Reverse().Select(h => h.Title).ToList();
            parts.Add(entry.Title);
            lblTitle.Text = string.Join("   ›   ", parts);
        }
    }
}
