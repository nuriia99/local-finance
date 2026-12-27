namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class ConfirmImportFormModel
{
    public Guid PreviewId { get; set; }

    public string AccountName { get; set; } = string.Empty;

    public string InstitutionName { get; set; } = string.Empty;

    public List<ImportRowFormModel> Rows { get; set; } = [];
}
