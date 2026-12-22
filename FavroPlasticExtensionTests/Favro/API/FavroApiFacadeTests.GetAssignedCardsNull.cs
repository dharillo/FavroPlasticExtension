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
        [Test, Category("GetAssignedCards,FavroApiFacade")]
        public void GetAssignedCards_NullFilters_UseTheTodoList()
        {
            StubCards(CardsJson(CARD_ASSIGNED_WITH_COLUMN));

            sut.GetAssignedCards(null, null);

            connectionMock.Verify(x => x.Get("/cards", It.Is<NameValueCollection>(p =>
                p.Get("todoList") == "true" && p.Get("widgetCommonId") == null && p.Get("collectionId") == null)), Times.Once);
        }

        [Test, Category("GetAssignedCards,FavroApiFacade")]
        public void GetAssignedCards_NullWidgetAndCollectionGiven_FiltersByCollection()
        {
            StubCards(CardsJson(CARD_ASSIGNED_WITH_COLUMN));

            sut.GetAssignedCards("collection1", null);

            connectionMock.Verify(x => x.Get("/cards", It.Is<NameValueCollection>(p =>
                p.Get("collectionId") == "collection1" && p.Get("widgetCommonId") == null)), Times.Once);
        }
    }
}
