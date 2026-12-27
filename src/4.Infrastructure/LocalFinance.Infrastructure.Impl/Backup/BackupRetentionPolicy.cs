using System.Globalization;

using LocalFinance.Application.Contracts.Backup;

namespace LocalFinance.Infrastructure.Impl.Backup;

internal static class BackupRetentionPolicy
{
    public const int DailyCount = 7;
    public const int WeeklyCount = 4;
    public const int MonthlyCount = 12;

    public static IReadOnlyList<BackupFileDto> SelectFilesToKeep(IReadOnlyList<BackupFileDto> backups)
    {
        if (backups.Count == 0)
        {
            return [];
        }

        var ordered = backups.OrderByDescending(backup => backup.CreatedAt).ToArray();
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var group in ordered
            .GroupBy(backup => DateOnly.FromDateTime(backup.CreatedAt.UtcDateTime))
            .OrderByDescending(group => group.Key)
            .Take(DailyCount))
        {
            keep.Add(group.First().FileName);
        }

        foreach (var group in ordered
            .GroupBy(backup => WeekKey(backup.CreatedAt.UtcDateTime))
            .OrderByDescending(group => group.Key)
            .Take(WeeklyCount))
        {
            keep.Add(group.First().FileName);
        }

        foreach (var group in ordered
            .GroupBy(backup => (backup.CreatedAt.UtcDateTime.Year, backup.CreatedAt.UtcDateTime.Month))
            .OrderByDescending(group => group.Key)
            .Take(MonthlyCount))
        {
            keep.Add(group.First().FileName);
        }

        return backups.Where(backup => keep.Contains(backup.FileName)).ToArray();
    }

    private static (int Year, int Week) WeekKey(DateTime utc) =>
        (ISOWeek.GetYear(utc), ISOWeek.GetWeekOfYear(utc));
}
