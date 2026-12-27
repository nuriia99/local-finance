using LocalFinance.Domain.Accounts;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class AccountFormModel
{
    public Guid LedgerId { get; set; }

    public Guid? InstitutionId { get; set; }

    public string Name { get; set; } = string.Empty;

    public AccountType Type { get; set; } = AccountType.Checking;

    public decimal OpeningBalance { get; set; }
}
