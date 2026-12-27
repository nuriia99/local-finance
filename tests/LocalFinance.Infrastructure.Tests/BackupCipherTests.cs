using System.Security.Cryptography;

using FluentAssertions;

using LocalFinance.Infrastructure.Impl.Backup;

using Xunit;

namespace LocalFinance.Infrastructure.Tests;

public sealed class BackupCipherTests
{
    [Fact]
    public void Encrypt_and_decrypt_should_roundtrip()
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var plain = "contenido de backup"u8.ToArray();

        var encrypted = BackupCipher.Encrypt(plain, key);

        encrypted.Should().NotEqual(plain);
        BackupCipher.Decrypt(encrypted, key).Should().Equal(plain);
    }

    [Fact]
    public void Decrypt_should_reject_invalid_format_and_tampered_data()
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var encrypted = BackupCipher.Encrypt("datos"u8.ToArray(), key);
        encrypted[^1] ^= 0xFF;

        var invalidFormat = () => BackupCipher.Decrypt("invalid"u8.ToArray(), key);
        var tampered = () => BackupCipher.Decrypt(encrypted, key);

        invalidFormat.Should().Throw<InvalidDataException>();
        tampered.Should().Throw<CryptographicException>();
    }
}
