//  Favro Plastic Extension
//  Copyright(C) 2026  David Harillo Sánchez
//
//  This program is free software: you can redistribute it and/or modify
//  it under the terms of the GNU Lesser General Public License as published
//  by the Free Software Foundation, either version 3 of the License, or
//  any later version.
//
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY; without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
//  GNU Lesser General Public License for more details in the project root.
//
//  You should have received a copy of the GNU Lesser General Public License
//  along with this program. If not, see<https://www.gnu.org/licenses/>

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Codice.Client.IssueTracker.FavroExtension
{
    /// <summary>
    /// Reads the passwords that the Plastic SCM client stores for "Password" configuration parameters.
    /// The client keeps them as <c>|SoC|</c> followed by the Base64 of a TripleDES-encrypted UTF-16 text,
    /// using a fixed, well-known key. It is obfuscation rather than protection, and the format is not part of
    /// the extension SDK (the old utils.dll that exposed it is no longer distributed), so it is reimplemented here.
    /// </summary>
    internal static class PasswordProtection
    {
        internal const string PREFIX = "|SoC|";

        private const string PASSPHRASE = "defaultUser";
        private static readonly byte[] SALT = Encoding.ASCII.GetBytes("Ivan Medvedev");

        /// <summary>Returns the clear text, or the same value if it is not in the client's encrypted format.</summary>
        public static string Decrypt(string storedPassword)
        {
            if (storedPassword == null || !storedPassword.StartsWith(PREFIX, StringComparison.Ordinal))
            {
                return storedPassword;
            }
            var cipherData = Convert.FromBase64String(storedPassword.Substring(PREFIX.Length));
            return Encoding.Unicode.GetString(Transform(cipherData, encrypt: false));
        }

        public static string Encrypt(string clearText)
        {
            var cipherData = Transform(Encoding.Unicode.GetBytes(clearText), encrypt: true);
            return PREFIX + Convert.ToBase64String(cipherData);
        }

        private static byte[] Transform(byte[] data, bool encrypt)
        {
            using (var keyDerivation = new PasswordDeriveBytes(PASSPHRASE, SALT))
            using (var algorithm = TripleDES.Create())
            {
                algorithm.Key = keyDerivation.GetBytes(24);
                algorithm.IV = keyDerivation.GetBytes(8);
                using (var transform = encrypt ? algorithm.CreateEncryptor() : algorithm.CreateDecryptor())
                {
                    return transform.TransformFinalBlock(data, 0, data.Length);
                }
            }
        }
    }
}
