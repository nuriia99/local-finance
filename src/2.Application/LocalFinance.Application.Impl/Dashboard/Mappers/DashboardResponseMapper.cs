using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;

namespace LocalFinance.Application.Impl.Dashboard.Mappers;

internal static class DashboardResponseMapper
{
    public static DashboardDto MapDashboard(
        IReadOnlyList<Profile> selectedProfiles,
        long personalBalanceCents,
        long jointShareCents,
        long currentMonthExpensesCents,
        IReadOnlyList<DashboardCategoryDto> categories,
        IReadOnlyList<DashboardJointDto> joints)
    {
        return new DashboardDto(
            selectedProfiles.Select(MapProfile).ToArray(),
            personalBalanceCents,
            jointShareCents,
            personalBalanceCents + jointShareCents,
            currentMonthExpensesCents,
            categories,
            joints);
    }

    public static DashboardProfileDto MapProfile(Profile profile) =>
        new(profile.Id, profile.Name);

    public static DashboardJointDto MapJoint(
        Ledger joint,
        long totalBalanceCents,
        IReadOnlyList<DashboardJointMemberDto> members) =>
        new(joint.Id, joint.Name, totalBalanceCents, members);

    public static DashboardJointMemberDto MapMember(
        JointMember member,
        Profile? profile,
        int shareBasisPoints,
        long shareBalanceCents,
        long currentMonthExpenseShareCents,
        bool isSelected) =>
        new(
            member.ProfileId,
            profile?.Name ?? "Desconocido",
            shareBasisPoints,
            shareBalanceCents,
            currentMonthExpenseShareCents,
            isSelected);
}
