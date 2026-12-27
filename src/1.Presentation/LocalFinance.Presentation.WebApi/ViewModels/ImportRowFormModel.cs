namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class ImportRowFormModel
{
    public DateOnly? Date { get; set; }

    public string Description { get; set; } = string.Empty;

    public string Amount { get; set; } = string.Empty;

    public string? Balance { get; set; }

    public bool Remove { get; set; }
}
