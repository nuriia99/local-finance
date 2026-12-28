using System.Diagnostics;
using System.Text.Json;

using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.XCutting;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalFinance.Infrastructure.Impl.Pdf;

public sealed class PdfWorkerLayoutExtractor(
    IOptions<PdfWorkerOptions> options,
    ILogger<PdfWorkerLayoutExtractor> logger) : IPdfLayoutExtractor
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<OperationResult<PdfWorkerResponseDto>> ExtractAsync(
        byte[] pdfBytes,
        CancellationToken cancellationToken)
    {
        var workerPath = options.Value.ExecutablePath;
        if (string.IsNullOrWhiteSpace(workerPath) || !File.Exists(workerPath))
        {
            return OperationResult<PdfWorkerResponseDto>.Failure(
                "pdf_worker_not_found",
                "No se encuentra el worker PDF.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = workerPath,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = startInfo };
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(Timeout);
        var token = timeoutCts.Token;

        try
        {
            if (!process.Start())
            {
                return OperationResult<PdfWorkerResponseDto>.Failure("pdf_worker_failed", "No se pudo iniciar el worker PDF.");
            }

            var stdoutTask = process.StandardOutput.ReadToEndAsync(token);
            var stderrTask = process.StandardError.ReadToEndAsync(token);

            await process.StandardInput.BaseStream.WriteAsync(pdfBytes, token);
            await process.StandardInput.BaseStream.FlushAsync(token);
            process.StandardInput.Close();

            var stdout = await stdoutTask;
            _ = await stderrTask;
            await process.WaitForExitAsync(token);

            PdfWorkerResponseDto? response;
            try
            {
                response = JsonSerializer.Deserialize<PdfWorkerResponseDto>(stdout, JsonOptions);
            }
            catch (JsonException)
            {
                return OperationResult<PdfWorkerResponseDto>.Failure("pdf_worker_invalid_response", "El worker PDF devolvio una respuesta invalida.");
            }

            if (response is null)
            {
                return OperationResult<PdfWorkerResponseDto>.Failure("pdf_worker_invalid_response", "El worker PDF no devolvio respuesta.");
            }

            if (!string.Equals(response.Status, "ok", StringComparison.OrdinalIgnoreCase))
            {
                return OperationResult<PdfWorkerResponseDto>.Failure(
                    response.ErrorCode ?? "pdf_worker_failed",
                    "El worker PDF no pudo leer el PDF.");
            }

            return OperationResult<PdfWorkerResponseDto>.Success(response);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            logger.LogWarning("PDF worker timed out or was cancelled.");
            return OperationResult<PdfWorkerResponseDto>.Failure("pdf_worker_timeout", "El worker PDF tardo demasiado.");
        }
        catch (Exception exception)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            logger.LogError("PDF worker failed: {ErrorType}", exception.GetType().Name);
            return OperationResult<PdfWorkerResponseDto>.Failure("pdf_worker_failed", "No se pudo procesar el PDF.");
        }
    }
}
