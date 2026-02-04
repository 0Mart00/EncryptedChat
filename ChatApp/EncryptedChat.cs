using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

class EncryptedChat
{
    // Fix 32 byte-os kulcs és 16 byte-os IV (AES-256)
    private static readonly byte[] Key = Encoding.UTF8.GetBytes("12345678901234567890123456789012");
    private static readonly byte[] IV = Encoding.UTF8.GetBytes("1234567890123456");

    static async Task Main(string[] args)
    {
        Console.Title = "Decentralizált Titkosított Chat";
        Console.WriteLine("--- P2P Chat Indítása ---");

        Console.Write("Saját port (pl. 5000): ");
        if (!int.TryParse(Console.ReadLine(), out int localPort)) localPort = 5000;

        // Szerver szál indítása
        _ = Task.Run(() => StartListening(localPort));

        Console.Write("Partner IP (ha csatlakozni akarsz, egyébként ENTER): ");
        string remoteIp = Console.ReadLine();

        if (!string.IsNullOrEmpty(remoteIp))
        {
            Console.Write("Partner port: ");
            if (int.TryParse(Console.ReadLine(), out int remotePort))
            {
                await StartChatting(remoteIp, remotePort);
            }
        }
        else
        {
            Console.WriteLine("Várakozás bejövő kapcsolatra...");
            await Task.Delay(-1); // Végtelen várakozás
        }
    }

    private static async Task StartListening(int port)
    {
        TcpListener listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        try
        {
            while (true)
            {
                TcpClient client = await listener.AcceptTcpClientAsync();
                _ = HandleCommunication(client); // Minden klienst külön szálon kezelünk
            }
        }
        catch (Exception ex) { Console.WriteLine("Szerver hiba: " + ex.Message); }
    }

    private static async Task StartChatting(string ip, int port)
    {
        try
        {
            TcpClient client = new TcpClient();
            await client.ConnectAsync(ip, port);
            await HandleCommunication(client);
        }
        catch (Exception ex) { Console.WriteLine($"Kapcsolódási hiba: {ex.Message}"); }
    }

    private static async Task HandleCommunication(TcpClient client)
    {
        Console.WriteLine("\n[Kapcsolat létrejött!]");

        using (NetworkStream stream = client.GetStream())
        {
            // Üzenet fogadása (külön szálon)
            var receiveTask = Task.Run(async () =>
            {
                byte[] buffer = new byte[4096];
                try
                {
                    while (true)
                    {
                        int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                        if (bytesRead == 0) break;

                        byte[] encryptedData = new byte[bytesRead];
                        Array.Copy(buffer, encryptedData, bytesRead);

                        string decrypted = Decrypt(encryptedData);
                        Console.ForegroundColor = ConsoleColor.Cyan;
                        Console.WriteLine($"\nPartner: {decrypted}");
                        Console.ResetColor();
                    }
                }
                catch { }
                Console.WriteLine("\n[Partner lecsatlakozott]");
            });

            // Üzenet küldése (fő szálon)
            while (true)
            {
                string message = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(message)) continue;

                byte[] encrypted = Encrypt(message);
                await stream.WriteAsync(encrypted, 0, encrypted.Length);
            }
        }
    }

    private static byte[] Encrypt(string plainText)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = Key;
            aes.IV = IV;
            using (var encryptor = aes.CreateEncryptor())
            {
                byte[] data = Encoding.UTF8.GetBytes(plainText);
                return encryptor.TransformFinalBlock(data, 0, data.Length);
            }
        }
    }

    private static string Decrypt(byte[] cipherText)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = Key;
            aes.IV = IV;
            using (var decryptor = aes.CreateDecryptor())
            {
                byte[] data = decryptor.TransformFinalBlock(cipherText, 0, cipherText.Length);
                return Encoding.UTF8.GetString(data);
            }
        }
    }
}