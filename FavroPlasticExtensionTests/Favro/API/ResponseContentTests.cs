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

using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace FavroPlasticExtension.Favro.API
{
    [TestFixture]
    public class ResponseContentTests
    {
        private const string CONTENT = "{\"requestId\":\"req-1\",\"page\":0,\"pages\":1,\"entities\":[{\"id\":\"a\"},{\"id\":\"b\"}]}";

        [Test]
        public void GetRequestId_ReturnsTheRequestIdOfTheContent()
        {
            Assert.AreEqual("req-1", new Response { Content = CONTENT }.GetRequestId());
        }

        [Test]
        public void GetEntitiesString_ReturnsTheSerializedEntities()
        {
            var entities = JArray.Parse(new Response { Content = CONTENT }.GetEntitiesString());

            CollectionAssert.AreEqual(new[] { "a", "b" }, entities.Select(e => e.Value<string>("id")));
        }

        [Test]
        public void Headers_AreKeptByName()
        {
            var sut = new Response();
            sut.Headers.Add(Response.HEADER_LIMIT_MAX, "100");

            Assert.AreEqual("100", sut.Headers["X-RateLimit-Limit"]);
        }
    }
}
