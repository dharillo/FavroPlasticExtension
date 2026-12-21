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
using FavroPlasticExtension.Favro.API;
using Newtonsoft.Json;
using NUnit.Framework;

namespace FavroPlasticExtension.Favro
{
    /// <summary>
    /// Deserialization of the Favro entities not exercised by the facade fixtures.
    /// </summary>
    [TestFixture]
    public class EntityDeserializationTests
    {
        [Test]
        public void Widget_IsDeserializedFromFavroJson()
        {
            var widget = JsonConvert.DeserializeObject<Widget>(@"{ ""widgetCommonId"": ""w1"", ""organizationId"": ""o1"",
                ""collectionIds"": [""c1"", ""c2""], ""name"": ""Board"", ""type"": ""board"", ""color"": ""blue"",
                ""ownerRole"": ""owners"", ""editRole"": ""fullMembers"" }");

            Assert.Multiple(() =>
            {
                Assert.AreEqual("w1", widget.WidgetCommonId);
                Assert.AreEqual("o1", widget.OrganizationId);
                CollectionAssert.AreEqual(new[] { "c1", "c2" }, widget.CollectionIds);
                Assert.AreEqual(Widget.TYPE_BOARD, widget.Type);
                Assert.AreEqual(Widget.COLOR_BLUE, widget.Color);
                Assert.AreEqual(Widget.ROLE_OWNERS, widget.OwnerRole);
                Assert.AreEqual(Widget.ROLE_FULL_MEMBERS, widget.EditRole);
            });
        }

        [Test]
        public void Card_NestedStructures_AreDeserialized()
        {
            var card = JsonConvert.DeserializeObject<Card>(@"{ ""cardId"": ""x"", ""widgetCommonId"": ""w1"", ""sequentialId"": 7,
                ""parentCardId"": ""p"", ""isLane"": true, ""position"": 2.5,
                ""attachments"": [ { ""name"": ""f.png"", ""fileURL"": ""http://f"", ""thumbnailURL"": ""http://t"" } ],
                ""favroAttachments"": [ { ""itemCommonId"": ""i1"", ""type"": ""card"" } ],
                ""timeOnBoard"": { ""time"": 1200, ""isStopped"": true } }");

            Assert.Multiple(() =>
            {
                Assert.AreEqual(7, card.SequentialId);
                Assert.AreEqual("p", card.ParentCardId);
                Assert.IsTrue(card.IsLane);
                Assert.AreEqual(2.5, card.Position);
                Assert.AreEqual("f.png", card.Attachments.Single().Name);
                Assert.AreEqual("http://f", card.Attachments.Single().FileURL);
                Assert.AreEqual("http://t", card.Attachments.Single().ThumbnailURL);
                Assert.AreEqual(FavroAttachment.TYPE_CARD, card.FavroAttachments.Single().Type);
                Assert.AreEqual("i1", card.FavroAttachments.Single().ItemCommonId);
                Assert.AreEqual(1200, card.TimeOnBoard.Time);
                Assert.IsTrue(card.TimeOnBoard.IsStopped);
            });
        }

        [Test]
        public void CardTasklist_TasksAreDeserialized()
        {
            var list = JsonConvert.DeserializeObject<CardTasklist>(@"{ ""name"": ""List"", ""tasks"": [
                { ""name"": ""t1"", ""completed"": true }, { ""name"": ""t2"", ""completed"": false } ] }");

            Assert.AreEqual("List", list.Name);
            CollectionAssert.AreEqual(new[] { "t1", "t2" }, list.Tasks.Select(t => t.Name));
            CollectionAssert.AreEqual(new[] { true, false }, list.Tasks.Select(t => t.Completed));
        }
    }
}
