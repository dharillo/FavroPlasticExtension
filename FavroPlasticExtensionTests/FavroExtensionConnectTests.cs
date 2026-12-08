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

using System.Collections.Generic;
using log4net;
using Moq;
using NUnit.Framework;

namespace Codice.Client.IssueTracker.FavroExtension
{
    [TestFixture]
    public class FavroExtensionConnectTests
    {
        private Mock<ILog> logMock;

        [SetUp]
        public void PreTest()
        {
            logMock = new Mock<ILog>();
        }

        private FavroExtension CreateUnconfiguredExtension()
        {
            // What the Plastic client passes to a freshly installed extension: the factory defaults,
            // with an empty organization.
            var parameters = new List<IssueTrackerConfigurationParameter>
            {
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_USER, "user@example.com", IssueTrackerConfigurationParameterType.User, false),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_PASSWORD, string.Empty, IssueTrackerConfigurationParameterType.Password, false),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_ORGANIZATION, string.Empty, IssueTrackerConfigurationParameterType.Text, true),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_BRANCH_PREFIX, "[GOL-", IssueTrackerConfigurationParameterType.BranchPrefix, true),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_BRANCH_SUFFIX, "]", IssueTrackerConfigurationParameterType.BranchPrefix, true),
            };
            var configuration = new IssueTrackerConfiguration(ExtensionWorkingMode.TaskOnBranch, parameters);
            return new FavroExtension(configuration, logMock.Object);
        }

        [Test]
        public void Constructor_LogsTheVersionOfTheClientInterfaceItWasLoadedAgainst()
        {
            var interfaceVersion = typeof(IPlasticIssueTrackerExtension).Assembly.GetName().Version.ToString();

            CreateUnconfiguredExtension();

            logMock.Verify(x => x.Info(It.Is<object>(m =>
                m.ToString().Contains($"issuetrackerinterface {interfaceVersion}"))), Times.Once);
        }

        [Test]
        public void Connect_OrganizationNotConfigured_DoesNotThrowAndWarns()
        {
            var sut = CreateUnconfiguredExtension();

            Assert.DoesNotThrow(() => sut.Connect());

            logMock.Verify(x => x.Warn(It.Is<object>(m => m.ToString().Contains("organization is not configured"))), Times.Once);
        }

        [Test]
        public void QueriesWithoutConnection_ReturnNothingInsteadOfThrowing()
        {
            var sut = CreateUnconfiguredExtension();
            sut.Connect();

            Assert.Multiple(() =>
            {
                Assert.That(sut.GetPendingTasks(), Is.Empty);
                Assert.That(sut.GetPendingTasks("user@example.com"), Is.Empty);
                Assert.That(sut.LoadTasks(new List<string> { "12]" }), Is.Empty);
                Assert.That(sut.GetTaskForBranch("/main/[GOL-12]"), Is.Null);
                Assert.That(sut.GetTasksForBranches(new List<string> { "/main/[GOL-12]" }), Is.Empty);
                Assert.DoesNotThrow(() => sut.MarkTaskAsOpen("12]", "user@example.com"));
                Assert.DoesNotThrow(() => sut.OpenTaskExternally("12]"));
                Assert.DoesNotThrow(() => sut.LogCheckinResult(new PlasticChangeset(), new List<PlasticTask>()));
            });
        }

        [Test]
        public void Disconnect_WithoutConnection_DoesNotThrow()
        {
            var sut = CreateUnconfiguredExtension();

            Assert.DoesNotThrow(() => sut.Disconnect());
        }
    }
}
