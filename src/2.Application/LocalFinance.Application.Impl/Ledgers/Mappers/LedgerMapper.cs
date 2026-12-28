using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;

namespace LocalFinance.Application.Impl.Ledgers.Mappers;

internal static class LedgerMapper
{
    public static LedgerDto Map(Ledger ledger, IReadOnlyDictionary<Guid, Profile> profiles)
    {
        var ownerName = ledger.OwnerProfileId is { } ownerId
            ? profiles.GetValueOrDefault(ownerId)?.Name
            : null;

        return new LedgerDto(ledger.Id, ledger.Kind, ledger.Name, ledger.OwnerProfileId, ownerName);
    }
}
