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
using System.Collections.Specialized;
using NUnit.Framework;

namespace FavroPlasticExtension.Favro.API
{
    /// <summary>
    /// Tests of the <see cref="Connection"/> paths that finish before any HTTP request is made.
    /// </summary>
    [TestFixture]
    public class ConnectionTests
    {
        private Connection sut;

        [SetUp]
        public void PreTest()
        {
            sut = new Connection("user@example.com", "secret");
        }

        [Test]
        public void Constructor_NullUser_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new Connection(null, "secret"));
        }

        [Test]
        public void Constructor_NullPassword_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new Connection("user@example.com", null));
        }

        [Test]
        public void Constructor_SetsDefaults()
        {
            Assert.Multiple(() =>
            {
                Assert.AreEqual("user@example.com", sut.UserEmail);
                Assert.AreEqual(string.Empty, sut.OrganizationId);
                Assert.AreEqual(100, sut.RemainingRequest);
                Assert.AreEqual(100, sut.RequestLimit);
            });
        }

        [Test]
        public void OrganizationId_Null_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => sut.OrganizationId = null);
        }

        [Test]
        public void OrganizationId_Value_IsStored()
        {
            sut.OrganizationId = "org1";

            Assert.AreEqual("org1", sut.OrganizationId);
        }

        private static void AssertErrorResponse<TError>(Response response) where TError : Exception
        {
            Assert.IsNotNull(response);
            Assert.IsInstanceOf<TError>(response.Error);
            Assert.AreEqual(string.Empty, response.Content);
        }

        [Test]
        public void AllVerbs_NullEndpoint_ReturnAnErrorResponse()
        {
            Assert.Multiple(() =>
            {
                AssertErrorResponse<ArgumentNullException>(sut.Get(null));
                AssertErrorResponse<ArgumentNullException>(sut.Post<object>(null));
                AssertErrorResponse<ArgumentNullException>(sut.Put<object>(null));
                AssertErrorResponse<ArgumentNullException>(sut.Delete<object>(null));
            });
        }

        [TestCase("")]
        [TestCase("   ")]
        public void AllVerbs_BlankEndpoint_ReturnAnErrorResponse(string endpoint)
        {
            Assert.Multiple(() =>
            {
                AssertErrorResponse<ArgumentException>(sut.Get(endpoint));
                AssertErrorResponse<ArgumentException>(sut.Post<object>(endpoint));
                AssertErrorResponse<ArgumentException>(sut.Put<object>(endpoint));
                AssertErrorResponse<ArgumentException>(sut.Delete<object>(endpoint));
            });
        }

        [Test]
        public void AllVerbs_EndpointWithoutLeadingSlash_ReturnAnErrorResponse()
        {
            Assert.Multiple(() =>
            {
                AssertErrorResponse<ArgumentException>(sut.Get("users"));
                AssertErrorResponse<ArgumentException>(sut.Post<object>("users"));
                AssertErrorResponse<ArgumentException>(sut.Put<object>("users"));
                AssertErrorResponse<ArgumentException>(sut.Delete<object>("users"));
            });
        }

        [Test]
        public void Get_InvalidEndpointWithParameters_ReturnsAnErrorResponse()
        {
            var parameters = new NameValueCollection { { "a b", "c&d" } };

            AssertErrorResponse<ArgumentException>(sut.Get("users", parameters));
        }

        [Test]
        public void GetNextPage_NullPreviousResponse_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => sut.GetNextPage("/users", null));
        }

        [Test]
        public void GetNextPage_LastPage_ReturnsNull()
        {
            var last = new Response { Content = "{\"page\":1,\"pages\":2}" };

            Assert.IsNull(sut.GetNextPage("/users", last));
        }

        [Test]
        public void GetNextPage_ResponseWithError_ReturnsNull()
        {
            var failed = new Response { Content = "{\"page\":0,\"pages\":5}", Error = new Exception("boom") };

            Assert.IsNull(sut.GetNextPage("/users", failed));
        }

        [Test]
        public void GetNextPage_PendingPagesButInvalidEndpoint_ReturnsAnErrorResponse()
        {
            var first = new Response { Content = "{\"page\":0,\"pages\":2,\"requestId\":\"r\"}" };

            AssertErrorResponse<ArgumentException>(sut.GetNextPage("users", first));
        }
    }
}
