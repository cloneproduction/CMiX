// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CompositionModel = CMiX.Core.Compositing.Composition;
using LayerModel = CMiX.Core.Compositing.Layer;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Views
{
    // A search that changes the entries in the entry window gives the entry controls of the entries that leave to the entries that come in.
    public class TreeEntryControlsTests : IDisposable
    {
        private readonly Scene scene = CreateScene([4, 4, 4], s =>
        {
            foreach (var composition in s.Project.CompositionManager.ManagerData.Items.Cast<CompositionModel>())
                foreach (var layer in composition.LayerManager.ManagerData.Items.Cast<LayerModel>())
                    AddKinds(layer);
        });

        private readonly TreeTestScreen screen;

        public TreeEntryControlsTests()
        {
            scene.Tree.CollapseAll();
            screen = TreeTestScreen.Show(scene.Tree, 400, 600);
        }

        public void Dispose() => screen.Window.Close();

        private PanelTreeEntries Entries => screen.View.Entries;

        private List<EntryTree> AllEntryControls() => Entries.Children.OfType<EntryTree>().ToList();

        private List<EntryTree> EntryControls() => Entries.RealizedEntries.ToList();

        private void Search(string text)
        {
            scene.Tree.SearchText = text;
            screen.Settle();
        }

        // An entry that moves out of the window keeps its control for its slide, so only such an entry can need a new control.
        [AvaloniaFact]
        public void ShowEntries_MatchesThatChange_ReuseTheEntryControls()
        {
            Search("Translate");
            var before = AllEntryControls().ToDictionary(entry => entry, entry => entry.DataContext);

            Search("Blur");
            var after = EntryControls();
            var added = AllEntryControls().Count(entry => !before.ContainsKey(entry));
            var slidingOut = after.Count(entry => !Entries.EntryWindow.Overlaps(entry.Place!.Y, entry.Place.EntryHeight));

            Assert.InRange(added, 0, slidingOut);
            Assert.Contains(after, entry => before.TryGetValue(entry, out var node) && !ReferenceEquals(node, entry.DataContext));
        }

        [AvaloniaFact]
        public void ShowEntries_ASearchFromAClosedTree_ReusesTheSpareEntries()
        {
            scene.Tree.CollapseAll();
            screen.Settle();
            Search("Blur");
            Search("");
            scene.Tree.CollapseAll();
            screen.Settle();
            var before = AllEntryControls();

            Search("Blur");

            Assert.Empty(AllEntryControls().Except(before));
        }

        [AvaloniaFact]
        public void ShowEntries_ASpareEntry_IsHiddenAndHasNoNode()
        {
            Search("Blur");
            Search("");

            var spares = AllEntryControls().Except(Entries.RealizedEntries).ToList();
            Assert.NotEmpty(spares);
            Assert.All(spares, entry =>
            {
                Assert.False(entry.IsVisible);
                Assert.Null(entry.DataContext);
                Assert.Equal(0, TreeEntrySlide.OffsetOf(entry));
            });
            Assert.All(Entries.RealizedEntries, entry => Assert.True(entry.IsVisible));
        }

        [AvaloniaFact]
        public void ShowEntries_TheSpareEntries_AreNeverMoreThanTheEntriesOfTheWindow()
        {
            var mostShown = EntryControls().Count;
            foreach (var text in new[] { "Blur", "", "Translate", "Blur", "", "Translate", "" })
            {
                Search(text);
                mostShown = Math.Max(mostShown, EntryControls().Count);
            }

            Assert.InRange(AllEntryControls().Count, 1, mostShown);
        }

        [AvaloniaFact]
        public void ShowEntries_AReusedEntry_ShowsItsNewNode()
        {
            Search("Translate");
            Search("Blur");

            Assert.All(Entries.RealizedEntries, entry =>
            {
                var node = Assert.IsType<TreeNode>(entry.DataContext);
                Assert.Same(entry, Entries.RealizedEntryOf(entry.Place!.Key));
                Assert.Equal(Entries.Layout.PlaceOf(entry.Place.Key), entry.Place);
                Assert.Same(entry, Entries.EntryOf(node));
                Assert.Equal(entry.Place.Y, PanelTreeEntries.GetTop(entry));
                Assert.Equal(0, TreeEntrySlide.OffsetOf(entry));
            });
        }

        // The scroll takes the focused entry out of the entry window.
        [AvaloniaFact]
        public void ShowEntries_AFocusedEntry_IsNotReused()
        {
            Search("l");
            var focused = EntryControls().First(entry => entry.DataContext is TreeNode { Item: not null });
            var node = focused.DataContext;
            focused.Focus();
            screen.Settle();

            screen.View.Scroller.Offset = screen.View.Scroller.Offset.WithY(screen.View.Scroller.Extent.Height);
            screen.Settle();

            var place = Entries.ShownPlaceOf(Assert.IsType<TreeNode>(node))!;
            Assert.False(Entries.EntryWindow.Overlaps(place.Y, place.EntryHeight));
            Assert.True(focused.IsKeyboardFocusWithin);
            Assert.Same(node, focused.DataContext);
            Assert.Contains(focused, EntryControls());
        }
    }
}
