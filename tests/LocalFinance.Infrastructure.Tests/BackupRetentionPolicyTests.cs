using FluentAssertions;

using LocalFinance.Application.Contracts.Backup;
using LocalFinance.Infrastructure.Impl.Backup;

using Xunit;

namespace LocalFinance.Infrastructure.Tests;

public sealed class BackupRetentionPolicyTests
{
    [Fact]
    public void Multiple_backups_same_day_should_keep_latest_only()
    {
        var date = new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);
        var backups = Enumerable.Range(0, 8)
            .Select(index => new BackupFileDto($"backup-{index}.lfbak", date.AddMinutes(index), 100))
            .ToArray();

        var keep = BackupRetentionPolicy.SelectFilesToKeep(backups);

        keep.Should().ContainSingle().Which.FileName.Should().Be("backup-7.lfbak");
    }

    [Fact]
    public void Thirteen_monthly_backups_should_keep_last_twelve()
    {
        var start = new DateTimeOffset(2025, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var backups = Enumerable.Range(0, 13)
            .Select(index => new BackupFileDto($"month-{index}.lfbak", start.AddMonths(index), 100))
            .ToArray();

        var keep = BackupRetentionPolicy.SelectFilesToKeep(backups);

        keep.Should().HaveCount(12);
        keep.Should().NotContain(backup => backup.FileName == "month-0.lfbak");
        keep.Should().Contain(backup => backup.FileName == "month-12.lfbak");
    }

    [Fact]
    public void Latest_backup_should_always_be_kept()
    {
        var today = new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);
        var backups = Enumerable.Range(0, 40)
            .Select(index => new BackupFileDto($"day-{index}.lfbak", today.AddDays(-index), 100))
            .ToArray();

        var keep = BackupRetentionPolicy.SelectFilesToKeep(backups);

        keep.Should().Contain(backup => backup.FileName == "day-0.lfbak");
        keep.Should().OnlyContain(backup => backups.Contains(backup));
    }
}
