using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Masareefy.Networking
{
    // TCP is a byte stream. One UTF-8 line is one application message.
    public sealed class LineConnection : IDisposable
    {
        public const int MaximumMessageLength = 4096;
        private readonly TcpClient _socket;
        private readonly StreamReader _reader;
        private readonly StreamWriter _writer;
        private readonly SemaphoreSlim _sendGate = new SemaphoreSlim(1, 1);
        public string Endpoint { get; }

        public LineConnection(TcpClient socket)
        {
            _socket = socket;
            Endpoint = socket.Client.RemoteEndPoint?.ToString() ?? "unknown";
            var stream = socket.GetStream();
            _reader = new StreamReader(stream, new UTF8Encoding(false, true), false, 1024, true);
            _writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true) { AutoFlush = true };
        }

        public async Task<string> ReadAsync(CancellationToken token)
        {
            // Bounded framing: reject an oversized line before allocating unlimited memory.
            var line = new StringBuilder();
            var character = new char[1];
            while (await _reader.ReadAsync(character.AsMemory(), token).ConfigureAwait(false) != 0)
            {
                if (character[0] == '\n') return line.ToString().TrimEnd('\r');
                if (line.Length >= MaximumMessageLength) throw new InvalidDataException("Message exceeds 4096 characters.");
                line.Append(character[0]);
            }
            return null; // Remote peer disconnected.
        }

        public async Task SendAsync(string message, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(message) || message.Length > MaximumMessageLength || message.Contains('\n') || message.Contains('\r'))
                throw new ArgumentException("Send one non-empty line (maximum 4096 characters).");
            // Several handlers may broadcast together; serialize writes to this connection.
            await _sendGate.WaitAsync(token).ConfigureAwait(false);
            try { await _writer.WriteLineAsync(message.AsMemory(), token).ConfigureAwait(false); }
            finally { _sendGate.Release(); }
        }

        public void Dispose() { _socket.Dispose(); }
    }
}
