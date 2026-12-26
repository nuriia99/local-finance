namespace LocalFinance.Infrastructure.Impl.Storage;

public static class LocalStoragePathResolver
{
    public const string ApplicationFolderName = "LocalFinance";

    public static string ResolveDataDirectory(string? configuredDirectory, string localApplicationData)
    {
        if (!string.IsNullOrWhiteSpace(configuredDirectory))
        {
            return Path.GetFullPath(configuredDirectory.Trim());
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(localApplicationData);
        return Path.Combine(localApplicationData, ApplicationFolderName);
    }
}
