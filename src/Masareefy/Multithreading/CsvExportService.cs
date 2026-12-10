using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Masareefy.Models;

namespace Masareefy.Multithreading
{
    // No controls or database calls here: the UI passes a private snapshot.
    public static class CsvExportService
    {
        public static Task ExportAsync(IReadOnlyList<Expense> rows, string path,
            IProgress<int> progress, CancellationToken token)
        {
            return Task.Run(async () =>
            {
                string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    token.ThrowIfCancellationRequested();
                    using (var writer = new StreamWriter(temporary, false, new UTF8Encoding(true)))
                    {
                        writer.WriteLine("Id,Date,Category,Description,Amount,Notes");
                        int last = -1;
                        for (int i = 0; i < rows.Count; i++)
                        {
                            token.ThrowIfCancellationRequested();
                            var row = rows[i];
                            writer.WriteLine(string.Join(",", row.Id, row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                                Cell(row.CategoryName), Cell(row.Description), row.Amount.ToString("0.00", CultureInfo.InvariantCulture), Cell(row.Notes)));
                            int percent = (int)((long)(i + 1) * 100 / rows.Count);
                            if (percent != last)
                            {
                                // Brief demo pacing: about 3 seconds total, with immediate cancellation during the delay.
                                await Task.Delay(30, token);
                                progress?.Report(percent);
                                last = percent;
                            }
                        }
                    }
                    token.ThrowIfCancellationRequested();
                    // Publish only a complete file. Cancellation keeps any older destination intact.
                    File.Move(temporary, path, true);
                    progress?.Report(100);
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }, token);
        }

        private static string Cell(string text)
        {
            text = text ?? string.Empty;
            // Prevent spreadsheet formulas when a user opens the CSV in Excel.
            string trimmed = text.TrimStart();
            if (trimmed.Length > 0 && "=+-@".Contains(trimmed[0])) text = "'" + text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }
}
