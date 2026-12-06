using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Masareefy.Helpers;

namespace Masareefy.Networking
{
    public sealed class ExpenseNotificationClient
    {
        private TcpClient _socket;
        private LineConnection _connection;
        private CancellationTokenSource _cts;
        private Task _receiveTask;
        private Task _connectTask;
        public bool IsConnected => _connection != null;
        public event Action<string> Message;
        public event Action Disconnected;

        public Task ConnectAsync(string host, int port)
        {
            if (_cts != null) throw new InvalidOperationException("Disconnect before reconnecting.");
            _cts = new CancellationTokenSource();
            _socket = new TcpClient();
            _connectTask = ConnectCoreAsync(host, port, _socket, _cts);
            return _connectTask;
        }

        private async Task ConnectCoreAsync(string host, int port, TcpClient socket, CancellationTokenSource cts)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cts.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(8));
                await socket.ConnectAsync(host, port, timeout.Token).ConfigureAwait(false);
                cts.Token.ThrowIfCancellationRequested();
                _connection = new LineConnection(socket);
                _receiveTask = ReceiveLoopAsync(_connection, cts.Token);
            }
            catch { socket.Dispose(); if (_cts == cts) _cts = null; cts.Dispose(); throw; }
        }

        private async Task ReceiveLoopAsync(LineConnection connection, CancellationToken token)
        {
            try
            {
                string line;
                while ((line = await connection.ReadAsync(token).ConfigureAwait(false)) != null) Message?.Invoke(line);
            }
            catch (Exception ex) when (token.IsCancellationRequested) { _ = ex; }
            catch (Exception ex) { ErrorLog.Write("Client receive", ex); Message?.Invoke("Network error: " + ex.Message); }
            finally { connection.Dispose(); _connection = null; Disconnected?.Invoke(); }
        }

        public Task SendAsync(string message) => (_connection ?? throw new InvalidOperationException("Client is disconnected.")).SendAsync(message, _cts.Token);

        public async Task DisconnectAsync()
        {
            if (_cts == null) return;
            var cts = _cts;
            cts.Cancel(); _socket.Dispose();
            if (_connectTask != null)
            {
                try { await _connectTask.ConfigureAwait(false); }
                catch (Exception ex) { ErrorLog.Write("Connect interrupted", ex); }
            }
            if (_receiveTask != null) await _receiveTask.ConfigureAwait(false);
            _connection = null; _receiveTask = null;
            cts.Dispose(); _cts = null; _connectTask = null;
        }
    }
}
