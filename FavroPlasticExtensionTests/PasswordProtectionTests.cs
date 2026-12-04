//  Favro Plastic Extension
//  Copyright(C) 2025  David Harillo Sánchez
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

using NUnit.Framework;

namespace Codice.Client.IssueTracker.FavroExtension
{
    [TestFixture]
    public class PasswordProtectionTests
    {
        // Values produced by the password encryption of the official Jira extension shipped with the client.
        [TestCase("favro-test-password", "|SoC|v2wLjByU3Mo8thgtP5oUSAczTNkIRhIaeYCfl5lCgLHR2KzPX2tV0A==")]
        [TestCase("ñandú ç 123", "|SoC|sUw3SY11rQG6pySQDrJT8rKtflModiGC")]
        public void Decrypt_ReadsValuesStoredByThePlasticClient(string expected, string stored)
        {
            Assert.That(PasswordProtection.Decrypt(stored), Is.EqualTo(expected));
        }

        [TestCase("favro-test-password", "|SoC|v2wLjByU3Mo8thgtP5oUSAczTNkIRhIaeYCfl5lCgLHR2KzPX2tV0A==")]
        [TestCase("ñandú ç 123", "|SoC|sUw3SY11rQG6pySQDrJT8rKtflModiGC")]
        public void Encrypt_ProducesTheClientFormat(string clear, string expected)
        {
            Assert.That(PasswordProtection.Encrypt(clear), Is.EqualTo(expected));
        }

        [TestCase("plain-text-password")]
        [TestCase("")]
        [TestCase(null)]
        public void Decrypt_ReturnsUnprefixedValuesUntouched(string value)
        {
            Assert.That(PasswordProtection.Decrypt(value), Is.EqualTo(value));
        }
    }
}
