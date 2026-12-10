// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests
{
    // A message finds its value by the ID, so two live objects with one ID take the messages of each other.
    public class UniqueIdTests
    {
        // The project and its list of compositions share one ID. The engine patch finds the project with it.
        private static readonly HashSet<string> SharedOnPurpose = new(StringComparer.Ordinal)
        {
            "Project = Project.CompositionManager.ManagerData",
        };

        private static (Project Project, ISyncTarget Target) NewProject()
        {
            var provider = TestServiceProviderFactory.Create();
            var target = provider.GetRequiredService<ISyncTarget>();
            return (provider.GetRequiredService<Project>(), target);
        }

        private static Project NewProjectWithEveryItem()
        {
            var (project, _) = NewProject();
            ProjectWithEveryItem.Fill(project);
            return project;
        }

        [Fact]
        public void Items_OfTheProjectWithEveryItem_AreOfEveryType()
        {
            var types = ProjectWalker.Collect(NewProjectWithEveryItem()).Values.Select(found => found.GetType()).ToHashSet();

            var missing = ProjectWithEveryItem.ItemTypes.Where(type => !types.Contains(type)).Select(type => type.FullName).ToList();

            Assert.True(ProjectWithEveryItem.ItemTypes.Count > 80, $"Only {ProjectWithEveryItem.ItemTypes.Count} item types were found.");
            Assert.True(missing.Count == 0, $"No list has an item of:{Environment.NewLine}{string.Join(Environment.NewLine, missing)}");
        }

        [Fact]
        public void Ids_OfAProjectWithEveryItem_AreUnique()
        {
            var ids = ProjectWalker.CollectIds(NewProjectWithEveryItem());

            var shared = ids.GroupBy(entry => entry.Value)
                .Where(group => group.Count() > 1)
                .Select(group => string.Join(" = ", group.Select(entry => entry.Key)))
                .Where(pair => !SharedOnPurpose.Contains(pair))
                .ToList();

            Assert.True(ids.Count > 5000, $"Only {ids.Count} IDs were found.");
            Assert.True(shared.Count == 0, $"{shared.Count} IDs are shared:{Environment.NewLine}{string.Join(Environment.NewLine, shared)}");
        }

        [Fact]
        public void Ids_OfAProjectAfterAReset_AreTheIdsOfANewProject()
        {
            var (project, _) = NewProject();
            project.Reset();

            Assert.Equal(ProjectWalker.CollectIds(NewProject().Project), ProjectWalker.CollectIds(project));
        }

        [Fact]
        public void Ids_OfALoadedProject_AreTheIdsOfTheSavedProject()
        {
            var saved = NewProjectWithEveryItem();
            var (loaded, target) = NewProject();

            target.ApplySnapshot((ProjectModel)saved.ToModel());

            var before = ProjectWalker.CollectIds(saved);
            var after = ProjectWalker.CollectIds(loaded);
            Assert.Equal(before.Keys, after.Keys);
            var changed = before.Where(entry => after[entry.Key] != entry.Value).Select(entry => entry.Key).ToList();
            Assert.True(changed.Count == 0, $"{changed.Count} IDs change in a load:{Environment.NewLine}{string.Join(Environment.NewLine, changed)}");
        }
    }
}
