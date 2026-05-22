using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
namespace Server
{
    class Program
    {
        static UdpClient server;
        static List<IPEndPoint> clients = new List<IPEndPoint>();
        static List<string> names = new List<string>();
        static List<string> logs = new List<string>();
        static bool logging = false;
        static string pass = "";
        static void Main()
        {
            Console.InputEncoding = Encoding.Unicode;
            Console.OutputEncoding = Encoding.Unicode;
            Console.Write("Server IP: "); string ip = Console.ReadLine();
            Console.Write("Server Port: "); int port = int.Parse(Console.ReadLine());
            Console.Write("Password (Enter to skip): "); pass = Console.ReadLine();
            server = new UdpClient(new IPEndPoint(IPAddress.Parse(ip), port));
            new Thread(Receive).Start();
            while (true)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine(@"  ______        _   _____                    ");
                Console.WriteLine(@" |  ____|      | | / ____|                   ");
                Console.WriteLine(@" | |__ __ _ ___| |_| |  __ _ __ __ _ _ __ ___ ");
                Console.WriteLine(@" |  __/ _` / __| __| | |_ | '__/ _` | '_ ` _ \");
                Console.WriteLine($" | | | (_| \\__ \\ |_| |__| | | | (_| | | | | | |");
                Console.WriteLine(@" |_|  \__,_|___/\__|\_____|_|  \__,_|_| |_| |_|");
                Console.ResetColor();
                Console.WriteLine(@"------------------------------------------------");
                Console.WriteLine(@"    FastGram v3.0 Server | Made by team 2       ");
                Console.WriteLine(@"------------------------------------------------");
                Console.WriteLine("========== SERVER INFORMATION ==========");
                Console.WriteLine($"IP: {ip}  |  Port: {port}");
                Console.WriteLine($"Password: {(pass == "" ? "OFF" : "ON")}");
                Console.WriteLine("============ CONTROL PANEL =============");
                Console.WriteLine("1. Log & Admin Chat\n2. Manage Users\n3. Shutdown");
                Console.WriteLine("========================================");
                Console.Write("Select (1-3): ");
                string choice = Console.ReadLine();
                if (choice == "1")
                {
                    Console.Clear();
                    Console.WriteLine("========== LOG & ADMIN CHAT ==========");
                    Console.WriteLine("[>] Type to chat, 'clean' to clear log, 'end' to exit.");
                    logs.ForEach(Console.WriteLine);
                    logging = true;
                    while (true)
                    {
                        string msg = Console.ReadLine();
                        if (msg == "end") break;
                        if (msg == "clean") { logs.Clear(); break; }
                        if (msg != "") { Broadcast($"[Admin]: {msg}"); logs.Add($"[Admin]: {msg}"); }
                    }
                    logging = false;
                }
                else if (choice == "2")
                {
                    Console.Clear();
                    Console.WriteLine("=== ONLINE USERS LIST ===");
                    if (clients.Count == 0) Console.WriteLine("(No one is connected)");
                    for (int i = 0; i < clients.Count; i++) Console.WriteLine($"{i}. {names[i]} ({clients[i]})");
                    Console.Write("\n[>] Enter ID to Kick (Or press Enter to return): ");
                    string input = Console.ReadLine();
                    if (int.TryParse(input, out int id) && id >= 0 && id < clients.Count)
                    {
                        byte[] kick = Encoding.UTF8.GetBytes("[KICK]|You have been kicked!");
                        server.Send(kick, kick.Length, clients[id]);
                        clients.RemoveAt(id);
                        names.RemoveAt(id);
                    }
                }
                else if (choice == "3")
                {
                    if (clients.Count > 0)
                    {
                        byte[] shutdown = Encoding.UTF8.GetBytes("[KICK]|Server has been shut down!");
                        foreach (var c in clients.ToArray()) server.Send(shutdown, shutdown.Length, c);
                        Thread.Sleep(500);
                    }
                    Environment.Exit(0);
                }
            }
        }
        static void Receive()
        {
            IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
            while (true)
            {
                try
                {
                    byte[] data = server.Receive(ref ep);
                    string msg = Encoding.UTF8.GetString(data);
                    if (msg.StartsWith("[AUTH]|"))
                    {
                        string[] p = msg.Split('|');
                        if (pass != "" && (p.Length < 3 || p[2] != pass))
                        {
                            byte[] err = Encoding.UTF8.GetBytes("[FAIL]|Incorrect Password!");
                            server.Send(err, err.Length, ep);
                            continue;
                        }
                        if (!clients.Contains(ep)) { clients.Add(ep); names.Add(p[1]); }
                        byte[] ok = Encoding.UTF8.GetBytes("[OK]");
                        server.Send(ok, ok.Length, ep);
                        Broadcast($"[+] {p[1]} joined.", ep);
                        logs.Add($"[+] {p[1]} ({ep}) connected.");
                    }
                    else if (msg.StartsWith("[FILE]|"))
                    {
                        string[] p = msg.Split('|');
                        logs.Add($"[{ep}] sent a file: {p[1]}");
                        if (logging) Console.WriteLine($"[{ep}] sent a file: {p[1]}");
                        BroadcastData(data, ep);
                    }
                    else if (msg.StartsWith("[-]"))
                    {
                        int idx = clients.IndexOf(ep);
                        if (idx != -1) { clients.RemoveAt(idx); names.RemoveAt(idx); }
                        logs.Add($"[-] {ep} left.");
                        if (logging) Console.WriteLine($"[-] {ep} left.");
                        BroadcastData(data, ep);
                    }
                    else
                    {
                        BroadcastData(data, ep);
                        logs.Add($"[{ep}] {msg}");
                        if (logging) Console.WriteLine($"[{ep}] {msg}");
                    }
                }
                catch { }
            }
        }
        static void Broadcast(string txt, IPEndPoint ignore = null) => BroadcastData(Encoding.UTF8.GetBytes(txt), ignore);
        static void BroadcastData(byte[] data, IPEndPoint ignore = null)
        {
            foreach (var c in clients.ToArray()) if (ignore == null || !c.Equals(ignore)) server.Send(data, data.Length, c);
        }
    }
}