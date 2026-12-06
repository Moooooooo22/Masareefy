using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Masareefy.Controls;
using Masareefy.Helpers;
using Masareefy.Views;

namespace Masareefy.Forms
{
    /// <summary>النافذة الرئيسية وإدارة التنقل بين الصفحات والجلسة.</summary>
    public class MainForm : Form
    {
        protected override void OnLoad(EventArgs e) { UiText.Apply(this); base.OnLoad(e); }
        private readonly Panel _content = new Panel();
        private readonly Dictionary<string, UserControl> _views = new Dictionary<string, UserControl>();
        private readonly List<NavButton> _navButtons = new List<NavButton>();
        private UserControl _activeView;
        private bool _closing;

        public MainForm()
        {
            Session.RequireUserId();
            Text = UiText.T("Masareefy - مصاريفي");
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1280, 760);
            MinimumSize = new Size(1024, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            Font = Theme.F(10);
            RightToLeft = UiText.Direction;

            BuildSidebar();

            _content.BackColor = Theme.Bg;
            Controls.Add(_content);
            _content.Dock = DockStyle.Fill;
            Controls.Add(_sidebar);
            _sidebar.Dock = UiText.IsArabic ? DockStyle.Right : DockStyle.Left;
            BuildStatusBar();

            FormClosing += async (s, e) =>
            {
                if (_closing) return;
                e.Cancel = true; _closing = true; Enabled = false;
                foreach (var view in _views.Values)
                {
                    if (view is ExpensesView expenses) await expenses.CancelExportAsync();
                    if (view is ServerView server) await server.ShutdownAsync();
                }
                Close();
            };
            Navigate("dashboard");
            WindowState = FormWindowState.Maximized;
        }

        public bool LogoutRequested { get; private set; }
        private Panel _sidebar;

        private void BuildStatusBar()
        {
            var bar = new StatusStrip { SizingGrip = false, RightToLeft = UiText.Direction };
            var connection = new ToolStripStatusLabel();
            var identity = new ToolStripStatusLabel(Session.UserName + " | " + Environment.MachineName) { Spring = true };
            var code = new ToolStripDropDownButton(UiText.T("كود الاستعادة"));
            code.DropDownItems.Add(UiText.T("عرض / نسخ الكود"), null, (s, e) =>
            {
                if (string.IsNullOrEmpty(Session.RecoveryCode))
                {
                    MessageBox.Show(UiText.T("الكود القديم محفوظ كهاش. استخدم توليد كود جديد."));
                    return;
                }
                using (var dialog = new Form { Text = UiText.T("كود الاستعادة"), ClientSize = new Size(480, 130), StartPosition = FormStartPosition.CenterParent })
                {
                    var box = new TextBox { Text = Session.RecoveryCode, ReadOnly = true, Dock = DockStyle.Top, TextAlign = HorizontalAlignment.Center, RightToLeft = RightToLeft.No };
                    var copy = new Button { Text = UiText.T("نسخ الكود"), Dock = DockStyle.Bottom };
                    copy.Click += (a, b) => Clipboard.SetText(Session.RecoveryCode);
                    dialog.Controls.Add(box); dialog.Controls.Add(copy); dialog.ShowDialog(this);
                }
            });
            code.DropDownItems.Add(UiText.T("توليد كود جديد"), null, (s, e) =>
            {
                if (MessageBox.Show(UiText.T("الكود الجديد يلغي القديم. متابعة؟"), "Masareefy", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                try { Session.RecoveryCode = UserAccountStore.RegenerateRecoveryCode(Session.UserName); }
                catch (Exception ex) { ErrorLog.Write("MainForm", ex); MessageBox.Show(ex.Message); }
            });
            var reset = new ToolStripButton(UiText.T("تغيير كلمة المرور"));
            reset.Click += (s, e) => { using (var form = new ForgotPasswordForm()) form.ShowDialog(this); };
            var logout = new ToolStripButton(UiText.T("تسجيل الخروج"));
            logout.Click += (s, e) => { LogoutRequested = true; Close(); };
            bar.Items.AddRange(new ToolStripItem[] { connection, identity, code, reset, logout });
            Controls.Add(bar); bar.Dock = DockStyle.Bottom;
            var timer = new Timer { Interval = 15000 };
            Action refresh = () =>
            {
                try { using (var db = DatabaseService.OpenConnection()) connection.Text = UiText.T("متصل بقاعدة البيانات"); }
                catch { connection.Text = UiText.T("غير متصل بقاعدة البيانات"); }
            };
            timer.Tick += (s, e) => refresh();
            Disposed += (s, e) => timer.Dispose();
            refresh(); timer.Start();
        }

        private void BuildSidebar()
        {
            _sidebar = new Panel { Width = 232, BackColor = Theme.Sidebar };

            var logo = new IconBox { Icon = "wallet-big", IconColor = Color.White, CircleFill = Theme.SidebarActive, Size = new Size(46, 46), Location = new Point(16, 26) };
            var brand = Theme.Lbl("Masareefy", 15, true, Color.White, Align.End);
            brand.Tag = "KeepLtr";
            brand.RightToLeft = RightToLeft.No;
            brand.TextAlign = ContentAlignment.MiddleLeft;
            brand.Location = new Point(70, 26);
            brand.Size = new Size(150, 46);
            _sidebar.Controls.Add(logo);
            _sidebar.Controls.Add(brand);

            AddNav("dashboard", UiText.T("الصفحة الرئيسية"), "home", 0);
            AddNav("expenses", UiText.T("المصاريف"), "expenses", 1);
            AddNav("categories", UiText.T("التصنيفات"), "categories", 2);
            AddNav("reports", UiText.T("التقارير"), "reports", 3);
            AddNav("server", UiText.T("السيرفر"), "server", 4);
        }

        private void AddNav(string key, string text, string icon, int index)
        {
            var b = new NavButton
            {
                Text = text,
                Icon = icon,
                Tag = key,
                Size = new Size(204, 46),
                Location = new Point(14, 110 + index * 54),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            b.Click += (s, e) => Navigate((string)((Control)s).Tag);
            _navButtons.Add(b);
            _sidebar.Controls.Add(b);
        }

        public void Navigate(string key)
        {
            UserControl view;
            if (key == "dashboard" || key == "reports")
            {
                if (_views.TryGetValue(key, out var stale)) { if (_activeView == stale) _activeView = null; stale.Dispose(); _views.Remove(key); }
            }
            if (!_views.TryGetValue(key, out view))
            {
                switch (key)
                {
                    case "dashboard": view = new DashboardView(); break;
                    case "expenses":   view = new ExpensesView(); break;
                    case "categories": view = new CategoriesView(); break;
                    case "reports":    view = new ReportsView(); break;
                    case "server":     view = new ServerView(); break;
                    default:            return;
                }
                UiText.Apply(view);
                _views[key] = view;
            }

            if (_activeView != view)
            {
                if (_activeView != null) _activeView.Visible = false;
                view.Visible = true;
                _activeView = view;
            }

            if (view.Parent != _content)
            {
                view.Dock = DockStyle.Fill;
                _content.Controls.Add(view);
            }

            if (view is ExpensesView expensesView)
                expensesView.RefreshData();
            else if (view is CategoriesView categoriesView)
                categoriesView.RefreshData();

            foreach (var b in _navButtons)
            {
                b.Selected = (string)b.Tag == key;
                b.Invalidate();
            }
        }
    }
}
