using System.Collections.Concurrent;

using LocalFinance.Application.Contracts.Pdf;

namespace LocalFinance.Application.Impl.Imports;

public sealed record ImportPreview(
    Guid Id,
    Guid LedgerId,
    Guid AccountId,
    string AccountName,
    Guid InstitutionId,
    string InstitutionName,
    string SourceSha256,
    IReadOnlyList<ExtractedTransactionDto> Transactions,
    DateTimeOffset CreatedAt);

public sealed class ImportPreviewStore
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);
    private readonly ConcurrentDictionary<Guid, ImportPreview> _previews = new();

    public Guid Add(
        Guid ledgerId,
        Guid accountId,
        string accountName,
        Guid institutionId,
        string institutionName,
        string sourceSha256,
        IReadOnlyList<ExtractedTransactionDto> transactions)
    {
        RemoveExpired();
        var preview = new ImportPreview(
            Guid.NewGuid(),
            ledgerId,
            accountId,
            accountName,
            institutionId,
            institutionName,
            sourceSha256,
            transactions,
            DateTimeOffset.UtcNow);
        _previews[preview.Id] = preview;
        return preview.Id;
    }

    public bool TryTake(Guid id, out ImportPreview preview)
    {
        RemoveExpired();
        if (_previews.TryRemove(id, out var found) && DateTimeOffset.UtcNow - found.CreatedAt <= Lifetime)
        {
            preview = found;
            return true;
        }

        preview = default!;
        return false;
    }

    private void RemoveExpired()
    {
        var cutoff = DateTimeOffset.UtcNow - Lifetime;
        foreach (var pair in _previews.Where(pair => pair.Value.CreatedAt < cutoff))
        {
            _previews.TryRemove(pair.Key, out _);
        }
    }
}
