using System.Text.Json;

using UglyToad.PdfPig;

namespace LocalFinance.Tools.PdfWorker;

internal static class Program
{
    private const int MaxBytes = 50 * 1024 * 1024;
    private const int ProtocolVersion = 1;

    public static async Task<int> Main()
    {
        var stdout = Console.OpenStandardOutput();
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        try
        {
            using var buffer = new MemoryStream();
            await CopyAsync(Console.OpenStandardInput(), buffer, MaxBytes);
            buffer.Position = 0;

            using var document = PdfDocument.Open(buffer);
            var pages = new List<PageResponse>();

            foreach (var page in document.GetPages())
            {
                var words = page.GetWords()
                    .Select(word => new WordResponse(
                        word.Text,
                        word.BoundingBox.Left,
                        word.BoundingBox.Bottom,
                        word.BoundingBox.Width,
                        word.BoundingBox.Height))
                    .ToArray();
                pages.Add(new PageResponse(page.Number, page.Width, page.Height, words));
            }

            await WriteAsync(stdout, new WorkerResponse(ProtocolVersion, "ok", null, pages), options);
            return 0;
        }
        catch (InvalidDataException)
        {
            await WriteErrorAsync(stdout, options, "pdf_too_large");
            return 2;
        }
        catch (Exception exception)
        {
            await Console.Error.WriteLineAsync($"worker: {exception.GetType().Name}");
            await WriteErrorAsync(stdout, options, "worker_error");
            return 1;
        }
    }

    private static async Task WriteErrorAsync(Stream stdout, JsonSerializerOptions options, string errorCode)
    {
        await WriteAsync(stdout, new WorkerResponse(ProtocolVersion, "error", errorCode, null), options);
    }

    private static async Task WriteAsync(Stream stdout, WorkerResponse response, JsonSerializerOptions options)
    {
        await JsonSerializer.SerializeAsync(stdout, response, options);
        await stdout.FlushAsync();
    }

    private static async Task CopyAsync(Stream input, Stream output, int maxBytes)
    {
        var buffer = new byte[81920];
        long total = 0;
        int read;

        while ((read = await input.ReadAsync(buffer)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                throw new InvalidDataException("pdf_too_large");
            }

            await output.WriteAsync(buffer.AsMemory(0, read));
        }
    }

    private sealed record WorkerResponse(
        int ProtocolVersion,
        string Status,
        string? ErrorCode,
        IReadOnlyList<PageResponse>? Pages);

    private sealed record PageResponse(
        int Number,
        double Width,
        double Height,
        IReadOnlyList<WordResponse> Words);

    private sealed record WordResponse(
        string Text,
        double X,
        double Y,
        double Width,
        double Height);
}
