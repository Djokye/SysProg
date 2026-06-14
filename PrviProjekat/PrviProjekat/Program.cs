using System;

namespace FileServer;

internal class Program
{
    static void Main(string[] args)
    {
        WebServer.Start();

        Console.WriteLine("Press ENTER to stop server...");
        Console.ReadLine();

        WebServer.Stop();
    }
}