using System.Net;

namespace FileServer;

public sealed class RequestQueue
{
    private readonly Queue<HttpListenerContext> queue = new();

    private readonly object locker = new();

    public void Enqueue(HttpListenerContext context)
    {
        lock (locker)
        {
            queue.Enqueue(context);

            Monitor.Pulse(locker);
        }
    }

    public HttpListenerContext Dequeue()
    {
        lock (locker)
        {
            while (queue.Count == 0)
            {
                Monitor.Wait(locker);
            }

            return queue.Dequeue();
        }
    }
}