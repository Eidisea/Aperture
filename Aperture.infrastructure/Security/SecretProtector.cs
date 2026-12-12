using System.Security.Cryptography;
using System.Text;

namespace Aperture.Infrastructure.Security
{
    /// <summary>
    /// Encryption at rest for secrets the API keeps in a database (plan decision 12; RET-02 the Gmail refresh tokens, SEC-06 the
    /// tenant SQL passwords). AES-256-GCM with one 32-byte key from configuration <c>Secrets:MasterKey</c> (Base64): user secrets
    /// on the laptop, the host's configuration when hosted. Output: <c>v1:</c> + Base64(12-byte nonce | ciphertext | 16-byte tag).
    /// A changed key or an altered value fails to decrypt (CryptographicException); it never returns wrong text.
    /// </summary>
    public sealed class SecretProtector
    {
        public const string ConfigKey = "Secrets:MasterKey";
        private const string Prefix = "v1:";
        private const int NonceSize = 12, TagSize = 16;
        private readonly byte[] _key;

        public SecretProtector(byte[] key)
        {
            if (key == null || key.Length != 32) throw new ArgumentException("Secrets:MasterKey must be 32 bytes in Base64.", nameof(key));
            _key = (byte[])key.Clone();
        }

        /// <summary>The protector from a Base64 key, or null when the key is missing or not 32 bytes (the email routes then answer 503).</summary>
        public static SecretProtector? FromBase64(string? base64)
        {
            if (string.IsNullOrWhiteSpace(base64)) return null;
            try
            {
                var key = Convert.FromBase64String(base64.Trim());
                return key.Length == 32 ? new SecretProtector(key) : null;
            }
            catch (FormatException) { return null; }
        }

        public string Protect(string plain)
        {
            ArgumentNullException.ThrowIfNull(plain);
            var data = Encoding.UTF8.GetBytes(plain);
            var output = new byte[NonceSize + data.Length + TagSize];
            var nonce = output.AsSpan(0, NonceSize);
            RandomNumberGenerator.Fill(nonce);
            using var aes = new AesGcm(_key, TagSize);
            aes.Encrypt(nonce, data, output.AsSpan(NonceSize, data.Length), output.AsSpan(NonceSize + data.Length, TagSize));
            return Prefix + Convert.ToBase64String(output);
        }

        public string Unprotect(string cipher)
        {
            if (cipher == null || !cipher.StartsWith(Prefix, StringComparison.Ordinal))
                throw new CryptographicException("Not a protected value.");
            byte[] input;
            try { input = Convert.FromBase64String(cipher.Substring(Prefix.Length)); }
            catch (FormatException) { throw new CryptographicException("Not a protected value."); }
            if (input.Length < NonceSize + TagSize) throw new CryptographicException("Not a protected value.");
            var length = input.Length - NonceSize - TagSize;
            var plain = new byte[length];
            using var aes = new AesGcm(_key, TagSize);
            aes.Decrypt(input.AsSpan(0, NonceSize), input.AsSpan(NonceSize, length), input.AsSpan(NonceSize + length, TagSize), plain);
            return Encoding.UTF8.GetString(plain);
        }
    }
}
