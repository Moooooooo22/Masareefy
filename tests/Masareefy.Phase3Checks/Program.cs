using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Masareefy.Models;
using Masareefy.Multithreading;
using Masareefy.Networking;
using Masareefy.Helpers;
using Masareefy.Views;
using System.Reflection;

class Checks
{
    static int count;
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); count++; }
    static async Task Until(Func<bool> ready) { using var cts = new CancellationTokenSource(7000); while (!ready()) await Task.Delay(10, cts.Token); }
    sealed class ProgressAction(Action<int> callback) : IProgress<int> { public void Report(int value) => callback(value); }
    static async Task Network()
    {
        var server = new ExpenseNotificationServer();
        var a = new ExpenseNotificationClient(); var b = new ExpenseNotificationClient();
        var receivedA = new ConcurrentQueue<string>(); var receivedB = new ConcurrentQueue<string>();
        a.Message += receivedA.Enqueue; b.Message += receivedB.Enqueue;
        var logs = new ConcurrentQueue<string>(); server.Message += logs.Enqueue;
        try
        {
            server.Start(IPAddress.Loopback, 0); int port = server.Port;
            await a.ConnectAsync("127.0.0.1", port); await b.ConnectAsync("127.0.0.1", port);
            await Until(() => server.Clients.Length == 2); Check(true, "two simultaneous real TCP clients");
            await a.SendAsync("Client A: مصروف جديد"); await Until(() => receivedA.Contains("Client A: مصروف جديد") && receivedB.Contains("Client A: مصروف جديد"));
            Check(logs.Contains("Client A: مصروف جديد"), "UTF8 client -> server -> both clients");
            await b.SendAsync("Client B: reply"); await Until(() => receivedA.Contains("Client B: reply")); Check(true, "reverse client messaging on persistent connection");
            await server.BroadcastAsync("SERVER: announcement"); await Until(() => receivedA.Contains("SERVER: announcement") && receivedB.Contains("SERVER: announcement")); Check(true, "unsolicited server broadcast reaches both clients");
            await Task.WhenAll(Enumerable.Range(0, 100).Select(i => (i % 2 == 0 ? a : b).SendAsync("burst-" + i)));
            await Until(() => receivedA.Count(x => x.StartsWith("burst-")) == 100 && receivedB.Count(x => x.StartsWith("burst-")) == 100);
            Check(receivedA.Where(x => x.StartsWith("burst-")).Distinct().Count() == 100, "concurrent writers preserve all 100 line frames");
            await AppNetwork.Client.ConnectAsync("127.0.0.1", port); await Until(() => server.Clients.Length == 3);
            await AppNetwork.NotifyExpenseAddedAsync("DemoUser"); await Until(() => receivedB.Any(x => x.Contains("EXPENSE_ADDED")));
            Check(receivedB.Any(x => x == "EXPENSE_ADDED | DemoUser | A new expense was saved."), "integrated expense notification contains no amount/category/record");
            await AppNetwork.Client.DisconnectAsync();
            await a.DisconnectAsync(); await Until(() => server.Clients.Length == 1);
            await b.SendAsync("remaining client works"); await Until(() => receivedB.Contains("remaining client works")); Check(true, "one disconnect does not stop remaining client");
            await a.ConnectAsync("127.0.0.1", port); await Until(() => server.Clients.Length == 2); Check(true, "client reconnects");
            var occupied = new ExpenseNotificationServer(); bool portError = false;
            try { occupied.Start(IPAddress.Loopback, port); } catch (SocketException) { portError = true; }
            Check(portError, "occupied port reports socket error");
            await server.StopAsync(); await Until(() => !a.IsConnected && !b.IsConnected);
            Check(server.Clients.Length == 0, "stop cancels accept and reads, disconnects every client");
            await a.DisconnectAsync(); await b.DisconnectAsync();
            bool refused = false; try { await a.ConnectAsync("127.0.0.1", port); } catch (SocketException) { refused = true; }
            Check(refused, "server absent gives connection-refused error");
            server.Start(IPAddress.Loopback, port); await a.ConnectAsync("127.0.0.1", port); await Until(() => server.Clients.Length == 1);
            Check(a.IsConnected, "server restart and reconnect after failed attempt");
            await a.DisconnectAsync(); await Until(() => server.Clients.Length == 0);
            // An abruptly closed raw socket is removed without affecting the server.
            using (var raw = new TcpClient()) { await raw.ConnectAsync(IPAddress.Loopback, port); await Until(() => server.Clients.Length == 1); }
            await Until(() => server.Clients.Length == 0); Check(true, "unexpected remote close cleaned up");
            using (var raw = new TcpClient())
            {
                await raw.ConnectAsync(IPAddress.Loopback, port); await Until(() => server.Clients.Length == 1);
                await raw.GetStream().WriteAsync(Encoding.UTF8.GetBytes(new string('x', 5000) + "\n"));
                await Until(() => server.Clients.Length == 0);
            }
            Check(server.IsRunning, "oversized incoming frame rejected without stopping listener");
            var pending = new ExpenseNotificationClient();
            var connecting = pending.ConnectAsync("192.0.2.1", 5050);
            await pending.DisconnectAsync();
            try { await connecting; } catch (Exception) { }
            Check(!pending.IsConnected, "closing a client cancels an in-progress connection safely");
            await server.StopAsync();
        }
        finally { await AppNetwork.Client.DisconnectAsync(); await a.DisconnectAsync(); await b.DisconnectAsync(); await server.StopAsync(); }
    }
    static async Task Csv()
    {
        string dir = Path.Combine(Path.GetTempPath(), "Masareefy-Phase3-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            string file = Path.Combine(dir, "expenses.csv");
            var row = new Expense { Id = 1, Date = new DateTime(2026, 12, 6), CategoryName = "طعام", Description = "a,\"quoted\"\nline", Amount = 12.35m, Notes = "=1+1" };
            var progress = new List<int>();
            await CsvExportService.ExportAsync(new[] { row }, file, new ProgressAction(progress.Add), default);
            var bytes = File.ReadAllBytes(file); var text = File.ReadAllText(file);
            Check(bytes.Take(3).SequenceEqual(new byte[] { 239, 187, 191 }), "CSV UTF8 BOM supports Excel Arabic");
            Check(text.Contains("\"a,\"\"quoted\"\"\nline\"") && text.Contains("12.35"), "CSV escaping and invariant decimal format");
            Check(text.Contains("طعام") && text.Contains("'=1+1"), "Arabic preserved and spreadsheet formulas neutralized");
            Check(progress.Last() == 100, "CSV completion reports 100 percent");
            File.WriteAllText(file, "OLD FILE");
            using var cts = new CancellationTokenSource();
            var rows = Enumerable.Range(1, 200000).Select(i => new Expense { Id = i, Date = row.Date, Amount = 1, Description = "Row " + i }).ToArray();
            bool cancelled = false;
            try { await CsvExportService.ExportAsync(rows, file, new ProgressAction(p => { if (p >= 5) cts.Cancel(); }), cts.Token); }
            catch (OperationCanceledException) { cancelled = true; }
            Check(cancelled && File.ReadAllText(file) == "OLD FILE", "mid-export cancellation preserves existing destination");
            Check(Directory.GetFiles(dir, "*.tmp").Length == 0, "cancelled export removes its temporary file");
            await CsvExportService.ExportAsync(Array.Empty<Expense>(), file, null, default);
            Check(File.ReadAllLines(file).Length == 1, "empty result exports valid header and restart works");
            using var pre = new CancellationTokenSource(); pre.Cancel();
            try { await CsvExportService.ExportAsync(rows, file, null, pre.Token); } catch (OperationCanceledException) { }
            Check(File.ReadAllLines(file).Length == 1, "pre-cancelled operation leaves output intact");
            bool badPath = false; try { await CsvExportService.ExportAsync(new[] { row }, Path.Combine(dir, "missing", "file.csv"), null, default); } catch (DirectoryNotFoundException) { badPath = true; }
            Check(badPath, "file errors propagate to UI error handler");
        }
        finally { Directory.Delete(dir, true); }
    }

    static T Field<T>(object value, string name) => (T)value.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(value);
    static IEnumerable<Control> Descendants(Control control) => control.Controls.Cast<Control>().SelectMany(c => new[] { c }.Concat(Descendants(c)));
    static async Task UserInterface(Form form)
    {
        bool original = UiText.IsArabic;
        try
        {
            foreach (bool arabic in new[] { true, false })
            {
                UiText.SetLanguage(arabic);
                form.Size = new System.Drawing.Size(1100, 760);
                using var page = new ServerView(); form.Controls.Add(page); page.BringToFront();
                var probe = new TcpListener(IPAddress.Loopback, 0); probe.Start();
                int port = ((IPEndPoint)probe.LocalEndpoint).Port; probe.Stop();
                Field<NumericUpDown>(page, "_port").Value = port;
                using var a = new NetworkClientForm("127.0.0.1", port, 1);
                using var b = new NetworkClientForm("127.0.0.1", port, 2);
                try
                {
                    Field<Button>(page, "_start").PerformClick();
                    a.Show(form); b.Show(form);
                    Field<Button>(a, "_connect").PerformClick(); Field<Button>(b, "_connect").PerformClick();
                    await Until(() => Field<ListBox>(page, "_clients").Items.Count == 2 && Field<Button>(a, "_send").Enabled && Field<Button>(b, "_send").Enabled);
                    Check(true, "actual server/client buttons connect two windows " + (arabic ? "AR" : "EN"));
                    Field<TextBox>(a, "_message").Text = "UI client message";
                    Field<Button>(a, "_send").PerformClick();
                    await Until(() => Field<ListBox>(b, "_history").Items.Cast<string>().Any(x => x.Contains("UI client message")));
                    Check(true, "actual client send reaches other client history " + (arabic ? "AR" : "EN"));
                    Field<TextBox>(page, "_text").Text = "UI broadcast";
                    Descendants(page).OfType<Button>().Single(c => c.Text == (arabic ? "بث من السيرفر" : "Server broadcast")).PerformClick();
                    await Until(() => Field<ListBox>(a, "_history").Items.Cast<string>().Any(x => x.Contains("UI broadcast")));
                    Check(true, "actual server broadcast button updates client GUI safely " + (arabic ? "AR" : "EN"));
                    Field<Button>(page, "_connect").PerformClick();
                    await Until(() => AppNetwork.Client.IsConnected && Field<ListBox>(page, "_clients").Items.Count == 3);
                    await AppNetwork.NotifyExpenseAddedAsync("UiDemo");
                    await Until(() => Field<ListBox>(b, "_history").Items.Cast<string>().Any(x => x.Contains("EXPENSE_ADDED")));
                    Check(true, "application connection and expense notification reach client GUI " + (arabic ? "AR" : "EN"));
                    Field<Button>(page, "_start").PerformClick();
                    await Until(() => !Field<ExpenseNotificationServer>(page, "_server").IsRunning && !Field<ExpenseNotificationClient>(a, "_client").IsConnected && !Field<ExpenseNotificationClient>(b, "_client").IsConnected);
                    Check(true, "actual Stop button disconnects client windows " + (arabic ? "AR" : "EN"));
                }
                finally
                {
                    await Field<ExpenseNotificationClient>(a, "_client").DisconnectAsync();
                    await Field<ExpenseNotificationClient>(b, "_client").DisconnectAsync();
                    a.Close(); b.Close(); await page.ShutdownAsync();
                    form.Controls.Remove(page);
                }
            }
        }
        finally { UiText.SetLanguage(original); }
    }
    [STAThread]
    static int Main()
    {
        try
        {
            Network().GetAwaiter().GetResult(); Csv().GetAwaiter().GetResult();
            Application.EnableVisualStyles(); Control.CheckForIllegalCrossThreadCalls = true;
            Exception failure = null;
            using var form = new Form { Text = "Masareefy CSV responsiveness check", Width = 600, Height = 250 };
            var label = new Label { Dock = DockStyle.Top }; form.Controls.Add(label);
            form.Shown += async (s, e) =>
            {
                string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
                int beats = 0, uiThread = Environment.CurrentManagedThreadId, callbacks = 0;
                using var timer = new System.Windows.Forms.Timer { Interval = 1 };
                timer.Tick += (a, b) => { beats++; label.Text = "UI responsive: " + beats; }; timer.Start();
                try
                {
                    var rows = Enumerable.Range(1, 500000).Select(i => new Expense { Id = i, Date = DateTime.Today, Amount = 12, Description = new string('a', 100) }).ToArray();
                    var progress = new Progress<int>(p => { CheckThread(); label.Text = p + "%"; callbacks++; });
                    void CheckThread() { if (Environment.CurrentManagedThreadId != uiThread) throw new Exception("progress ran off UI thread"); }
                    await CsvExportService.ExportAsync(rows, path, progress, default);
                    await Task.Delay(80);
                    Check(beats > 2 && callbacks > 0, "real WinForms heartbeat and safe UI progress during 500000-row export");
                    timer.Stop();
                    await UserInterface(form);
                }
                catch (Exception ex) { failure = ex; }
                finally { if (File.Exists(path)) File.Delete(path); form.Close(); }
            };
            Application.Run(form); if (failure != null) throw failure;
            Console.WriteLine($"PASS {count} phase-three checks"); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
