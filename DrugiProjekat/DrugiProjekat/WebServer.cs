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

    public static Task StartAsync()
    {
        listener.Prefixes.Add("http://localhost:5050/");
        listener.Start();

        Logger.Info("Server started.");

        Task.Run(ListenAsync);

        for (int i = 0; i < WorkerCount; i++)
        {
            Task.Run(WorkerAsync);
        }

        return Task.CompletedTask;
    }

    private static async Task ListenAsync()
    {
        while (running)
        {
            try
            {
                HttpListenerContext context =
                    await listener.GetContextAsync();

                Logger.Info("Request received.");

                requestQueue.Enqueue(context);
            }
            catch (Exception ex)
            {
                Logger.Info(ex.Message);
            }
        }
    }

    private static async Task WorkerAsync()
    {
        while (running)
        {
            HttpListenerContext context = requestQueue.Dequeue();

            Task requestTask = HandleRequestAsync(context);

            requestTask.ContinueWith(t =>
            {
                if (t.IsCompletedSuccessfully)
                {
                    Logger.Info("Request completed.");
                }

                if (t.IsFaulted)
                {
                    Logger.Info($"ERROR: {t.Exception?.GetBaseException().Message}");
                }
            });

            await requestTask;
        }
    }

    private static async Task HandleRequestAsync(HttpListenerContext context)
    {
        string path = context.Request.Url.AbsolutePath;

        if (path == "/")
        {
            await ReturnFileListAsync(context);
        }
        else
        {
            await DownloadFileAsync(context, path);
        }
    }

    private static async Task ReturnFileListAsync(HttpListenerContext context)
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

        await context.Response.OutputStream.WriteAsync(buffer);

        context.Response.Close();

        Logger.Info("File list sent.");
    }

    private static async Task DownloadFileAsync(HttpListenerContext context, string path)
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

        byte[] fileBytes = await cache.GetOrAddAsync(fileName, async () =>
        {
            Logger.Info($"Reading from disk: {fileName}");

            return await File.ReadAllBytesAsync(fullPath);
        });

        context.Response.ContentType = "application/octet-stream";

        context.Response.AddHeader(
            "Content-Disposition",
            $"attachment; filename=\"{fileName}\"");

        await context.Response.OutputStream.WriteAsync(fileBytes);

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