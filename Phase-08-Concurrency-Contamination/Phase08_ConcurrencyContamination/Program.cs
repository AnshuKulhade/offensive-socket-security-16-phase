using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Phase08_ConcurrencyContamination
{
    public class Program
    {
        // VULNERABLE: shared static Dictionary with no locking
        static readonly Dictionary<string, string> sessionData = new();
        static readonly object consoleLock = new(); // console color safety only
        static int clientCounter = 0;

        static async Task Main()
        {
            var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listener.Bind(new IPEndPoint(IPAddress.Loopback, 9007));
            listener.Listen(50);

            Console.WriteLine("Vulnerable Server Started on 9007...\n");

            while (true)
            {
                Socket client = await listener.AcceptAsync();
                string fallbackId = $"Client-{Interlocked.Increment(ref clientCounter)}";
                _ = Task.Run(() => HandleClientAsync(client, fallbackId));
            }
        }

        static async Task HandleClientAsync(Socket client, string fallbackId)
        {
            byte[] buffer = new byte[1024];
            string clientId = fallbackId;

            try
            {
                int received = await client.ReceiveAsync(buffer, SocketFlags.None);
                if (received == 0) return;

                string raw = Encoding.UTF8.GetString(buffer, 0, received).Trim();
                int sep = raw.IndexOf('|');
                string msg = sep > 0 ? raw[(sep + 1)..] : raw;
                if (sep > 0) clientId = raw[..sep];

                // FLAW 1: write to shared static state (no lock)
                sessionData["last_user"] = clientId;
                sessionData["last_msg"] = msg;

                // Natural lightweight async work (microsecond window — no Task.Delay, no disk I/O)
                _ = await Task.Run(() => SHA256.HashData(Encoding.UTF8.GetBytes(msg)));

                // FLAW 2: read back from shared state after await
                string user = sessionData["last_user"];
                string data = sessionData["last_msg"];

                string response = $"Echo for {user}: {data}\n";
                bool isVuln = user != clientId || data != msg;

                Log(isVuln
                    ? $"[VULN | CWE-362] {clientId} -> {response.Trim()}\n"
                    : $"[OK] {clientId} -> {response.Trim()}\n", isVuln);

                await client.SendAsync(Encoding.UTF8.GetBytes(response), SocketFlags.None);
            }
            catch (SocketException ex)
            {
                Log($"[SOCKET ERROR] {clientId}: {ex.Message}\n", isVuln: false);
            }
            catch (Exception ex)
            {
                Log($"[VULN | CWE-362] {clientId} exception: {ex.GetType().Name} - {ex.Message}\n", isVuln: true);
            }
            finally
            {
                client.Close();
            }
        }

        static void Log(string text, bool isVuln)
        {
            lock (consoleLock)
            {
                if (isVuln) Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(text);
                if (isVuln) Console.ResetColor();
            }
        }
    }
}