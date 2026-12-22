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
using System.Linq;
using FavroPlasticExtension.Favro.API;
using log4net;
using Moq;
using NUnit.Framework;

namespace Codice.Client.IssueTracker.FavroExtension
{
    /// <summary>
    /// Tests of the extension once connected, with the Favro connection replaced by a mock.
    /// </summary>
    [TestFixture]
    public class FavroExtensionConnectedTests
    {
        private const string ORGANIZATION = "org1";
        private const string ME = "me@example.com";
        private const string OTHER = "other@example.com";

        private Mock<ILog> logMock;
        private Mock<IFavroConnection> connectionMock;
        private string organizationsJson;
        private string cardsJson;
        private string columnsJson;
        private string prefix;
        private string suffix;

        [SetUp]
        public void PreTest()
        {
            logMock = new Mock<ILog>();
            prefix = "[GOL-";
            suffix = "]";
            organizationsJson = Entities(@"{ ""organizationId"": ""org1"", ""name"": ""Organization 1"" }");
            columnsJson = Entities(
                @"{ ""columnId"": ""col-todo"", ""name"": ""To do"" }",
                @"{ ""columnId"": ""col-doing"", ""name"": ""Doing"" }");
            cardsJson = Entities(Card("c1", 12, "col-todo", ("u-me", false)));
            connectionMock = new Mock<IFavroConnection>();
            connectionMock.SetupGet(x => x.OrganizationId).Returns(ORGANIZATION);
            connectionMock
                .Setup(x => x.Get(It.IsAny<string>(), It.IsAny<NameValueCollection>()))
                .Returns((string endpoint, NameValueCollection p) => new Response { Content = ContentFor(endpoint) });
            connectionMock
                .Setup(x => x.Post(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()))
                .Returns(new Response { Content = Entities(@"{ ""commentId"": ""cm1"" }") });
        }

        private string ContentFor(string endpoint)
        {
            switch (endpoint)
            {
                case "/organizations": return organizationsJson;
                case "/users":
                    return Entities(
                        $@"{{ ""userId"": ""u-me"", ""name"": ""Me"", ""email"": ""{ME}"" }}",
                        $@"{{ ""userId"": ""u-other"", ""name"": ""Other"", ""email"": ""{OTHER}"" }}");
                case "/columns": return columnsJson;
                case "/cards": return cardsJson;
                default: return Entities();
            }
        }

        private static string Entities(params string[] entities)
        {
            return @"{ ""requestId"": ""r"", ""page"": 0, ""pages"": 1, ""entities"": [" + string.Join(",", entities) + "] }";
        }

        private static string Card(string id, int sequentialId, string columnId, params (string user, bool completed)[] assignments)
        {
            var assigned = string.Join(",", assignments.Select(a => $@"{{ ""userId"": ""{a.user}"", ""completed"": {a.completed.ToString().ToLowerInvariant()} }}"));
            return $@"{{ ""cardId"": ""{id}"", ""cardCommonId"": ""common-{id}"", ""widgetCommonId"": ""w1"", ""columnId"": ""{columnId}"",
                ""sequentialId"": {sequentialId}, ""name"": ""Card {sequentialId}"", ""assignments"": [{assigned}] }}";
        }

        private FavroExtension CreateConnected(bool connect = true)
        {
            var parameters = new List<IssueTrackerConfigurationParameter>
            {
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_USER, ME, IssueTrackerConfigurationParameterType.User, false),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_PASSWORD, "", IssueTrackerConfigurationParameterType.Password, false),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_ORGANIZATION, ORGANIZATION, IssueTrackerConfigurationParameterType.Text, true),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_BRANCH_PREFIX, prefix, IssueTrackerConfigurationParameterType.BranchPrefix, true),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_BRANCH_SUFFIX, suffix, IssueTrackerConfigurationParameterType.BranchPrefix, true),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_DOING_COLUMN, "Doing", IssueTrackerConfigurationParameterType.Text, true),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_COLLECTION_ID, "", IssueTrackerConfigurationParameterType.Text, true),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_WIDGET_ID, "", IssueTrackerConfigurationParameterType.Text, true),
            };
            var sut = new FavroExtension(
                new IssueTrackerConfiguration(ExtensionWorkingMode.TaskOnBranch, parameters),
                logMock.Object,
                _ => connectionMock.Object);
            if (connect)
            {
                sut.Connect();
            }
            return sut;
        }

        private int CardRequests => connectionMock.Invocations.Count(i => i.Method.Name == "Get" && (string)i.Arguments[0] == "/cards");

        #region Connect / Disconnect / TestConnection
        [Test]
        public void Connect_ValidOrganization_ConnectsAndSetsTheOrganizationOnTheConnection()
        {
            var sut = CreateConnected();

            connectionMock.VerifySet(x => x.OrganizationId = ORGANIZATION, Times.Once);
            Assert.IsNotNull(sut.GetTaskForBranch("/main/[GOL-12]"));
        }

        [Test]
        public void Connect_OrganizationNotFound_StaysDisconnectedAndWarns()
        {
            organizationsJson = Entities();

            var sut = CreateConnected();

            Assert.IsNull(sut.GetTaskForBranch("/main/[GOL-12]"));
            logMock.Verify(x => x.Warn(It.Is<object>(m => m.ToString().Contains("Unable to retrieve the Favro organization"))), Times.Once);
        }

        [Test]
        public void Connect_ErrorResponse_StaysDisconnectedWithoutThrowing()
        {
            connectionMock
                .Setup(x => x.Get("/organizations", It.IsAny<NameValueCollection>()))
                .Returns(new Response { Content = "", Error = new Exception("network down") });

            var sut = CreateConnected(connect: false);

            Assert.DoesNotThrow(() => sut.Connect());
            Assert.IsNull(sut.GetTaskForBranch("/main/[GOL-12]"));
        }

        [Test]
        public void Connect_ConnectionFactoryThrows_LogsErrorAndStaysDisconnected()
        {
            var parameters = new List<IssueTrackerConfigurationParameter>
            {
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_ORGANIZATION, ORGANIZATION, IssueTrackerConfigurationParameterType.Text, true),
            };
            var sut = new FavroExtension(new IssueTrackerConfiguration(ExtensionWorkingMode.TaskOnBranch, parameters), logMock.Object,
                _ => throw new InvalidOperationException("boom"));

            Assert.DoesNotThrow(() => sut.Connect());

            logMock.Verify(x => x.Error(It.Is<object>(m => m.ToString().Contains("boom")), It.IsAny<Exception>()), Times.Once);
            Assert.That(sut.GetPendingTasks(), Is.Empty);
        }

        [Test]
        public void Connect_MalformedResponse_StaysDisconnectedWithoutThrowing()
        {
            organizationsJson = "not json";

            var sut = CreateConnected(connect: false);

            Assert.DoesNotThrow(() => sut.Connect());
            Assert.That(sut.GetPendingTasks(), Is.Empty);
        }

        [Test]
        public void Disconnect_AfterConnect_QueriesReturnNothing()
        {
            var sut = CreateConnected();

            sut.Disconnect();

            Assert.IsNull(sut.GetTaskForBranch("/main/[GOL-12]"));
            Assert.That(sut.GetPendingTasks(), Is.Empty);
        }

        [Test]
        public void Connect_CalledTwice_ReconnectsAndKeepsWorking()
        {
            var sut = CreateConnected();

            sut.Connect();

            Assert.IsNotNull(sut.GetTaskForBranch("/main/[GOL-12]"));
        }

        [Test]
        public void TestConnection_OrganizationFound_ReturnsTrue()
        {
            Assert.IsTrue(CreateConnected(connect: false).TestConnection(new IssueTrackerConfiguration(ExtensionWorkingMode.TaskOnBranch, new List<IssueTrackerConfigurationParameter>())));
        }

        [Test]
        public void TestConnection_OrganizationNotFound_ReturnsFalse()
        {
            organizationsJson = Entities();

            Assert.IsFalse(CreateConnected(connect: false).TestConnection(new IssueTrackerConfiguration(ExtensionWorkingMode.TaskOnBranch, new List<IssueTrackerConfigurationParameter>())));
        }

        [Test]
        public void TestConnection_ConnectionThrows_ReturnsFalse()
        {
            connectionMock
                .Setup(x => x.Get("/organizations", It.IsAny<NameValueCollection>()))
                .Throws(new Exception("boom"));

            Assert.IsFalse(CreateConnected(connect: false).TestConnection(new IssueTrackerConfiguration(ExtensionWorkingMode.TaskOnBranch, new List<IssueTrackerConfigurationParameter>())));
        }
        #endregion

        #region Branch name parsing
        [TestCase("[GOL-12]", "12]")]
        [TestCase("/main/[GOL-12]", "12]")]
        [TestCase("/main/task/[GOL-12] add feature", "12]")]
        [TestCase("/main/[GOL-12]-and-more", "12]")]
        public void GetTaskForBranch_BranchMatchesPrefixAndSuffix_ReturnsTheCardTask(string branch, string expectedTaskId)
        {
            var task = CreateConnected().GetTaskForBranch(branch);

            Assert.AreEqual(expectedTaskId, task.Id);
            connectionMock.Verify(x => x.Get("/cards", It.Is<NameValueCollection>(p => p.Get("cardSequentialId") == "12")), Times.Once);
        }

        [TestCase("/main/feature")]
        [TestCase("/main/")]
        [TestCase("")]
        [TestCase("/main/[GOL-12")]
        [TestCase("/main/GOL-12]")]
        [TestCase("/main/[GOL-]")]
        [TestCase("/main/[GOL-abc]")]
        [TestCase("/main/[gol-12]")]
        [TestCase("/main/[GOL-99999999999999999999]")]
        public void GetTaskForBranch_BranchDoesNotMatch_ReturnsNullWithoutQueryingCards(string branch)
        {
            var task = CreateConnected().GetTaskForBranch(branch);

            Assert.IsNull(task);
            Assert.AreEqual(0, CardRequests);
        }

        [Test]
        public void GetTaskForBranch_OnlyTheLastPathSegmentIsInspected()
        {
            Assert.IsNull(CreateConnected().GetTaskForBranch("/main/[GOL-12]/other"));
        }

        [Test]
        public void GetTaskForBranch_CustomPrefixAndSuffixWithRegexCharacters_AreEscaped()
        {
            prefix = "task.(";
            suffix = ")+";

            var task = CreateConnected().GetTaskForBranch("/main/task.(12)+");

            Assert.AreEqual("12)+", task.Id);
        }

        [Test]
        public void GetTaskForBranch_CustomPrefixWithRegexCharacters_DoesNotMatchLookalikes()
        {
            prefix = "task.(";
            suffix = ")+";

            Assert.IsNull(CreateConnected().GetTaskForBranch("/main/taskX(12)+"));
        }

        [Test]
        public void GetTaskForBranch_CardNotFound_ReturnsNull()
        {
            cardsJson = Entities();

            Assert.IsNull(CreateConnected().GetTaskForBranch("/main/[GOL-12]"));
        }

        [Test]
        public void GetTasksForBranches_OnlyBranchesWithATaskAreReturned()
        {
            var result = CreateConnected().GetTasksForBranches(new List<string> { "/main/[GOL-12]", "/main/other", "/main/[GOL-abc]" });

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("12]", result["/main/[GOL-12]"].Id);
        }
        #endregion

        #region Task conversion
        [Test]
        public void ConvertToTask_FillsTheTaskFromTheCard()
        {
            var task = CreateConnected().GetTaskForBranch("/main/[GOL-12]");

            Assert.Multiple(() =>
            {
                Assert.AreEqual("12]", task.Id);
                Assert.AreEqual("Card 12", task.Title);
                Assert.AreEqual("To do", task.Status);
                Assert.AreEqual(ME, task.Owner);
                Assert.IsTrue(task.CanBeLinked);
                Assert.AreEqual("Card 12: https://favro.com/organization/org1/?card=Org-12", task.Description);
            });
        }

        [Test]
        public void ConvertToTask_CurrentUserAssigned_IsTheOwnerEvenIfNotFirst()
        {
            cardsJson = Entities(Card("c1", 12, "col-todo", ("u-other", false), ("u-me", false)));

            Assert.AreEqual(ME, CreateConnected().GetTaskForBranch("/main/[GOL-12]").Owner);
        }

        [Test]
        public void ConvertToTask_CurrentUserNotAssigned_FirstPendingAssigneeIsTheOwner()
        {
            cardsJson = Entities(Card("c1", 12, "col-todo", ("u-other", true), ("u-other", false)));

            var task = CreateConnected().GetTaskForBranch("/main/[GOL-12]");

            Assert.AreEqual(OTHER, task.Owner);
            Assert.IsTrue(task.CanBeLinked);
        }

        [Test]
        public void ConvertToTask_AllAssigneesCompleted_CannotBeLinked()
        {
            cardsJson = Entities(Card("c1", 12, "col-todo", ("u-other", true)));

            var task = CreateConnected().GetTaskForBranch("/main/[GOL-12]");

            Assert.AreEqual(OTHER, task.Owner);
            Assert.IsFalse(task.CanBeLinked);
        }

        [Test]
        public void ConvertToTask_CurrentUserCompleted_CannotBeLinked()
        {
            cardsJson = Entities(Card("c1", 12, "col-todo", ("u-me", true)));

            Assert.IsFalse(CreateConnected().GetTaskForBranch("/main/[GOL-12]").CanBeLinked);
        }

        [Test]
        public void ConvertToTask_NoAssignees_OwnerUnknownAndCannotBeLinked()
        {
            cardsJson = Entities(Card("c1", 12, "col-todo"));

            var task = CreateConnected().GetTaskForBranch("/main/[GOL-12]");

            Assert.AreEqual("unknown", task.Owner);
            Assert.IsFalse(task.CanBeLinked);
        }

        [Test]
        public void ConvertToTask_AssigneeMissingFromUsers_UsesTheUserIdAsOwnerAndWarns()
        {
            cardsJson = Entities(Card("c1", 12, "col-todo", ("u-ghost", false)));

            var task = CreateConnected().GetTaskForBranch("/main/[GOL-12]");

            Assert.AreEqual("u-ghost", task.Owner);
            Assert.IsTrue(task.CanBeLinked);
            logMock.Verify(x => x.Warn(It.Is<object>(m => m.ToString().Contains("u-ghost"))), Times.AtLeastOnce);
        }

        [Test]
        public void ConvertToTask_AssigneeMissingFromUsers_CurrentUserStillWins()
        {
            cardsJson = Entities(Card("c1", 12, "col-todo", ("u-ghost", false), ("u-me", false)));

            Assert.AreEqual(ME, CreateConnected().GetTaskForBranch("/main/[GOL-12]").Owner);
        }

        [Test]
        public void ConvertToTask_ColumnNotInTheWidget_StatusUnknown()
        {
            cardsJson = Entities(Card("c1", 12, "col-missing", ("u-me", false)));

            Assert.AreEqual("unknown", CreateConnected().GetTaskForBranch("/main/[GOL-12]").Status);
        }

        [Test]
        public void ConvertToTask_ColumnsAndUsersAreCachedBetweenTasks()
        {
            var sut = CreateConnected();

            sut.GetTaskForBranch("/main/[GOL-12]");
            sut.GetTaskForBranch("/main/[GOL-12]");

            connectionMock.Verify(x => x.Get("/users", It.IsAny<NameValueCollection>()), Times.Once);
            connectionMock.Verify(x => x.Get("/columns", It.IsAny<NameValueCollection>()), Times.Once);
        }
        #endregion

        #region LoadTasks / pending tasks
        [Test]
        public void LoadTasks_ReturnsOnlyTheTasksFound()
        {
            var result = CreateConnected().LoadTasks(new List<string> { "12]", "abc", "" });

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("12]", result[0].Id);
        }

        [Test]
        public void GetPendingTasks_ReturnsLinkableTasksOfPendingCards()
        {
            cardsJson = Entities(
                Card("c1", 1, "col-todo", ("u-me", false)),
                Card("c2", 2, "col-todo", ("u-me", true)),
                Card("c3", 3, "col-doing", ("u-other", false)));

            var result = CreateConnected().GetPendingTasks();

            CollectionAssert.AreEquivalent(new[] { "1]", "3]" }, result.Select(t => t.Id));
        }

        [Test]
        public void GetPendingTasks_UsesTheConfiguredFilters()
        {
            var sut = CreateConnected();

            sut.GetPendingTasks();

            connectionMock.Verify(x => x.Get("/cards", It.Is<NameValueCollection>(p => p.Get("todoList") == "true" && p.Get("archived") == "false")), Times.Once);
        }

        [Test]
        public void GetPendingTasks_ByAssignee_FiltersByOwner()
        {
            cardsJson = Entities(
                Card("c1", 1, "col-todo", ("u-me", false)),
                Card("c3", 3, "col-doing", ("u-other", false)));

            var result = CreateConnected().GetPendingTasks(OTHER);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("3]", result[0].Id);
        }
        #endregion

        #region Actions
        [Test]
        public void MarkTaskAsOpen_MovesTheCardToTheDoingColumn()
        {
            cardsJson = Entities(Card("c1", 12, "col-todo", ("u-me", false)));

            CreateConnected().MarkTaskAsOpen("12]", ME);

            connectionMock.Verify(x => x.Put("/cards/c1", It.Is<Dictionary<string, string>>(p =>
                p["widgetCommonId"] == "w1" && p["columnId"] == "col-doing")), Times.Once);
        }

        [Test]
        public void LogCheckinResult_AddsACommentWithTheChangesetDataToEachTask()
        {
            var changeset = new PlasticChangeset { Repository = "repo", Id = 55, Guid = new Guid("11111111-2222-3333-4444-555555555555"), Comment = "fix things" };
            var task = new PlasticTask { Id = "12]" };

            CreateConnected().LogCheckinResult(changeset, new List<PlasticTask> { task });

            connectionMock.Verify(x => x.Post("/comments", It.Is<Dictionary<string, string>>(p =>
                p["cardCommonId"] == "common-c1" &&
                p["comment"] == "repository: repo\nCheckin ID: 55\nGUID: 11111111-2222-3333-4444-555555555555\n\nfix things")), Times.Once);
        }

        [Test]
        public void LogCheckinResult_NoTasks_DoesNotPost()
        {
            CreateConnected().LogCheckinResult(new PlasticChangeset { Comment = "x" }, new List<PlasticTask>());

            connectionMock.Verify(x => x.Post(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()), Times.Never);
        }
        #endregion
    }
}
