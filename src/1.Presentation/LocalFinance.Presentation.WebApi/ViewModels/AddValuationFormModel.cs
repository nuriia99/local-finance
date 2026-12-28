namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class AddValuationFormModel
{
    public Guid InvestmentId { get; set; }

    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public decimal Value { get; set; }
}
