using System;
using System.Security.Cryptography;
using System.Text;

namespace ES.Common.Helpers
{
    /// <summary>
    /// Encrypts the passwords kept in the local files with the key of the Windows user (DPAPI):
    /// they can be read only by the same Windows user on the same computer.
    /// </summary>
    public static class PasswordProtector
    {
        private const string Prefix = "dpapi1:";
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ESS.EsMarket");

        public static bool IsProtected(string value)
        {
            return value != null && value.StartsWith(Prefix, StringComparison.Ordinal);
        }

        /// <exception cref="CryptographicException">The password can not be encrypted</exception>
        public static string Protect(string password)
        {
            if (string.IsNullOrEmpty(password)) return password;
            return Prefix + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(password), Entropy, DataProtectionScope.CurrentUser));
        }

        /// <returns>The password; a value of the previous versions, which is not encrypted, is returned as it is.
        /// null: it was encrypted by another Windows user or on another computer and has to be entered again.</returns>
        public static string Unprotect(string value)
        {
            if (!IsProtected(value)) return value;
            try
            {
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(value.Substring(Prefix.Length)), Entropy, DataProtectionScope.CurrentUser));
            }
            catch (CryptographicException)
            {
                return null;
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }
}
