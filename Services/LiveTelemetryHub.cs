using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ApplicationSafety.Services
{
    public class LiveTelemetryHub : IDisposable
    {
        private HttpListener _listener;
        private CancellationTokenSource _cts;
        private readonly ConcurrentDictionary<Guid, HttpListenerResponse> _clients = new();

        public void Start(int port = 8081)
        {
            _cts = new CancellationTokenSource();
            _listener = new HttpListener();
            _listener.Prefixes.Add($"http://localhost:{port}/api/telemetry/stream/");

            try
            {
                _listener.Start();
                Task.Run(() => ListenAsync(_cts.Token));
                System.Diagnostics.Debug.WriteLine($"Live Telemetry Hub started on port {port}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to start Telemetry Hub: {ex.Message}");
            }
        }

        private async Task ListenAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested && _listener.IsListening)
            {
                try
                {
                    var context = await _listener.GetContextAsync();
                    var request = context.Request;
                    var response = context.Response;

                    // Allow CORS for Next.js frontend
                    response.AddHeader("Access-Control-Allow-Origin", "*");
                    response.AddHeader("Access-Control-Allow-Headers", "Content-Type");
                    response.ContentType = "text/event-stream";
                    response.AddHeader("Cache-Control", "no-cache");
                    response.AddHeader("Connection", "keep-alive");

                    // Send initial connection success
                    byte[] data = Encoding.UTF8.GetBytes("data: {\"status\":\"connected\"}\n\n");
                    await response.OutputStream.WriteAsync(data, 0, data.Length, token);
                    await response.OutputStream.FlushAsync(token);

                    var clientId = Guid.NewGuid();
                    _clients.TryAdd(clientId, response);

                    // Keep connection open until client disconnects
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            while (response.OutputStream != null)
                            {
                                await Task.Delay(5000, token); // Keep-alive ping
                                byte[] ping = Encoding.UTF8.GetBytes(":\n\n");
                                await response.OutputStream.WriteAsync(ping, 0, ping.Length, token);
                                await response.OutputStream.FlushAsync(token);
                            }
                        }
                        catch
                        {
                            _clients.TryRemove(clientId, out _);
                        }
                    }, token);
                }
                catch (HttpListenerException) { /* Listener stopped */ }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"SSE Client Error: {ex.Message}");
                }
            }
        }

        public async Task BroadcastTelemetryAsync(object telemetryData)
        {
            if (_clients.IsEmpty) return;

            string json = JsonSerializer.Serialize(telemetryData);
            byte[] data = Encoding.UTF8.GetBytes($"data: {json}\n\n");

            foreach (var kvp in _clients)
            {
                var response = kvp.Value;
                try
                {
                    await response.OutputStream.WriteAsync(data, 0, data.Length);
                    await response.OutputStream.FlushAsync();
                }
                catch
                {
                    _clients.TryRemove(kvp.Key, out _);
                }
            }
        }

        public void Dispose()
        {
            _cts?.Cancel();
            foreach (var client in _clients.Values)
            {
                try { client.Close(); } catch { }
            }
            _clients.Clear();

            if (_listener != null)
            {
                try
                {
                    if (_listener.IsListening)
                        _listener.Stop();
                    _listener.Close();
                }
                catch { }
            }
        }
    }
}
