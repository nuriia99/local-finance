using FluentAssertions;

using LocalFinance.Infrastructure.Impl.Backup;

using Xunit;

namespace LocalFinance.Infrastructure.Tests;

public sealed class BackupCompressionTests
{
    [Fact]
    public void Compress_and_decompress_should_roundtrip_file()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lf-compression-{Guid.NewGuid():N}.tmp");
        var content = System.Text.Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("contenido repetido ", 100)));
        try
        {
            File.WriteAllBytes(path, content);

            var compressed = BackupCompression.CompressFile(path);

            compressed.Length.Should().BeLessThan(content.Length);
            BackupCompression.Decompress(compressed).Should().Equal(content);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
