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
using System.Linq;
using NUnit.Framework;

namespace Codice.Client.IssueTracker.FavroExtension
{
    [TestFixture]
    public class FavroExtensionFactoryTests
    {
        private FavroExtensionFactory sut;

        [SetUp]
        public void PreTest()
        {
            sut = new FavroExtensionFactory();
        }

        private static IssueTrackerConfiguration StoredConfiguration(ExtensionWorkingMode mode, params (string key, string value)[] values)
        {
            var parameters = values
                .Select(v => new IssueTrackerConfigurationParameter(v.key, v.value, IssueTrackerConfigurationParameterType.Text, false))
                .ToList();
            return new IssueTrackerConfiguration(mode, parameters);
        }

        private static IssueTrackerConfigurationParameter Find(IssueTrackerConfiguration configuration, string name)
        {
            return configuration.Parameters.Single(p => p.Name == name);
        }

        [Test]
        public void GetIssueTrackerName_ReturnsTheNameShownInPreferences()
        {
            Assert.AreEqual("Favro Issue Tracker", sut.GetIssueTrackerName());
        }

        [Test]
        public void GetIssueTrackerExtension_ReturnsAFavroExtension()
        {
            var extension = sut.GetIssueTrackerExtension(sut.GetConfiguration(null));

            Assert.IsInstanceOf<FavroExtension>(extension);
            Assert.AreEqual("Favro extension", extension.GetExtensionName());
        }

        [Test]
        public void GetConfiguration_NoStoredConfiguration_UsesTaskOnBranchMode()
        {
            Assert.AreEqual(ExtensionWorkingMode.TaskOnBranch, sut.GetConfiguration(null).WorkingMode);
        }

        [Test]
        public void GetConfiguration_StoredConfigurationWithoutMode_UsesTaskOnBranchMode()
        {
            var stored = StoredConfiguration(ExtensionWorkingMode.None);

            Assert.AreEqual(ExtensionWorkingMode.TaskOnBranch, sut.GetConfiguration(stored).WorkingMode);
        }

        [TestCase(ExtensionWorkingMode.TaskOnBranch)]
        [TestCase(ExtensionWorkingMode.TaskOnChangeset)]
        public void GetConfiguration_StoredWorkingMode_IsKept(ExtensionWorkingMode mode)
        {
            Assert.AreEqual(mode, sut.GetConfiguration(StoredConfiguration(mode)).WorkingMode);
        }

        [Test]
        public void GetConfiguration_DeclaresTheExpectedParametersInOrder()
        {
            var names = sut.GetConfiguration(null).Parameters.Select(p => p.Name).ToList();

            CollectionAssert.AreEqual(new[]
            {
                FavroExtension.KEY_USER,
                FavroExtension.KEY_PASSWORD,
                "WorkflowInfoSeparator",
                FavroExtension.KEY_BRANCH_PREFIX,
                FavroExtension.KEY_BRANCH_SUFFIX,
                FavroExtension.KEY_DOING_COLUMN,
                "FilterInfoSeparator",
                FavroExtension.KEY_ORGANIZATION,
                FavroExtension.KEY_COLLECTION_ID,
                FavroExtension.KEY_WIDGET_ID,
            }, names);
        }

        [Test]
        public void GetConfiguration_OnlyOneHostUserAndPassword()
        {
            var parameters = sut.GetConfiguration(null).Parameters;

            Assert.AreEqual(1, parameters.Count(p => p.Type == IssueTrackerConfigurationParameterType.User));
            Assert.AreEqual(1, parameters.Count(p => p.Type == IssueTrackerConfigurationParameterType.Password));
            Assert.AreEqual(0, parameters.Count(p => p.Type == IssueTrackerConfigurationParameterType.Host));
        }

        [TestCase(FavroExtension.KEY_USER, IssueTrackerConfigurationParameterType.User, false)]
        [TestCase(FavroExtension.KEY_PASSWORD, IssueTrackerConfigurationParameterType.Password, false)]
        [TestCase(FavroExtension.KEY_BRANCH_PREFIX, IssueTrackerConfigurationParameterType.BranchPrefix, true)]
        [TestCase(FavroExtension.KEY_BRANCH_SUFFIX, IssueTrackerConfigurationParameterType.BranchPrefix, true)]
        [TestCase(FavroExtension.KEY_DOING_COLUMN, IssueTrackerConfigurationParameterType.Text, true)]
        [TestCase(FavroExtension.KEY_ORGANIZATION, IssueTrackerConfigurationParameterType.Text, true)]
        [TestCase(FavroExtension.KEY_COLLECTION_ID, IssueTrackerConfigurationParameterType.Text, true)]
        [TestCase(FavroExtension.KEY_WIDGET_ID, IssueTrackerConfigurationParameterType.Text, true)]
        [TestCase("WorkflowInfoSeparator", IssueTrackerConfigurationParameterType.Label, false)]
        [TestCase("FilterInfoSeparator", IssueTrackerConfigurationParameterType.Label, false)]
        public void GetConfiguration_ParameterHasTheExpectedTypeAndScope(string name, IssueTrackerConfigurationParameterType type, bool isGlobal)
        {
            var parameter = Find(sut.GetConfiguration(null), name);

            Assert.AreEqual(type, parameter.Type);
            Assert.AreEqual(isGlobal, parameter.IsGlobal);
        }

        [TestCase(FavroExtension.KEY_USER, "username")]
        [TestCase(FavroExtension.KEY_PASSWORD, "")]
        [TestCase(FavroExtension.KEY_BRANCH_PREFIX, "[GOL-")]
        [TestCase(FavroExtension.KEY_BRANCH_SUFFIX, "]")]
        [TestCase(FavroExtension.KEY_DOING_COLUMN, "Doing")]
        [TestCase(FavroExtension.KEY_ORGANIZATION, "")]
        [TestCase(FavroExtension.KEY_COLLECTION_ID, "")]
        [TestCase(FavroExtension.KEY_WIDGET_ID, "")]
        public void GetConfiguration_NoStoredConfiguration_UsesDefaults(string name, string expected)
        {
            Assert.AreEqual(expected, Find(sut.GetConfiguration(null), name).Value);
        }

        [TestCase(FavroExtension.KEY_USER, "username")]
        [TestCase(FavroExtension.KEY_BRANCH_PREFIX, "[GOL-")]
        [TestCase(FavroExtension.KEY_DOING_COLUMN, "Doing")]
        public void GetConfiguration_EmptyStoredValue_FallsBackToDefault(string name, string expected)
        {
            var stored = StoredConfiguration(ExtensionWorkingMode.TaskOnBranch, (name, ""));

            Assert.AreEqual(expected, Find(sut.GetConfiguration(stored), name).Value);
        }

        [Test]
        public void GetConfiguration_StoredValues_AreKept()
        {
            var stored = StoredConfiguration(ExtensionWorkingMode.TaskOnBranch,
                (FavroExtension.KEY_USER, "me@example.com"),
                (FavroExtension.KEY_PASSWORD, "secret"),
                (FavroExtension.KEY_BRANCH_PREFIX, "task-"),
                (FavroExtension.KEY_BRANCH_SUFFIX, "_x"),
                (FavroExtension.KEY_DOING_COLUMN, "In progress"),
                (FavroExtension.KEY_ORGANIZATION, "org1"),
                (FavroExtension.KEY_COLLECTION_ID, "col1"),
                (FavroExtension.KEY_WIDGET_ID, "wid1"));

            var result = sut.GetConfiguration(stored);

            Assert.Multiple(() =>
            {
                Assert.AreEqual("me@example.com", result.GetValue(FavroExtension.KEY_USER));
                Assert.AreEqual("secret", result.GetValue(FavroExtension.KEY_PASSWORD));
                Assert.AreEqual("task-", result.GetValue(FavroExtension.KEY_BRANCH_PREFIX));
                Assert.AreEqual("_x", result.GetValue(FavroExtension.KEY_BRANCH_SUFFIX));
                Assert.AreEqual("In progress", result.GetValue(FavroExtension.KEY_DOING_COLUMN));
                Assert.AreEqual("org1", result.GetValue(FavroExtension.KEY_ORGANIZATION));
                Assert.AreEqual("col1", result.GetValue(FavroExtension.KEY_COLLECTION_ID));
                Assert.AreEqual("wid1", result.GetValue(FavroExtension.KEY_WIDGET_ID));
            });
        }
    }
}
