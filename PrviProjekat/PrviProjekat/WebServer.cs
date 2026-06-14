using System.Net;
using System.Text;

namespace FileServer;

public static class WebServer
{
    private static readonly HttpListener listener = new();

    private static readonly RequestQueue requestQueue = new();

    private static readonly Cache cache = new();

    private static bool running = true;

    private const int WorkerCount = 5;

    private static readonly string rootFolder =
        Path.Combine(AppContext.BaseDirectory, "Shared");

    public static void Start()
    {
        listener.Prefixes.Add("http://localhost:5050/");
        listener.Start();

        Logger.Info("Server started.");

        Thread listenerThread = new(Listen)
        {
            IsBackground = true
        };

        listenerThread.Start();

        for (int i = 0; i < WorkerCount; i++)
        {
            ThreadPool.QueueUserWorkItem(_ => Worker());
        }
    }

    private static void Listen()
    {
        while (running)
        {
            try
            {
                HttpListenerContext context = listener.GetContext();

                Logger.Info("Request received.");

                requestQueue.Enqueue(context);
            }
            catch (Exception ex)
            {
                Logger.Info(ex.Message);
            }
        }
    }

    private static void Worker()
    {
        while (running)
        {
            HttpListenerContext context = requestQueue.Dequeue();

            HandleRequest(context);
        }
    }

    private static void HandleRequest(HttpListenerContext context)
    {
        try
        {
            string path = context.Request.Url.AbsolutePath;

            if (path == "/")
            {
                ReturnFileList(context);
            }
            else
            {
                DownloadFile(context, path);
            }
        }
        catch (Exception ex)
        {
            Logger.Info($"ERROR: {ex.Message}");
        }
    }

    private static void ReturnFileList(HttpListenerContext context)
    {
        string[] files = Directory.GetFiles(rootFolder);

        StringBuilder html = new();

        html.Append("<html><body>");
        html.Append("<h1>Available files</h1>");

        foreach (string file in files)
        {
            string name = Path.GetFileName(file);

            html.Append(
                $"<a href=\"http://localhost:5050/{name}\">{name}</a><br>");
        }

        html.Append("</body></html>");

        byte[] buffer = Encoding.UTF8.GetBytes(html.ToString());

        context.Response.ContentType = "text/html";

        context.Response.OutputStream.Write(buffer);

        context.Response.Close();

        Logger.Info("File list sent.");
    }

    private static void DownloadFile(HttpListenerContext context, string path)
    {
        string fileName = path.TrimStart('/');

        string fullPath = Path.Combine(rootFolder, fileName);

        if (!File.Exists(fullPath))
        {
            context.Response.StatusCode = 404;
            context.Response.Close();

            Logger.Info("File not found.");

            return;
        }

        byte[] fileBytes = cache.GetOrAdd(fileName, () =>
        {
            Logger.Info($"Reading from disk: {fileName}");

<<<<<<< HEAD
=======
            Thread.Sleep(2000);

>>>>>>> 7e40fdaba0a044a223a94962d8ea578e45006ec5
            return File.ReadAllBytes(fullPath);
        });

        context.Response.ContentType = "application/octet-stream";

        context.Response.AddHeader(
            "Content-Disposition",
            $"attachment; filename=\"{fileName}\"");

        context.Response.OutputStream.Write(fileBytes);

        context.Response.Close();

        Logger.Info($"Downloaded: {fileName}");
    }

    public static void Stop()
    {
        running = false;

        listener.Stop();

        Logger.Stop();
    }
}