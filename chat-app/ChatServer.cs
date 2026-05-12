using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ChatApp;

internal sealed class ChatServer : IDisposable
{
    private readonly TcpListener _listener;
    private readonly List<TcpClient> _clients = [];
    private readonly CancellationTokenSource _cts = new();
    private volatile bool _running;

    public ChatServer(int port)
    {
        _listener = new TcpListener(IPAddress.Any, port);
    }

    public async Task StartAsync()
    {
        _running = true;
        _listener.Start();
        Console.WriteLine($"[SERVER] Listening on port {((IPEndPoint)_listener.LocalEndpoint).Port}");

        _ = Task.Run(() => AcceptClientsAsync());

        Console.WriteLine("[SERVER] Type /q to stop");
        while (_running)
        {
            string? input = Console.ReadLine();
            if (input == "/q")
            {
                Stop();
            }
        }
    }

    private async Task AcceptClientsAsync()
    {
        while (_running)
        {
            try
            {
                TcpClient client = await _listener.AcceptTcpClientAsync(_cts.Token);
                lock (_clients) _clients.Add(client);
                Console.WriteLine($"[SERVER] Client connected ({_clients.Count} total)");
                _ = Task.Run(() => HandleClientAsync(client));
            }
            catch (ObjectDisposedException) { break; }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task HandleClientAsync(TcpClient client)
    {
        NetworkStream stream = client.GetStream();
        byte[] buffer = new byte[65536];

        try
        {
            while (_running)
            {
                int read = await stream.ReadAsync(buffer, 0, buffer.Length, _cts.Token);
                if (read == 0) break;

                byte[] msg = new byte[read];
                Array.Copy(buffer, msg, read);

                lock (_clients)
                {
                    foreach (TcpClient other in _clients)
                    {
                        if (other != client && other.Connected)
                        {
                            try
                            {
                                other.GetStream().Write(msg, 0, msg.Length);
                            }
                            catch { }
                        }
                    }
                }
            }
        }
        catch { }
        finally
        {
            lock (_clients) _clients.Remove(client);
            client.Close();
            Console.WriteLine($"[SERVER] Client disconnected ({_clients.Count} remaining)");
        }
    }

    public void Stop()
    {
        _running = false;
        _cts.Cancel();
        lock (_clients)
        {
            foreach (TcpClient c in _clients) c.Close();
            _clients.Clear();
        }
        _listener.Stop();
    }

    public void Dispose()
    {
        Stop();
        _cts.Dispose();
    }
}
