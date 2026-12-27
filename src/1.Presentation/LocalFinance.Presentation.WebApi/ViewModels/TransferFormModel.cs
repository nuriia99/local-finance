using LocalFinance.Domain.Transactions;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class TransferFormModel
{
    public Guid FromAccountId { get; set; }

    public Guid ToAccountId { get; set; }

    public TransferKind TransferKind { get; set; } = TransferKind.Internal;

    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}
