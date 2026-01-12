using System;
using System.Security.Cryptography;
using System.Text;

namespace trpolab.Security
{
    /// <summary>
    /// Обеспечивает безопасное хеширование и проверку паролей с использованием PBKDF2
    /// </summary>
    public static class PasswordHasher
    {
        private const int SaltSize = 16; // 128 bit
        private const int KeySize = 32; // 256 bit
        private const int Iterations = 10000;
        private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

        /// <summary>
        /// Хеширует пароль с использованием PBKDF2 и случайной соли
        /// </summary>
        /// <param name="password">Пароль в открытом виде</param>
        /// <returns>Хеш в кодировке Base64 вместе с солью</returns>
        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Пароль не может быть пустым", nameof(password));

            // Generate random salt
            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            // Hash password with salt
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                Iterations,
                Algorithm,
                KeySize
            );

            // Combine salt and hash
            byte[] hashBytes = new byte[SaltSize + KeySize];
            Array.Copy(salt, 0, hashBytes, 0, SaltSize);
            Array.Copy(hash, 0, hashBytes, SaltSize, KeySize);

            return Convert.ToBase64String(hashBytes);
        }

        /// <summary>
        /// Проверяет пароль на соответствие хешу
        /// </summary>
        /// <param name="password">Пароль в открытом виде для проверки</param>
        /// <param name="hashedPassword">Хеш в кодировке Base64 вместе с солью</param>
        /// <returns>True, если пароль совпадает, иначе false</returns>
        public static bool VerifyPassword(string password, string hashedPassword)
        {
            if (string.IsNullOrEmpty(password))
                return false;

            if (string.IsNullOrEmpty(hashedPassword))
                return false;

            try
            {
                byte[] hashBytes = Convert.FromBase64String(hashedPassword);

                // Extract salt
                byte[] salt = new byte[SaltSize];
                Array.Copy(hashBytes, 0, salt, 0, SaltSize);

                // Hash the input password with the extracted salt
                byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                    Encoding.UTF8.GetBytes(password),
                    salt,
                    Iterations,
                    Algorithm,
                    KeySize
                );

                // Compare hashes
                for (int i = 0; i < KeySize; i++)
                {
                    if (hashBytes[i + SaltSize] != hash[i])
                        return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Проверяет, является ли строка уже хешированным паролем
        /// </summary>
        public static bool IsPasswordHashed(string password)
        {
            if (string.IsNullOrEmpty(password))
                return false;

            try
            {
                byte[] hashBytes = Convert.FromBase64String(password);
                return hashBytes.Length == (SaltSize + KeySize);
            }
            catch
            {
                return false;
            }
        }
    }
}
