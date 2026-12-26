using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Profiles;

public sealed class ProfileService(
    IProfileRepository profiles,
    ILedgerRepository ledgers,
    IJointLedgerRepository jointLedgers,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork) : IProfileService
{
    public async Task<IReadOnlyList<ProfileDto>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await profiles.ListAsync(cancellationToken);
        return all
            .OrderBy(profile => profile.Kind == ProfileKind.Demo ? 1 : 0)
            .ThenBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToArray();
    }

    public async Task<OperationResult<ProfileDto>> CreateAsync(string name, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult<ProfileDto>.Failure("profile_name_required", "El nombre del perfil es obligatorio.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > Profile.MaxNameLength)
        {
            return OperationResult<ProfileDto>.Failure("profile_name_too_long", $"El nombre no puede superar {Profile.MaxNameLength} caracteres.");
        }

        if (await profiles.ExistsByNameAsync(trimmed, cancellationToken))
        {
            return OperationResult<ProfileDto>.Failure("profile_name_duplicate", "Ya existe un perfil con ese nombre.");
        }

        var profile = Profile.CreateReal(trimmed);
        var ledger = Ledger.CreatePersonal(profile.Id);
        var category = Category.CreateDefaultInvestment(ledger.Id);

        await profiles.AddAsync(profile, cancellationToken);
        await ledgers.AddAsync(ledger, cancellationToken);
        await categories.AddAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OperationResult<ProfileDto>.Success(ToDto(profile));
    }

    public async Task<OperationResult> DeleteAsync(Guid profileId, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetByIdAsync(profileId, cancellationToken);
        if (profile is null)
        {
            return OperationResult.Failure("profile_not_found", "El perfil no existe.");
        }

        if (profile.Kind == ProfileKind.Demo)
        {
            return OperationResult.Failure("demo_profile_cannot_be_deleted", "El perfil demo no se puede eliminar.");
        }

        if (await jointLedgers.HasAnyMembershipAsync(profileId, cancellationToken))
        {
            return OperationResult.Failure("profile_in_joint", "El perfil pertenece a una conjunta. Quitalo o elimina la conjunta antes de borrarlo.");
        }

        profiles.Remove(profile);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult> ResetDemoAsync(CancellationToken cancellationToken)
    {
        var all = await profiles.ListAsync(cancellationToken);
        var demo = all.FirstOrDefault(profile => profile.Kind == ProfileKind.Demo);
        if (demo is null)
        {
            return OperationResult.Failure("demo_profile_not_found", "No existe el perfil demo.");
        }

        var demoLedgers = await ledgers.ListByOwnerProfileAsync(demo.Id, cancellationToken);
        foreach (var ledger in demoLedgers)
        {
            ledgers.Remove(ledger);
        }

        var newLedger = Ledger.CreateDemo(demo.Id);
        var category = Category.CreateDefaultInvestment(newLedger.Id);
        await ledgers.AddAsync(newLedger, cancellationToken);
        await categories.AddAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OperationResult.Success();
    }

    private static ProfileDto ToDto(Profile profile) => new(profile.Id, profile.Name, profile.Kind);
}
