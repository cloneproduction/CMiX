// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Entries
{
    // During a search the entries show only the matches and their parents, and the parents show open.
    public class TreeSearchFilterTests
    {
        // A with two layers and B with one. The first layer of A holds an Echo filter named Trail.
        private static Scene WithARenamedEcho() =>
            CreateScene([2, 1], s =>
            {
                s.Layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Echo));
                ((IPrefab)s.Layer.TextureModifierManager.ManagerData.Items[0]).PrefabService.Name.Value = "Trail";
            });

        private static IReadOnlyList<TreeNode> ShownNodes(PanelProjectTree view) => view.Entries.ShownNodes();

        private static TextBlock NoMatchLine(PanelProjectTree view) =>
            view.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "noMatchLine");

        private static TreeNode[] MatchesAndParents(Scene scene) => scene.All().Where(node => node.IsSearchMatch || node.HasSearchMatchBelow).ToArray();

        [AvaloniaFact]
        public void Filter_ASearch_ShowsOnlyTheMatchesAndTheirParents()
        {
            var scene = WithARenamedEcho();
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);

            scene.Tree.SearchText = "Trail";
            screen.Settle();

            var shown = ShownNodes(screen.View);
            Assert.Single(shown, node => node.IsSearchMatch);
            Assert.Equal(MatchesAndParents(scene), shown);
            Assert.DoesNotContain(scene.NodeB, shown);
            screen.Window.Close();
        }

        [AvaloniaFact]
        public void Search_NoMatch_ShowsTheNoMatchLine()
        {
            var scene = WithARenamedEcho();
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);

            scene.Tree.SearchText = "NothingHoldsThis";
            screen.Settle();

            Assert.True(NoMatchLine(screen.View).IsEffectivelyVisible);
            screen.Window.Close();
        }

        [AvaloniaFact]
        public void Search_AMatch_HidesTheNoMatchLine()
        {
            var scene = WithARenamedEcho();
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            Assert.False(NoMatchLine(screen.View).IsEffectivelyVisible);

            scene.Tree.SearchText = "Trail";
            screen.Settle();

            Assert.False(NoMatchLine(screen.View).IsEffectivelyVisible);
            screen.Window.Close();
        }

        [AvaloniaFact]
        public void Filter_ASearch_ShowsTheParentsOpenAndKeepsIsExpanded()
        {
            var scene = WithARenamedEcho();
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            scene.Tree.CollapseAll();
            screen.Settle();

            scene.Tree.SearchText = "Trail";
            screen.Settle();

            var parents = screen.View.Entries.LiveEntries.Where(entry => entry.Node!.HasSearchMatchBelow).ToArray();
            Assert.NotEmpty(parents);
            Assert.All(parents, entry => Assert.True(entry.IsExpanded));
            Assert.All(scene.All().Where(node => node.Children.Count > 0), node => Assert.False(node.IsExpanded));
            screen.Window.Close();
        }

        [AvaloniaFact]
        public void Filter_TheEndOfTheSearch_ShowsTheOwnOpenState()
        {
            var scene = WithARenamedEcho();
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            scene.Tree.SearchText = "Trail";
            screen.Settle();

            scene.Tree.SearchText = "";
            screen.Settle();

            var own = TreeSnapshot.Of(scene.Tree.Roots).VisibleEntries();
            Assert.Equal(own.Select(entry => entry.Node), ShownNodes(screen.View));
            Assert.All(screen.View.Entries.LiveEntries, entry => Assert.Equal(entry.Node!.IsExpanded, entry.IsExpanded));
            Assert.Contains(scene.NodeB, ShownNodes(screen.View));
            screen.Window.Close();
        }

        // The filter takes away the focused entry, so the focus goes to the cursor entry, the first match.
        [AvaloniaFact]
        public void Search_AFocusedEntryThatHides_GivesTheFocusToTheCursorEntry()
        {
            var scene = WithARenamedEcho();
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            screen.Settle();
            screen.View.Entries.EntryOf(scene.NodeB)!.Focus();
            screen.Settle();

            scene.Tree.SearchText = "Trail";
            screen.Settle();

            var match = Assert.Single(scene.Tree.SearchMatches);
            Assert.Same(match, scene.Tree.CursorNode);
            Assert.Same(screen.View.Entries.EntryOf(match), screen.Window.FocusManager!.GetFocusedElement());
            screen.Window.Close();
        }

        [Fact]
        public void Filter_NoSearch_ShowsEveryEntry()
        {
            var scene = WithARenamedEcho();

            Assert.All(scene.All(), node => Assert.True(TreeSearchFilter.None.Shows(node)));
            Assert.All(scene.All(), node => Assert.Equal(node.IsExpanded, TreeSearchFilter.None.ShowsOpen(node)));
            Assert.Equal(TreeSnapshot.Of(scene.Tree.Roots).AllEntries().Select(entry => entry.Key),
                TreeSnapshot.Of(scene.Tree.Roots, TreeSearchFilter.None).AllEntries().Select(entry => entry.Key));
        }

        [Fact]
        public void Filter_ASearchWithNoMatch_ShowsNoEntry()
        {
            var scene = WithARenamedEcho();

            scene.Tree.SearchText = "NoSuchName";

            Assert.Empty(TreeSnapshot.Of(scene.Tree.Roots, TreeSearchFilter.Matches).Roots);
        }
    }
}
