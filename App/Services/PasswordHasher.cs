using System;
using System.Security.Cryptography;
using System.Text;

namespace VeloDrive.Services
{
    /// <summary>Пароли в БД хранятся как SHA-256(соль + пароль) в шестнадцатеричном виде.</summary>
    public static class PasswordHasher
    {
        public static string Hash(string password, string salt)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(salt + password);
            byte[] hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash);
        }

        public static bool Verify(string password, string salt, string expectedHash)
        {
            string actualHash = Hash(password, salt);
            return string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase);
        }
    }
}
