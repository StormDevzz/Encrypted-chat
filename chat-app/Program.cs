namespace ChatApp;

internal static class Program
{
    private static async Task Main()
    {
        Console.WriteLine("=== Encrypted Chat (Rust + C#) ===");
        Console.Write("Key (or ENTER to generate): ");
        string? key = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(key))
        {
            key = CryptoBridge.GenerateKey();
            Console.WriteLine($"Generated key (save this!): {key}");
        }

        Console.WriteLine("[1] Start Server");
        Console.WriteLine("[2] Connect as Client");
        Console.Write("Choice: ");
        string? choice = Console.ReadLine();

        if (choice == "1")
        {
            Console.Write("Port: ");
            int port = int.Parse(Console.ReadLine() ?? "5555");
            using var server = new ChatServer(port);
            await server.StartAsync();
        }
        else
        {
            Console.Write("Server IP: ");
            string host = Console.ReadLine() ?? "127.0.0.1";
            Console.Write("Port: ");
            int port = int.Parse(Console.ReadLine() ?? "5555");
            using var client = new ChatClient(host, port, key);
            await client.StartAsync();
        }
    }
}
