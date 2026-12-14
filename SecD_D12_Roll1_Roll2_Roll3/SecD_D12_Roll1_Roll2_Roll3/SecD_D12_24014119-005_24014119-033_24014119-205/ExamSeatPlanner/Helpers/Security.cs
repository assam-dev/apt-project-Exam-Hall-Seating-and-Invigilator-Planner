using System;
using System.Security.Cryptography;
using System.Text;

namespace ExamSeatPlanner.Helpers
{
    public static class Security
    {
        /// <summary>SHA-256 hex digest (upper-case, 64 chars) - matches HASHBYTES in the SQL script.</summary>
        public static string Sha256(string text)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
                var sb = new StringBuilder(64);
                foreach (byte b in hash) sb.Append(b.ToString("X2"));
                return sb.ToString();
            }
        }
    }
}
