using FluentAssertions;

using LocalFinance.Infrastructure.Impl.Storage;

using Xunit;

namespace LocalFinance.Infrastructure.Tests;

public sealed class LocalStoragePathResolverTests
{
    [Fact]
    public void Should_use_configured_directory_when_present()
    {
        var configured = Path.Combine(Path.GetTempPath(), "local-finance-tests");

        var result = LocalStoragePathResolver.ResolveDataDirectory(configured, "ignored");

        result.Should().Be(Path.GetFullPath(configured));
    }

    [Fact]
    public void Should_use_local_app_data_when_not_configured()
    {
        const string localAppData = "local-app-data";

        var result = LocalStoragePathResolver.ResolveDataDirectory(" ", localAppData);

        result.Should().Be(Path.Combine(localAppData, LocalStoragePathResolver.ApplicationFolderName));
    }

    [Fact]
    public void Should_reject_empty_local_app_data_when_not_configured()
    {
        Action act = () => LocalStoragePathResolver.ResolveDataDirectory(null, " ");

        act.Should().Throw<ArgumentException>();
    }
}
