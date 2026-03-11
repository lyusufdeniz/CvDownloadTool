using System.Text;
using System.Net.Http.Headers;
using System.Text.Json;
using TextCopy;
using System.Diagnostics;

Console.OutputEncoding = Encoding.UTF8;

var client = new HttpClient();

while (true)
{
    Console.BackgroundColor = ConsoleColor.Black;
    Console.Clear();

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("=== Resume Export Tool ===\n");

    Console.ForegroundColor = ConsoleColor.White;
    Console.Write("Resume URL: ");
    string resumeUrl = Console.ReadLine();

    Console.Write("Bearer Token: ");
    string token = Console.ReadLine();

    string resumeId = GetResumeId(resumeUrl);
    if (string.IsNullOrEmpty(resumeId))
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Could not extract Resume ID.\n");
        Console.ForegroundColor = ConsoleColor.White;
        continue;
    }

    Console.ForegroundColor = ConsoleColor.Gray;
    Console.WriteLine($"Resume ID: {resumeId}\n");

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);

    var json = $"{{\"resumeId\":\"{resumeId}\"}}";
    var content = new StringContent(json, Encoding.UTF8, "application/json");

    int totalBlocks = 30;
    double progress = 0;
    bool apiCompleted = false;
    HttpResponseMessage apiResponse = null;

    var apiTask = Task.Run(async () =>
    {
        apiResponse = await client.PostAsync("https://api.enhancv.com/api/export/add", content);
        apiCompleted = true;
    });

    while (!apiCompleted)
    {
        progress += 0.02;
        if (progress > 0.95) progress = 0.95;

        int filled = (int)(progress * totalBlocks);

        Console.Write("\rExporting: [");
        for (int i = 0; i < totalBlocks; i++)
        {
            if (i < filled)
            {
                if (i < totalBlocks * 0.3) Console.ForegroundColor = ConsoleColor.DarkBlue;
                else if (i < totalBlocks * 0.6) Console.ForegroundColor = ConsoleColor.Blue;
                else Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("█");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write("░");
            }
        }
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write("]");
        await Task.Delay(100);
    }

    Console.Write("\rExporting: [");
    Console.ForegroundColor = ConsoleColor.Cyan;
    for (int i = 0; i < totalBlocks; i++) Console.Write("█");
    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine("]");

    var result = await apiResponse.Content.ReadAsStringAsync();

    if (apiResponse.IsSuccessStatusCode)
    {
        var doc = JsonDocument.Parse(result);
        var url = doc.RootElement.GetProperty("downloadUrl").GetString();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\nExport Completed!");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("Download Link: " + url);

        try
        {
            ClipboardService.SetText(url);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Download link copied to clipboard!");
        }
        catch
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Could not copy to clipboard.");
        }
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("\nExport failed!");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine(result);
    }

    Console.ForegroundColor = ConsoleColor.Gray;
    Console.WriteLine("HTTP Status: " + apiResponse.StatusCode);

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.Write("\nDo you want to export another CV? (Y/N): ");
    var key = Console.ReadKey(true).Key;

    if (key == ConsoleKey.N)
    {
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("\nExiting...");
        break;
    }
}

static string GetResumeId(string url)
{
    try
    {
        var uri = new Uri(url);
        var segments = uri.Segments;
        return segments.Last().Trim('/');
    }
    catch
    {
        return null;
    }
}