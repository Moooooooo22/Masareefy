using System;
using System.Drawing;
using System.Windows.Forms;
using Masareefy.Controls;
using Masareefy.Helpers;

namespace Masareefy.Forms
{
    /// <summary>شاشة الدخول ومنها بنوصل للتسجيل واستعادة كلمة المرور.</summary>
    public class LoginForm : Form
    {
        protected override void OnLoad(EventArgs e) { UiText.Apply(this); base.OnLoad(e); }
        // حقول الدخول ورسالة الخطأ.
        private readonly TextBox _userName = new TextBox();
        private readonly TextBox _password = new TextBox();
        private readonly Label _error = new Label { Tag = "LocalizeDynamic" };

        // بنجهز شاشة الدخول وأزرار التنقل للشاشات التانية.
        public LoginForm()
        {
            Text = UiText.T("Masareefy - تسجيل الدخول");
            ClientSize = new Size(600, 700);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            Font = Theme.F(10);
            RightToLeft = UiText.Direction;

            var title = Theme.Lbl(UiText.T("أهلًا بك في مصاريفي"), 20, true, Theme.Ink, Align.Center);
            title.SetBounds(50, 55, 500, 70);
            Controls.Add(title);
            var subtitle = Theme.Lbl(UiText.T("سجّل الدخول لمتابعة مصاريفك"), 10, false, Theme.Muted, Align.Center);
            subtitle.SetBounds(50, 130, 500, 42);
            Controls.Add(subtitle);

            var userLabel = Theme.Lbl(UiText.T("اسم المستخدم"), 10, true);
            userLabel.SetBounds(70, 205, 460, 32);
            Controls.Add(userLabel);
            _userName.SetBounds(70, 242, 460, 48);
            _userName.Font = Theme.F(11);
            _userName.RightToLeft = UiText.Direction;
            Controls.Add(_userName);

            var passwordLabel = Theme.Lbl(UiText.T("كلمة المرور"), 10, true);
            passwordLabel.SetBounds(70, 325, 460, 32);
            Controls.Add(passwordLabel);
            _password.SetBounds(70, 362, 408, 48);
            _password.Font = Theme.F(11);
            _password.UseSystemPasswordChar = true;
            _password.RightToLeft = UiText.Direction;
            Controls.Add(_password);
            var revealPassword = new PasswordVisibilityToggle(_password);
            revealPassword.SetBounds(484, 362, 46, 48);
            Controls.Add(revealPassword);

            _error.SetBounds(70, 430, 460, 36);
            _error.ForeColor = Theme.Danger;
            _error.TextAlign = ContentAlignment.MiddleCenter;
            _error.Visible = false;
            Controls.Add(_error);

            var login = new RoundedButton { Text = UiText.T("تسجيل الدخول"), BackColor = Theme.Bg };
            login.SetBounds(70, 495, 460, 62);
            login.Click += (sender, args) => Login();
            Controls.Add(login);

            var signUp = new RoundedButton { Text = UiText.T("إنشاء حساب"), BackColor = Theme.Bg };
            signUp.SetBounds(70, 580, 220, 58);
            signUp.Click += (sender, args) =>
            {
                using (var form = new SignUpForm())
                    form.ShowDialog(this);
            };
            Controls.Add(signUp);

            var forgotPassword = new RoundedButton { Text = UiText.T("نسيت كلمة المرور؟"), BackColor = Theme.Bg };
            forgotPassword.SetBounds(310, 580, 220, 58);
            forgotPassword.Click += (sender, args) =>
            {
                using (var form = new ForgotPasswordForm())
                    form.ShowDialog(this);
            };
            Controls.Add(forgotPassword);
            AcceptButton = login;
            var language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.No };
            language.Items.AddRange(new object[] { "العربية", "English" });
            language.SetBounds(370, 12, 160, 30);
            language.SelectedIndex = UiText.IsArabic ? 0 : 1;
            Controls.Add(language);
            language.SelectedIndexChanged += (s, e) =>
            {
                UiText.SetLanguage(language.SelectedIndex == 0);
                UiText.Apply(this);
            };
        }

        // بيتأكد من الحساب ويحفظ اسمه في الجلسة.
        private void Login()
        {
            var name = _userName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(_password.Text))
            {
                _error.Text = UiText.T("أدخل اسم المستخدم وكلمة المرور.");
                _error.Visible = true;
                return;
            }

            try
            {
                if (!UserAccountStore.VerifyCredentials(name, _password.Text))
                {
                    _error.Text = UiText.T("اسم المستخدم أو كلمة المرور غير صحيحة.");
                    _error.Visible = true;
                    return;
                }

                Session.UserName = name;
                Session.RecoveryCode = UserAccountStore.GetRecoveryCode(name);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception)
            {
                _error.Text = UiText.T("تعذّر الوصول إلى قاعدة الحسابات.");
                _error.Visible = true;
            }
        }
    }
}
