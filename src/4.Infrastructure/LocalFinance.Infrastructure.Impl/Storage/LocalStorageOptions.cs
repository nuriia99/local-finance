namespace LocalFinance.Infrastructure.Impl.Storage;

public sealed class LocalStorageOptions
{
    public string DataDirectory { get; set; } = string.Empty;

    public string DatabasePath { get; set; } = string.Empty;
}
