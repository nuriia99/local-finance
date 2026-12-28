using System.Security.Cryptography;
using System.Text;

namespace LocalFinance.Infrastructure.Impl.Backup;

internal sealed class BackupKeyStore(BackupPaths paths)
{
    private static readonly byte[] OptionalEntropy = Encoding.UTF8.GetBytes("LocalFinance.Backup.v1");

    public byte[] GetOrCreateKey()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Los backups cifrados con DPAPI solo estan soportados en Windows.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(paths.KeyPath)!);
        if (File.Exists(paths.KeyPath))
        {
            return ProtectedData.Unprotect(File.ReadAllBytes(paths.KeyPath), OptionalEntropy, DataProtectionScope.CurrentUser);
        }

        var key = RandomNumberGenerator.GetBytes(32);
        var protectedKey = ProtectedData.Protect(key, OptionalEntropy, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(paths.KeyPath, protectedKey);
        return key;
    }
}
