using System;
using System.Drawing;
using System.Windows.Forms;
using Masareefy.Helpers;
using Masareefy.Multithreading;

namespace Masareefy.Networking
{
    public sealed class NetworkClientForm : Form
    {
        private readonly ExpenseNotificationClient _client = new ExpenseNotificationClient();
        private readonly TextBox _host = new TextBox { Width = 135, RightToLeft = RightToLeft.No };
        private readonly NumericUpDown _port = new NumericUpDown { Minimum = 1, Maximum = 65535, Width = 75 };
        private readonly TextBox _name = new TextBox { Width = 130 };
        private readonly TextBox _message = new TextBox { Width = 260, MaxLength = 3000 };
        private readonly ListBox _history = new ListBox { Dock = DockStyle.Fill, HorizontalScrollbar = true };
        private readonly Button _connect = new Button { AutoSize = true };
        private readonly Button _send = new Button { AutoSize = true, Enabled = false };
        private bool _closing;
        private bool _busy;
        private static string T(string ar, string en) => UiText.IsArabic ? ar : en;

        public NetworkClientForm(string host, int port, int number)
        {
            Text = T("عميل إشعارات المصاريف", "Expense notification client") + " " + number;
            Size = new Size(760, 480); MinimumSize = new Size(580, 380);
            Font = Theme.F(10); BackColor = Theme.Bg;
            RightToLeft = UiText.Direction; RightToLeftLayout = UiText.IsArabic;
            _host.Text = host; _port.Value = port; _name.Text = "Client " + number;
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 95, Padding = new Padding(10), AutoScroll = true };
            top.Controls.AddRange(new Control[] { new Label { Text = "Host / Port", AutoSize = true }, _host, _port, _name, _connect });
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 70, Padding = new Padding(10), AutoScroll = true };
            bottom.Controls.AddRange(new Control[] { _message, _send });
            Controls.Add(_history); Controls.Add(bottom); Controls.Add(top);
            _connect.Text = T("اتصال", "Connect"); _send.Text = T("إرسال", "Send");
            _connect.Click += async (s, e) =>
            {
                if (_busy) return;
                _busy = true; _connect.Enabled = false;
                bool wasConnected = _client.IsConnected;
                try
                {
                    await _client.DisconnectAsync();
                    if (!wasConnected)
                    {
                        await _client.ConnectAsync(_host.Text.Trim(), (int)_port.Value);
                        Log(T("تم الاتصال", "Connected"));
                    }
                    _send.Enabled = _client.IsConnected;
                    _connect.Text = _client.IsConnected ? T("قطع الاتصال", "Disconnect") : T("اتصال", "Connect");
                }
                catch (Exception ex) { ErrorLog.Write("Client connect", ex); Log(ex.Message); }
                finally { _busy = false; if (!IsDisposed) _connect.Enabled = true; }
            };
            _send.Click += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_message.Text)) return;
                try { await _client.SendAsync(_name.Text.Trim() + ": " + _message.Text.Trim()); _message.Clear(); }
                catch (Exception ex) { ErrorLog.Write("Client send", ex); Log(ex.Message); }
            };
            _client.Message += Log;
            _client.Disconnected += () => UiDispatch.Post(this, () => { _send.Enabled = false; _connect.Text = T("اتصال", "Connect"); Log(T("انقطع الاتصال", "Disconnected")); });
            FormClosing += async (s, e) =>
            {
                if (_closing) return;
                e.Cancel = true; _closing = true; Enabled = false;
                await _client.DisconnectAsync(); Close();
            };
        }
        private void Log(string text) => UiDispatch.Post(this, () =>
        {
            if (_history.Items.Count >= 500) _history.Items.RemoveAt(0);
            _history.Items.Add(DateTime.Now.ToString("HH:mm:ss") + " " + text);
            _history.TopIndex = _history.Items.Count - 1;
        });
    }
}
