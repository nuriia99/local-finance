namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class ImportPreviewViewModel
{
    public required Guid PreviewId { get; init; }

    public required string AccountName { get; init; }

    public required string InstitutionName { get; init; }

    public IReadOnlyList<ImportRowFormModel> Rows { get; init; } = [];

    public string? InstitutionWarning { get; init; }

    public string? Error { get; init; }
}
