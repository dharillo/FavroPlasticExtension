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
using Moq;
using NUnit.Framework;

namespace FavroPlasticExtension.Favro.API
{
    public partial class FavroApiFacadeTests
    {
        private const string CATEGORY_CARD_OPERATIONS = "MoveCardToColumn,AddCommentToCard,NotImplemented,FavroApiFacade";

        [Test, Category(CATEGORY_CARD_OPERATIONS)]
        public void MoveCardToColumn_ShouldPutTheCardWithTheWidgetAndColumn()
        {
            var card = new Card { CardId = "card1", WidgetCommonId = "w1" };
            var column = new Column { ColumnId = "col1" };

            sut.MoveCardToColumn(card, column);

            connectionMock.Verify(x => x.Put("/cards/card1", It.Is<Dictionary<string, string>>(p =>
                p.Count == 2 && p["widgetCommonId"] == "w1" && p["columnId"] == "col1")), Times.Once);
        }

        [Test, Category(CATEGORY_CARD_OPERATIONS)]
        public void AddCommentToCard_ShouldPostCardAndComment()
        {
            connectionMock
                .Setup(x => x.Post(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()))
                .Returns(new Response { Content = COMMENT_RESPONSE_JSON });

            var result = sut.AddCommentToCard("common1", "hello");

            connectionMock.Verify(x => x.Post("/comments", It.Is<Dictionary<string, string>>(p =>
                p["cardCommonId"] == "common1" && p["comment"] == "hello")), Times.Once);
            Assert.AreEqual("comment1", result.CommentId);
            Assert.AreEqual("hello", result.Comment);
            Assert.AreEqual("user1", result.UserId);
        }

        private const string COMMENT_RESPONSE_JSON = @"{ ""entities"": [
            { ""commentId"": ""comment1"", ""cardCommonId"": ""common1"", ""organizationId"": ""org"", ""userId"": ""user1"", ""comment"": ""hello"", ""created"": ""2019-05-02T11:00:00.000Z"" } ] }";

        [Test, Category(CATEGORY_CARD_OPERATIONS)]
        public void NotImplementedOperations_ShouldThrowNotImplemented()
        {
            Assert.Multiple(() =>
            {
                Assert.Throws<NotImplementedException>(() => sut.GetCollection("c"));
                Assert.Throws<NotImplementedException>(() => sut.GetAllWidgets());
                Assert.Throws<NotImplementedException>(() => sut.CompleteCard("c"));
            });
        }
    }
}
