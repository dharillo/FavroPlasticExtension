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
using Moq;
using NUnit.Framework;
using log4net;

namespace Codice.Client.IssueTracker.FavroExtension
{
    [TestFixture]
    public class FavroExtensionBasicsTests
    {
        private FavroExtension CreateExtension(string organization)
        {
            var parameters = new List<IssueTrackerConfigurationParameter>
            {
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_USER, "user@example.com", IssueTrackerConfigurationParameterType.User, false),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_PASSWORD, string.Empty, IssueTrackerConfigurationParameterType.Password, false),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_ORGANIZATION, organization, IssueTrackerConfigurationParameterType.Text, true),
            };
            return new FavroExtension(new IssueTrackerConfiguration(ExtensionWorkingMode.TaskOnBranch, parameters), new Mock<ILog>().Object);
        }

        [Test]
        public void GetExtensionName_ReturnsTheExtensionName()
        {
            Assert.AreEqual("Favro extension", CreateExtension("").GetExtensionName());
        }

        [Test]
        public void UpdateLinkedTasksToChangeset_IsNotImplemented()
        {
            var sut = CreateExtension("");

            Assert.Throws<NotImplementedException>(() =>
                sut.UpdateLinkedTasksToChangeset(new PlasticChangeset(), new List<string> { "1]" }));
        }

        [Test]
        public void TestConnection_EmptyOrganization_ReturnsFalseWithoutReachingTheNetwork()
        {
            const string organization = "";
            var sut = CreateExtension("");
            var parameters = new List<IssueTrackerConfigurationParameter>
            {
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_USER, "user@example.com", IssueTrackerConfigurationParameterType.User, false),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_PASSWORD, string.Empty, IssueTrackerConfigurationParameterType.Password, false),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_ORGANIZATION, organization, IssueTrackerConfigurationParameterType.Text, true),
            };

            var result = sut.TestConnection(new IssueTrackerConfiguration(ExtensionWorkingMode.TaskOnBranch, parameters));

            Assert.IsFalse(result);
        }

        [Test]
        public void TestConnection_NullOrganization_ReturnsFalse()
        {
            var sut = CreateExtension("");
            var parameters = new List<IssueTrackerConfigurationParameter>
            {
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_USER, "user@example.com", IssueTrackerConfigurationParameterType.User, false),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_PASSWORD, string.Empty, IssueTrackerConfigurationParameterType.Password, false),
                new IssueTrackerConfigurationParameter(FavroExtension.KEY_ORGANIZATION, null, IssueTrackerConfigurationParameterType.Text, true),
            };

            Assert.IsFalse(sut.TestConnection(new IssueTrackerConfiguration(ExtensionWorkingMode.TaskOnBranch, parameters)));
        }
    }
}
