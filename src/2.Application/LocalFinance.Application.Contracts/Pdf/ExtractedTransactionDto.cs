namespace LocalFinance.Application.Contracts.Pdf;

public sealed record ExtractedTransactionDto(
    DateOnly Date,
    string Description,
    long AmountCents,
    long? BalanceCents);
