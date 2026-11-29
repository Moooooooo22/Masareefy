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
            {
                MessageBox.Show("تعذر تجهيز قاعدة بيانات المصاريف:\n" + exception.Message, "Masareefy", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK) return;
            }

            Application.Run(new MainForm());
        }
    }
}
