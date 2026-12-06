using System;
using System.Windows.Forms;
using Masareefy.Forms;
using Masareefy.Helpers;

namespace Masareefy
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                DatabaseService.Initialize();
            }
            catch (Exception exception)
            { ErrorLog.Write("Program", exception);
                MessageBox.Show(UiText.T("تعذر تجهيز قاعدة بيانات المصاريف:\n") + exception.Message, "Masareefy", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            UiText.Load();
            while (true)
            {
                using (var login = new LoginForm())
                    if (login.ShowDialog() != DialogResult.OK) return;
                using (var main = new MainForm())
                {
                    Application.Run(main);
                    Session.Clear();
                    if (!main.LogoutRequested) return;
                }
            }
        }
    }
}
