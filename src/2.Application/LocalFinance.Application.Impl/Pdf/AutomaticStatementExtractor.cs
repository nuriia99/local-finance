using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Application.Impl.Pdf.Extraction;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Pdf;

public sealed class AutomaticStatementExtractor : IPdfStatementExtractor
{
    public OperationResult<IReadOnlyList<ExtractedTransactionDto>> Extract(PdfWorkerResponseDto response)
    {
        if (response.ProtocolVersion != 1)
        {
            return OperationResult<IReadOnlyList<ExtractedTransactionDto>>.Failure(
                "pdf_protocol_unsupported",
                "La version del worker PDF no es compatible.");
        }

        if (!string.Equals(response.Status, "ok", StringComparison.OrdinalIgnoreCase)
            || response.Pages is null
            || response.Pages.Count == 0)
        {
            return OperationResult<IReadOnlyList<ExtractedTransactionDto>>.Failure(
                response.ErrorCode ?? "pdf_no_text",
                "El PDF no contiene texto extraible.");
        }

        var lines = StatementLayoutBuilder.Build(response.Pages);
        var header = StatementHeaderDetector.FindHeader(lines);
        var rows = new List<ExtractedTransactionDto>();

        foreach (var line in lines)
        {
            if (StatementRowParser.TryExtractRow(line, header, out var row))
            {
                rows.Add(row);
            }
        }

        return rows.Count == 0
            ? OperationResult<IReadOnlyList<ExtractedTransactionDto>>.Failure(
                "pdf_no_transactions",
                "No se han detectado movimientos en el PDF.")
            : OperationResult<IReadOnlyList<ExtractedTransactionDto>>.Success(rows);
    }
}
