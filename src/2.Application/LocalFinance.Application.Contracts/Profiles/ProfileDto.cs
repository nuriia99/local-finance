using LocalFinance.Domain.Profiles;

namespace LocalFinance.Application.Contracts.Profiles;

public sealed record ProfileDto(Guid Id, string Name, ProfileKind Kind);
