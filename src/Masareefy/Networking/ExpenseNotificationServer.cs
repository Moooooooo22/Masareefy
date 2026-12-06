using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Masareefy.Helpers;

namespace Masareefy.Networking
{
    public sealed class ExpenseNotificationServer
    {
        private readonly object _clientsLock = new object();
        private readonly Dictionary<LineConnection, Task> _clients = new Dictionary<LineConnection, Task>();
        private TcpListener _listener;
        private CancellationTokenSource _cts;
        private Task _acceptTask;
        private Task _stopTask;
        public event Action<string> Message;
        public event Action ClientsChanged;
        public bool IsRunning => _cts != null;
        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
        public string[] Clients { get { lock (_clientsLock) return _clients.Keys.Select(c => c.Endpoint).ToArray(); } }

        // Start / accept: an independent asynchronous handler serves each connection.
        public void Start(IPAddress address, int port)
        {
            if (IsRunning) throw new InvalidOperationException("Server is already running.");
            var listener = new TcpListener(address, port);
            listener.Start();
            _listener = listener;
            _stopTask = null;
            _cts = new CancellationTokenSource();
            _acceptTask = AcceptLoopAsync(_cts.Token);
        }

        private async Task AcceptLoopAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var socket = await _listener.AcceptTcpClientAsync(token).ConfigureAwait(false);
                    var connection = new LineConnection(socket);
                    // Task.Run also ensures a handler cannot finish before it is registered.
                    lock (_clientsLock) _clients.Add(connection, Task.Run(() => HandleClientAsync(connection, token)));
                    ClientsChanged?.Invoke();
                    Message?.Invoke("Connected: " + connection.Endpoint);
                }
            }
            catch (Exception ex) when (token.IsCancellationRequested && (ex is OperationCanceledException || ex is SocketException || ex is ObjectDisposedException)) { }
            catch (Exception ex) { ErrorLog.Write("Server accept", ex); Message?.Invoke("Accept error: " + ex.Message); }
        }

        private async Task HandleClientAsync(LineConnection connection, CancellationToken token)
        {
            try
            {
                string line;
                while ((line = await connection.ReadAsync(token).ConfigureAwait(false)) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    Message?.Invoke(line);
                    await BroadcastAsync(line, token).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (token.IsCancellationRequested) { _ = ex; }
            catch (Exception ex) { ErrorLog.Write("Client handler", ex); Message?.Invoke("Client error: " + ex.Message); }
            finally
            {
                lock (_clientsLock) _clients.Remove(connection);
                connection.Dispose();
                ClientsChanged?.Invoke();
                Message?.Invoke("Disconnected: " + connection.Endpoint);
            }
        }

        // Snapshot under lock; never hold a lock during awaited network I/O.
        public async Task BroadcastAsync(string message, CancellationToken token = default)
        {
            LineConnection[] clients;
            lock (_clientsLock) clients = _clients.Keys.ToArray();
            await Task.WhenAll(clients.Select(async client =>
            {
                try
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(5));
                    await client.SendAsync(message, timeout.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested) { client.Dispose(); }
                catch (Exception ex) when (ex is System.IO.IOException || ex is SocketException || ex is ObjectDisposedException)
                { ErrorLog.Write("Broadcast", ex); client.Dispose(); }
            })).ConfigureAwait(false);
        }

        public Task StopAsync() => _stopTask ??= StopCoreAsync();

        private async Task StopCoreAsync()
        {
            if (_cts == null) return;
            var cts = _cts;
            cts.Cancel(); _listener.Stop();
            await _acceptTask.ConfigureAwait(false);
            Task[] handlers;
            lock (_clientsLock)
            {
                handlers = _clients.Values.ToArray();
                foreach (var client in _clients.Keys) client.Dispose();
            }
            await Task.WhenAll(handlers).ConfigureAwait(false);
            cts.Dispose(); _cts = null;
        }
    }
}
