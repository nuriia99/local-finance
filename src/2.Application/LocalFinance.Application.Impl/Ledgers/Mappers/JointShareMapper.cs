using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;

namespace LocalFinance.Application.Impl.Ledgers.Mappers;

internal static class JointShareMapper
{
    public static JointShareDto Map(JointShare share, IReadOnlyDictionary<Guid, Profile> profiles) =>
        new(
            share.LedgerId,
            share.ProfileId,
            profiles.GetValueOrDefault(share.ProfileId)?.Name ?? "Desconocido",
            share.ShareBasisPoints,
            share.ValidFrom);
}
