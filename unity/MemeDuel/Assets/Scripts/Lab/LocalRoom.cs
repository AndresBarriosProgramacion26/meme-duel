#if DUEL_ROOM_LAB
using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace MemeDuel
{
    // One instance per seat. Only call on the room controller's serialized command path.
    // Session credentials never leave this object except for the invitation code.
    internal sealed class LocalRoom : IDisposable
    {
        [Serializable]
        internal sealed class Admission
        {
#pragma warning disable CS0649
            public int v, seat;
            public string code, ticket;
            public long expires;
#pragma warning restore CS0649
        }

        internal sealed class Meter
        {
            public long httpTx, httpRx, wsTx, wsRx;
            public int txMessages, rxMessages, chunks, multiChunk, largest, sockets;
        }

        const int TimeoutMs = 12000, MaxBytes = 8 * 1024 * 1024;
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        static readonly Regex Codes = new Regex(@"\A[23456789ABCDEFGHJKLMNPQRSTUVWXYZ]{12}\z");
        static readonly Regex Tickets = new Regex(@"\A[0-9a-f]{64}\z");
        static readonly Regex Decks = new Regex(@"\A[a-z0-9-]{1,64}\z");
        readonly string address;
        readonly byte[] buffer;
        ClientWebSocket socket;
        string ticket;
        bool disposed;

        internal readonly Meter Traffic = new Meter();
        internal int Seat { get; private set; }
        internal string Invitation { get; private set; }

        internal LocalRoom(int port, int chunk = 16384)
        {
            if (port < 1 || port > 65535 || chunk < 256 || chunk > 65536)
                throw new ArgumentOutOfRangeException();
            address = "127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture) + "/v1/rooms";
            buffer = new byte[chunk];
        }

        // Pass a JSON decoder such as JsonUtility.FromJson<Admission>. Decode only, never log it.
        internal async Task AdmitAsync(string deck, string invitation, Func<string,Admission> decode,
            CancellationToken stop)
        {
            if (disposed || ticket != null) throw new InvalidOperationException();
            if (!Decks.IsMatch(deck) || (invitation != null && !Codes.IsMatch(invitation)))
                throw new ArgumentException();
            string path = invitation == null ? "" : "/" + invitation + "/join";
            var raw = Utf8.GetBytes("{\"v\":1,\"deck\":\"" + deck + "\"}");
            using (var handler = new HttpClientHandler
                { UseProxy = false, UseCookies = false, AllowAutoRedirect = false })
            using (var http = new HttpClient(handler))
            using (var post = new ByteArrayContent(raw))
            using (var timer = Deadline(stop))
            {
                http.Timeout = TimeSpan.FromMilliseconds(TimeoutMs);
                http.MaxResponseContentBufferSize = 4096;
                post.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                post.Headers.ContentLength = raw.Length;
                Traffic.httpTx += raw.Length;
                // The caller supplies JsonUtility.FromJson on the Unity thread. Keep its context here.
                using (var reply = await http.PostAsync("http://" + address + path, post, timer.Token))
                {
                    if (reply.StatusCode != HttpStatusCode.Created) throw new InvalidDataException("admission");
                    var data = await reply.Content.ReadAsByteArrayAsync();
                    Traffic.httpRx += data.Length;
                    Admission auth = decode(Utf8.GetString(data));
                    if (auth == null || auth.v != 1 || auth.seat != (invitation == null ? 0 : 1)
                        || auth.expires <= 0 || !Codes.IsMatch(auth.code ?? "") || !Tickets.IsMatch(auth.ticket ?? "")
                        || (invitation != null && auth.code != invitation)) throw new InvalidDataException("grant");
                    Seat = auth.seat;
                    Invitation = auth.code;
                    ticket = auth.ticket;
                }
            }
        }

        static CancellationTokenSource Deadline(CancellationToken stop)
        {
            var timer = CancellationTokenSource.CreateLinkedTokenSource(stop);
            timer.CancelAfter(TimeoutMs);
            return timer;
        }

        internal async Task ConnectAsync(CancellationToken stop)
        {
            if (disposed || ticket == null || socket != null) throw new InvalidOperationException();
            var client = new ClientWebSocket();
            try
            {
                client.Options.Proxy = null;
                client.Options.SetRequestHeader("Authorization", "Bearer " + ticket);
                using (var timer = Deadline(stop))
                {
                    await client.ConnectAsync(new Uri("ws://" + address + "/" + Invitation + "/ws"),
                        timer.Token).ConfigureAwait(false);
                }
                socket = client;
                Traffic.sockets++;
            }
            catch { client.Dispose(); throw; }
        }

        internal Task PlayAsync(int rev, int index, CancellationToken stop)
        {
            if (rev < 0 || rev > 3000 || index < 0) throw new ArgumentOutOfRangeException();
            return SendAsync(string.Format(CultureInfo.InvariantCulture,
                "{{\"op\":\"play\",\"rev\":{0},\"index\":{1}}}", rev, index), stop);
        }
        internal Task SyncAsync(CancellationToken stop) => SendAsync("{\"op\":\"sync\"}", stop);

        async Task SendAsync(string message, CancellationToken stop)
        {
            byte[] bytes = Utf8.GetBytes(message);
            using (var timer = Deadline(stop))
                await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, timer.Token)
                    .ConfigureAwait(false);
            Traffic.wsTx += bytes.Length;
            Traffic.txMessages++;
        }

        // A read can end inside a multi-byte Vietnamese character. Decode only after EndOfMessage.
        // Set idleLimitMs to zero if the caller provides its own session lifetime cancellation.
        internal async Task<string> ReceiveAsync(CancellationToken stop, int idleLimitMs = 0)
        {
            using (var timer = CancellationTokenSource.CreateLinkedTokenSource(stop))
            using (var bytes = new MemoryStream())
            {
                if (idleLimitMs > 0) timer.CancelAfter(idleLimitMs);
                int parts = 0;
                do
                {
                    var part = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), timer.Token)
                        .ConfigureAwait(false);
                    if (part.MessageType == WebSocketMessageType.Close)
                        throw new EndOfStreamException("room closed: " + (int)(part.CloseStatus ?? 0));
                    if (part.MessageType != WebSocketMessageType.Text || bytes.Length + part.Count > MaxBytes)
                        throw new InvalidDataException("frame");
                    parts++;
                    bytes.Write(buffer, 0, part.Count);
                    if (part.EndOfMessage) break;
                    timer.CancelAfter(TimeoutMs);
                } while (true);
                int size = checked((int)bytes.Length);
                Traffic.rxMessages++;
                Traffic.chunks += parts;
                Traffic.wsRx += size;
                if (parts > 1) Traffic.multiChunk++;
                Traffic.largest = Math.Max(Traffic.largest, size);
                return Utf8.GetString(bytes.GetBuffer(), 0, size);
            }
        }

        internal async Task DisconnectAsync(CancellationToken stop)
        {
            var client = socket;
            socket = null;
            if (client == null) return;
            using (client)
            using (var timer = Deadline(stop))
            {
                if (client.State == WebSocketState.Open || client.State == WebSocketState.CloseReceived)
                    await client.CloseAsync(WebSocketCloseStatus.NormalClosure, "", timer.Token).ConfigureAwait(false);
            }
        }

        // A broken transport cannot be reused. Keep the in-memory admission for a fresh ConnectAsync.
        internal void Abort()
        {
            var client = socket;
            socket = null;
            if (client == null) return;
            using (client) client.Abort();
        }

        public void Dispose()
        {
            disposed = true;
            socket?.Dispose();
            socket = null;
            ticket = null;
            Invitation = null;
        }
    }
}
#endif
