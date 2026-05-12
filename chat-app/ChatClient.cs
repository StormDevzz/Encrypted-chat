using System.Net.Sockets;
using System.Text;

namespace ChatApp;

internal sealed class ChatClient : IDisposable
{
    private readonly string _host;
    private readonly int _port;
    private readonly string _keyBase64;
    private TcpClient? _client;
    private NetworkStream? _stream;
    private readonly CancellationTokenSource _cts = new();
    private volatile bool _running;

    public ChatClient(string host, int port, string keyBase64)
    {
        _host = host;
        _port = port;
        _keyBase64 = keyBase64;
    }

    public async Task StartAsync()
    {
        _client = new TcpClient();
        await _client.ConnectAsync(_host, _port);
        _stream = _client.GetStream();
        _running = true;

        Console.WriteLine($"[CLIENT] Connected to {_host}:{_port}");

        _ = Task.Run(() => ReceiveLoopAsync());

        Console.WriteLine("[CLIENT] Type your messages. /q to quit.");
        while (_running)
        {
            string? input = Console.ReadLine();
            if (input == "/q" || input == null) break;

            string encrypted = CryptoBridge.Encrypt(_keyBase64, input);
            byte[] data = Encoding.UTF8.GetBytes(encrypted);
            await _stream.WriteAsync(data, _cts.Token);
        }
        Stop();
    }

    private async Task ReceiveLoopAsync()
    {
        byte[] buffer = new byte[65536];
        try
        {
            while (_running)
            {
                int read = await _stream!.ReadAsync(buffer, 0, buffer.Length, _cts.Token);
                if (read == 0) break;

                string encrypted = Encoding.UTF8.GetString(buffer, 0, read);
                string decrypted = CryptoBridge.Decrypt(_keyBase64, encrypted);

                if (decrypted.StartsWith("ERROR:"))
                {
                    Console.WriteLine($"[UNREADABLE] {encrypted}");
                }
                else
                {
                    Console.WriteLine($"[MESSAGE] {decrypted}");
                }
            }
        }
        catch { }
        Console.WriteLine("[CLIENT] Disconnected from server.");
        _running = false;
    }

    public void Stop()
    {
        _running = false;
        _cts.Cancel();
        _stream?.Close();
        _client?.Close();
    }

    public void Dispose()
    {
        Stop();
        _cts.Dispose();
    }
}
