using System;
using System.IO;

namespace Masareefy.Helpers
{
    public static class ErrorLog
    {
        private static readonly object Gate = new object();
        public static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Masareefy", "Logs", "errors.log");
        public static void Write(string operation, Exception error)
        {
            try
            {
                lock (Gate)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                    File.AppendAllText(FilePath, $"{DateTime.Now:O} [{operation}] {error.GetType().Name}: {error.Message}{Environment.NewLine}");
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
