using System;
using System.IO;
namespace Masareefy.Helpers
{
    internal static class LocalBackup
    {
        internal static string NewPath(string prefix, string extension)
        {
            string directory = Environment.GetEnvironmentVariable("MASAREEFY_BACKUP_DIR") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Masareefy", "Backups");
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, prefix + "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N") + extension);
        }
    }
}
