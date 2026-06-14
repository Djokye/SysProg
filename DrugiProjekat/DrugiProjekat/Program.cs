using System;
using System.Threading.Tasks;

namespace FileServer;

internal class Program
{
    static async Task Main(string[] args)
    {
        await WebServer.StartAsync();

        Console.WriteLine("Press ENTER to stop server...");
        Console.ReadLine();

        WebServer.Stop();
    }
}