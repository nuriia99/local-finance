using System.Security.Cryptography;
using System.Text;

namespace LocalFinance.Infrastructure.Impl.Backup;

internal static class BackupCipher
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("LFBK1");

    public static byte[] Encrypt(byte[] plainBytes, byte[] key)
    {
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var cipher = new byte[plainBytes.Length];
        var tag = new byte[TagSize];
        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plainBytes, cipher, tag);

        var result = new byte[Magic.Length + NonceSize + TagSize + cipher.Length];
        Magic.CopyTo(result, 0);
        nonce.CopyTo(result, Magic.Length);
        tag.CopyTo(result, Magic.Length + NonceSize);
        cipher.CopyTo(result, Magic.Length + NonceSize + TagSize);
        return result;
    }

    public static byte[] Decrypt(byte[] encrypted, byte[] key)
    {
        if (encrypted.Length < Magic.Length + NonceSize + TagSize
            || !encrypted.AsSpan(0, Magic.Length).SequenceEqual(Magic))
        {
            throw new InvalidDataException("Backup format is invalid.");
        }

        var nonce = encrypted.AsSpan(Magic.Length, NonceSize);
        var tag = encrypted.AsSpan(Magic.Length + NonceSize, TagSize);
        var cipher = encrypted.AsSpan(Magic.Length + NonceSize + TagSize);
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(nonce, cipher, tag, plain);
        return plain;
    }
}
