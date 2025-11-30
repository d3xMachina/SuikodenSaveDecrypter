using System.Security.Cryptography;
using System.Text;

namespace SuikodenSaveDecrypter;

public static class Crypto
{
    private const string Password = "auDotXSC3fCBCwQk1nQ3aT7Xe1Vk3BmG";
    private const string Header = "GR_DATA:";
    private const int SaltLength = 16;
    private const int KeyLength = 32;
    private const int IvLength = 16;
    private const int KeySize = 256;
    private const int BlockSize = 128;

    public static string Encrypt(string content)
    {
        // Generate random salt
        var salt = new byte[SaltLength];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(salt);
        }

        using var memoryStream = new MemoryStream();

        // Write salt first
        memoryStream.Write(salt, 0, salt.Length);

        // Derive key and IV from salt and password
        var (key, iv) = CreateKeyAndIV(salt);

        // Perform encryption
        using (var aes = CreateAes(key, iv))
        using (var encryptor = aes.CreateEncryptor())
        using (var cryptoStream = new CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write))
        using (var streamWriter = new StreamWriter(cryptoStream, Encoding.UTF8))
        {
            streamWriter.Write(content);
        }

        // Combine header with base64 encoded encrypted data
        if (!memoryStream.TryGetBuffer(out ArraySegment<byte> buffer))
        {
            throw new InvalidOperationException("Cannot get underlying buffer");
        }

        return Header + Convert.ToBase64String(buffer.Array!, buffer.Offset, buffer.Count);
    }

    public static string Decrypt(string content)
    {
        if (!content.StartsWith(Header))
        {
            throw new InvalidDataException("Header is missing from save file");
        }

        content = content[Header.Length..];
        var encryptedBytes = Convert.FromBase64String(content) ?? throw new InvalidDataException("Save file not encoded in base 64");

        // Derive key and IV from salt and password
        var salt = new ReadOnlySpan<byte>(encryptedBytes, 0, SaltLength);
        var (key, iv) = CreateKeyAndIV(salt);

        // Perform decryption
        using var aes = CreateAes(key, iv);
        using var decryptor = aes.CreateDecryptor();
        using var memoryStream = new MemoryStream(encryptedBytes, SaltLength, encryptedBytes.Length - SaltLength);
        using var cryptoStream = new CryptoStream(memoryStream, decryptor, CryptoStreamMode.Read);
        using var streamReader = new StreamReader(cryptoStream, Encoding.UTF8);

        return streamReader.ReadToEnd();
    }

    private static (byte[] key, byte[] iv) CreateKeyAndIV(ReadOnlySpan<byte> salt)
    {
        ReadOnlySpan<byte> password = Encoding.UTF8.GetBytes(Password);
        Span<byte> result = new byte[KeyLength + IvLength];
        Span<byte> hash = new byte[SHA256.HashSizeInBytes];
        Span<byte> tempBuffer = new byte[result.Length + password.Length + salt.Length];

        for (int index = 0; index < result.Length;)
        {
            if (index > 0)
            {
                // Add existing hash
                result[..index].CopyTo(tempBuffer);
            }

            // Add password and salt
            password.CopyTo(tempBuffer[index..]);
            salt.CopyTo(tempBuffer[(index + password.Length)..]);

            // Compute hash
            if (!SHA256.TryHashData(tempBuffer[..(index + password.Length + salt.Length)], hash, out int bytesWritten))
            {
                throw new CryptographicException("Cannot compute hash, buffer too small");
            }

            // Avoid buffer overflow
            bytesWritten = Math.Min(bytesWritten, result.Length - index);

            // Copy hash to result
            hash[..bytesWritten].CopyTo(result[index..]);

            index += bytesWritten;
        }

        // Extract key and IV from the result
        var key = new byte[KeyLength];
        var iv = new byte[IvLength];

        result[..KeyLength].CopyTo(key);
        result[KeyLength..].CopyTo(iv);

        return (key, iv);
    }

    private static Aes CreateAes(byte[] key, byte[] iv)
    {
        Aes aes = Aes.Create();

        // Configure AES settings
        aes.BlockSize = BlockSize;
        aes.KeySize = KeySize;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = key;
        aes.IV = iv;

        return aes;
    }
}
