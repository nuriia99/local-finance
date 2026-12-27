namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class ExpenseFormModel
{
    public Guid AccountId { get; set; }

    public Guid? CategoryId { get; set; }

    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Kind { get; set; } = "expense";
}
