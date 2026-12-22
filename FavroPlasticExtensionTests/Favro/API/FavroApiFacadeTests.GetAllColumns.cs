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
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Net;
using Moq;
using NUnit.Framework;

namespace FavroPlasticExtension.Favro.API
{
    public partial class FavroApiFacadeTests
    {
        private const string CATEGORY_GET_ALL_COLUMNS = "GetAllColumns,FavroApiFacade";
        private const string COLUMNS_JSON = @"{ ""requestId"": ""r"", ""pages"": 1, ""page"": 0, ""entities"": [
            { ""columnId"": ""c1"", ""organizationId"": ""org"", ""widgetCommonId"": ""w1"", ""name"": ""To do"", ""position"": 0, ""cardCount"": 3, ""timeSum"": 10, ""estimationSum"": 5 },
            { ""columnId"": ""c2"", ""organizationId"": ""org"", ""widgetCommonId"": ""w1"", ""name"": ""Doing"", ""position"": 1, ""cardCount"": 0, ""timeSum"": 0, ""estimationSum"": 0 } ] }";

        [Test, Category(CATEGORY_GET_ALL_COLUMNS)]
        public void GetAllColumns_OrganizationIdNotSet_ShouldThrow()
        {
            organization = string.Empty;

            Assert.Throws<InvalidOperationException>(() => sut.GetAllColumns("w1"));
        }

        [Test, Category(CATEGORY_GET_ALL_COLUMNS)]
        public void GetAllColumns_ShouldRequestTheColumnsOfTheWidget()
        {
            connectionMock
                .Setup(x => x.Get(It.IsAny<string>(), It.IsAny<NameValueCollection>()))
                .Returns(new Response { Content = COLUMNS_JSON });

            sut.GetAllColumns("w1");

            connectionMock.Verify(x => x.Get("/columns", It.Is<NameValueCollection>(p => p.Get("widgetCommonId") == "w1")), Times.Once);
        }

        [Test, Category(CATEGORY_GET_ALL_COLUMNS)]
        public void GetAllColumns_ShouldDeserializeTheColumns()
        {
            connectionMock
                .Setup(x => x.Get(It.IsAny<string>(), It.IsAny<NameValueCollection>()))
                .Returns(new Response { Content = COLUMNS_JSON });

            var result = sut.GetAllColumns("w1");

            Assert.That(result, Has.Count.EqualTo(2));
            Assert.Multiple(() =>
            {
                Assert.AreEqual("c1", result[0].ColumnId);
                Assert.AreEqual("To do", result[0].Name);
                Assert.AreEqual("w1", result[0].WidgetCommonId);
                Assert.AreEqual("org", result[0].OrganizationId);
                Assert.AreEqual(3, result[0].CardCount);
                Assert.AreEqual(10, result[0].TimeSum);
                Assert.AreEqual(5, result[0].EstimationSum);
                Assert.AreEqual(1, result[1].Position);
                Assert.AreEqual("Doing", result[1].Name);
            });
        }
    }
}
