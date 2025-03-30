using System.Text;
using System.Security.Cryptography;

namespace AuthService.Common.Security
{
    public static class HashHelper
    {
        public static string Sha256(string input)
        {
            using var sha = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(input);
            var hash = sha.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }
    }
}
