using System;
using System.Drawing;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using Masareefy.Helpers;
using Masareefy.Networking;
using Masareefy.Multithreading;

namespace Masareefy.Views
{
    public class ServerView : BaseView
    {
        private readonly ExpenseNotificationServer _server = new ExpenseNotificationServer();
        private readonly TextBox _host = new TextBox { Text = "127.0.0.1", Width = 145, RightToLeft = RightToLeft.No };
        private readonly NumericUpDown _port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = 5050, Width = 85 };
        private readonly CheckBox _lan = new CheckBox { AutoSize = true };
        private readonly Button _start = new Button { AutoSize = true };
        private readonly Button _connect = new Button { AutoSize = true };
        private readonly TextBox _text = new TextBox { Width = 280, MaxLength = 3000 };
        private readonly ListBox _log = new ListBox { Dock = DockStyle.Fill, HorizontalScrollbar = true };
        private readonly ListBox _clients = new ListBox { Dock = DockStyle.Fill };
        private readonly Label _status = new Label { AutoSize = true };
        private int _clientNumber;
        private bool _connecting;
        private bool _shuttingDown;
        private static string T(string ar, string en) => UiText.IsArabic ? ar : en;

        public ServerView()
        {
            Font = Theme.F(10);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 5 };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (int height in new[] { 84, 84, 58, 0, 90 }) body.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, height));
            _lan.Text = T("السماح باتصالات الشبكة المحلية", "Allow LAN connections");
            _start.Text = T("تشغيل السيرفر", "Start server");
            _connect.Text = T("اتصال التطبيق", "Connect application");
            var open = new Button { AutoSize = true, Text = T("فتح نافذة عميل", "Open client window") };
            var broadcast = new Button { AutoSize = true, Text = T("بث من السيرفر", "Server broadcast") };
            var send = new Button { AutoSize = true, Text = T("إرسال من التطبيق", "Send from application") };
            body.Controls.Add(Flow(new Label { Text = "TCP / Port", AutoSize = true }, _port, _lan, _start, open), 0, 0);
            body.Controls.Add(Flow(new Label { Text = "Host", AutoSize = true }, _host, _connect, _status), 0, 1);
            body.Controls.Add(new Label { Dock = DockStyle.Fill, Text = T("المتصلون وسجل الرسائل: عند اتصال التطبيق، تُرسل إشعارات إضافة المصروف تلقائيًا دون تفاصيله المالية.", "Clients and messages: when connected, expense additions send a notification without financial details.") }, 0, 2);
            var panels = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            panels.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panels.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28)); panels.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
            panels.Controls.Add(_clients, 0, 0); panels.Controls.Add(_log, 1, 0); body.Controls.Add(panels, 0, 3);
            body.Controls.Add(Flow(_text, broadcast, send), 0, 4);
            Theme.DockStack(this, body, Theme.Header(T("السيرفر والشبكة", "Server and networking"), null));
            Status();

            // UI events only; sockets and synchronization live in Networking/.
            _start.Click += async (s, e) =>
            {
                _start.Enabled = false;
                try
                {
                    if (_server.IsRunning) await _server.StopAsync();
                    else _server.Start(_lan.Checked ? IPAddress.Any : IPAddress.Loopback, (int)_port.Value);
                    _start.Text = _server.IsRunning ? T("إيقاف السيرفر", "Stop server") : T("تشغيل السيرفر", "Start server");
                    _port.Enabled = _lan.Enabled = !_server.IsRunning; Status();
                }
                catch (Exception ex) { Fail("Server start/stop", ex); }
                finally { if (!IsDisposed) _start.Enabled = true; }
            };
            _connect.Click += async (s, e) =>
            {
                if (_connecting) return;
                _connecting = true; _connect.Enabled = false;
                bool wasConnected = AppNetwork.Client.IsConnected;
                try
                {
                    await AppNetwork.Client.DisconnectAsync();
                    if (!wasConnected) await AppNetwork.Client.ConnectAsync(_host.Text.Trim(), (int)_port.Value);
                    Status();
                }
                catch (Exception ex) { Fail("Application connect", ex); }
                finally { _connecting = false; if (!IsDisposed) _connect.Enabled = true; }
            };
            open.Click += (s, e) => new NetworkClientForm(_host.Text.Trim(), (int)_port.Value, ++_clientNumber).Show(FindForm());
            broadcast.Click += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_text.Text)) return;
                try
                {
                    if (!_server.IsRunning) throw new InvalidOperationException(T("شغّل السيرفر أولًا.", "Start the server first."));
                    await _server.BroadcastAsync("SERVER: " + _text.Text.Trim()); Log("SERVER: " + _text.Text.Trim());
                }
                catch (Exception ex) { Fail("Server broadcast", ex); }
            };
            send.Click += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_text.Text)) return;
                try { await AppNetwork.Client.SendAsync(Session.UserName + ": " + _text.Text.Trim()); }
                catch (Exception ex) { Fail("Application send", ex); }
            };
            _server.Message += Log; _server.ClientsChanged += RefreshClients;
            AppNetwork.Client.Message += Received; AppNetwork.Client.Disconnected += Disconnected;
        }

        private FlowLayoutPanel Flow(params Control[] controls)
        {
            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(4), FlowDirection = UiText.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight };
            panel.Controls.AddRange(controls); return panel;
        }
        private void Status()
        {
            _status.Text = (_server.IsRunning ? T("السيرفر يعمل", "Listening") : T("السيرفر متوقف", "Stopped")) + " | " + (AppNetwork.Client.IsConnected ? T("التطبيق متصل", "Application connected") : T("التطبيق غير متصل", "Application disconnected"));
            _connect.Text = AppNetwork.Client.IsConnected ? T("قطع اتصال التطبيق", "Disconnect application") : T("اتصال التطبيق", "Connect application");
        }
        private void RefreshClients() => UiDispatch.Post(this, () => { _clients.Items.Clear(); _clients.Items.AddRange(_server.Clients); });
        private void Received(string text) => Log("APP ← " + text);
        private void Disconnected() => UiDispatch.Post(this, Status);
        private void Log(string text) => UiDispatch.Post(this, () =>
        {
            if (_log.Items.Count >= 500) _log.Items.RemoveAt(0);
            _log.Items.Add(DateTime.Now.ToString("HH:mm:ss") + " " + text); _log.TopIndex = _log.Items.Count - 1;
        });
        private void Fail(string operation, Exception error) { ErrorLog.Write(operation, error); Log(error.Message); }

        public async Task ShutdownAsync()
        {
            if (_shuttingDown) return;
            _shuttingDown = true;
            AppNetwork.Client.Message -= Received; AppNetwork.Client.Disconnected -= Disconnected;
            _server.Message -= Log; _server.ClientsChanged -= RefreshClients;
            await AppNetwork.Client.DisconnectAsync(); await _server.StopAsync();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && !_shuttingDown) _ = ShutdownAsync();
            base.Dispose(disposing);
        }
    }
}
