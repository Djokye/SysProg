using System.Collections.Concurrent;

namespace FileServer;

public static class Logger
{
    private static readonly BlockingCollection<string> queue = new();

    private static readonly Thread worker;

    static Logger()
    {
        worker = new Thread(ProcessQueue)
        {
            IsBackground = true
        };

        worker.Start();
    }

    private static void ProcessQueue()
    {
        foreach (var msg in queue.GetConsumingEnumerable())
        {
            Console.WriteLine(msg);
        }
    }

    public static void Info(string msg)
    {
        queue.Add($"[{DateTime.Now:HH:mm:ss}] {msg}");
    }

    public static void Stop()
    {
        queue.CompleteAdding();
        worker.Join();
    }
}