using LocalFinance.Domain.Investments;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class CreateInvestmentFormModel
{
    public Guid LedgerId { get; set; }

    public string Name { get; set; } = string.Empty;

    public InvestmentKind Kind { get; set; } = InvestmentKind.Fund;
}
