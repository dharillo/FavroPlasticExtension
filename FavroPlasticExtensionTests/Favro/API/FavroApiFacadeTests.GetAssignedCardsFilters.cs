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

using System.Collections.Specialized;
using Moq;
using NUnit.Framework;

namespace FavroPlasticExtension.Favro.API
{
    public partial class FavroApiFacadeTests
    {
        private const string CATEGORY_ASSIGNED_FILTERS = "GetAssignedCards,FavroApiFacade";

        private static string CardsJson(params string[] cards)
        {
            return @"{ ""pages"": 1, ""page"": 0, ""entities"": [" + string.Join(",", cards) + "] }";
        }

        private const string CARD_ASSIGNED_WITH_COLUMN = @"{ ""cardId"": ""a"", ""sequentialId"": 1, ""columnId"": ""col"", ""assignments"": [ { ""userId"": ""u"", ""completed"": false } ] }";
        private const string CARD_WITHOUT_ASSIGNMENTS = @"{ ""cardId"": ""b"", ""sequentialId"": 2, ""columnId"": ""col"", ""assignments"": [] }";
        private const string CARD_WITHOUT_COLUMN = @"{ ""cardId"": ""c"", ""sequentialId"": 3, ""assignments"": [ { ""userId"": ""u"", ""completed"": false } ] }";

        private void StubCards(string json)
        {
            connectionMock
                .Setup(x => x.Get("/cards", It.IsAny<NameValueCollection>()))
                .Returns(new Response { Content = json });
        }

        [Test, Category(CATEGORY_ASSIGNED_FILTERS)]
        public void GetAssignedCards_OnlyKeepsCardsAssignedAndInAColumn()
        {
            StubCards(CardsJson(CARD_ASSIGNED_WITH_COLUMN, CARD_WITHOUT_ASSIGNMENTS, CARD_WITHOUT_COLUMN));

            var result = sut.GetAssignedCards("", "");

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.AreEqual("a", result[0].CardId);
        }

        [Test, Category(CATEGORY_ASSIGNED_FILTERS)]
        public void GetAssignedCards_WidgetGiven_FiltersByWidget()
        {
            StubCards(CardsJson(CARD_ASSIGNED_WITH_COLUMN));

            sut.GetAssignedCards("collection1", "widget1");

            connectionMock.Verify(x => x.Get("/cards", It.Is<NameValueCollection>(p =>
                p.Get("widgetCommonId") == "widget1" && p.Get("collectionId") == null && p.Get("todoList") == null &&
                p.Get("archived") == "false" && p.Get("unique") == "true")), Times.Once);
        }

        [Test, Category(CATEGORY_ASSIGNED_FILTERS)]
        public void GetAssignedCards_OnlyCollectionGiven_FiltersByCollection()
        {
            StubCards(CardsJson(CARD_ASSIGNED_WITH_COLUMN));

            sut.GetAssignedCards("collection1", "");

            connectionMock.Verify(x => x.Get("/cards", It.Is<NameValueCollection>(p =>
                p.Get("collectionId") == "collection1" && p.Get("widgetCommonId") == null && p.Get("todoList") == null)), Times.Once);
        }

        [Test, Category(CATEGORY_ASSIGNED_FILTERS)]
        public void GetAssignedCards_FilteredQueryReturnsNothing_FallsBackToTheTodoList()
        {
            connectionMock
                .Setup(x => x.Get("/cards", It.Is<NameValueCollection>(p => p.Get("todoList") == null)))
                .Returns(new Response { Content = CardsJson() });
            connectionMock
                .Setup(x => x.Get("/cards", It.Is<NameValueCollection>(p => p.Get("todoList") == "true")))
                .Returns(new Response { Content = CardsJson(CARD_ASSIGNED_WITH_COLUMN) });

            var result = sut.GetAssignedCards("collection1", "widget1");

            Assert.That(result, Has.Count.EqualTo(1));
            connectionMock.Verify(x => x.Get("/cards", It.IsAny<NameValueCollection>()), Times.Exactly(2));
        }

        [Test, Category(CATEGORY_ASSIGNED_FILTERS)]
        public void GetAssignedCards_TodoListEmpty_ReturnsEmptyWithoutLooping()
        {
            StubCards(CardsJson());

            var result = sut.GetAssignedCards("", "");

            Assert.That(result, Is.Empty);
            connectionMock.Verify(x => x.Get("/cards", It.IsAny<NameValueCollection>()), Times.Once);
        }
    }
}
