using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.RegularExpressions;

Console.WriteLine("=== FILE SERVER PERFORMANCE TESTER ===");

Console.Write("Number of requests (default 100): ");
string? inputN = Console.ReadLine();

if (!int.TryParse(inputN, out int requestCount))
    requestCount = 100;

Console.Write("Max parallel downloads (default 5): ");
string? inputP = Console.ReadLine();

if (!int.TryParse(inputP, out int parallelism))
    parallelism = 5;

Uri baseUri = new("http://localhost:5050/");

using HttpClient client = new()
{
    BaseAddress = baseUri
};

Console.WriteLine();
Console.WriteLine("Fetching file list from server...");

string html = await client.GetStringAsync("/");

List<string> files = Regex.Matches(html, "href=\"([^\"]+)\"")
    .Select(m => Path.GetFileName(m.Groups[1].Value))
    .Distinct()
    .ToList();

if (files.Count == 0)
{
    Console.WriteLine("No files found.");
    return;
}

Console.WriteLine();
Console.WriteLine("Available files:");

foreach (string file in files)
{
    Console.WriteLine($"- {file}");
}

Console.WriteLine();

string downloadFolder = Path.Combine(
    Directory.GetCurrentDirectory(),
    "Downloads");

Directory.CreateDirectory(downloadFolder);

int ok = 0;
int failed = 0;

ConcurrentDictionary<string, bool> downloaded = new();

Stopwatch sw = Stopwatch.StartNew();

ParallelOptions options = new()
{
    MaxDegreeOfParallelism = parallelism
};

Console.WriteLine();
Console.WriteLine("Starting parallel downloads...");
Console.WriteLine();

await Parallel.ForAsync(0, requestCount, options, async (i, token) =>
{
    try
    {
        string fileName = files[i % files.Count];

        byte[] data = await client.GetByteArrayAsync(fileName, token);

        string localPath = Path.Combine(
            downloadFolder,
            $"{i}_{fileName}");

        await File.WriteAllBytesAsync(localPath, data, token);

        downloaded.TryAdd(fileName, true);

        Interlocked.Increment(ref ok);

        Console.WriteLine($"Downloaded: {fileName}");
    }
    catch
    {
        Interlocked.Increment(ref failed);
    }
});

sw.Stop();

Console.WriteLine();
Console.WriteLine("=== TEST COMPLETE ===");
Console.WriteLine($"Requests: {requestCount}");
Console.WriteLine($"Successful: {ok}");
Console.WriteLine($"Failed: {failed}");
Console.WriteLine($"Distinct files: {downloaded.Count}");
Console.WriteLine($"Total time: {sw.Elapsed.TotalSeconds:F2} s");
Console.WriteLine($"Average request: {sw.Elapsed.TotalMilliseconds / requestCount:F2} ms");
Console.WriteLine($"Requests/sec: {requestCount / sw.Elapsed.TotalSeconds:F2}");
Console.WriteLine();
Console.WriteLine($"Downloads saved in:");
Console.WriteLine(downloadFolder);

Console.WriteLine();
Console.WriteLine("Press any key to exit...");
Console.ReadKey();