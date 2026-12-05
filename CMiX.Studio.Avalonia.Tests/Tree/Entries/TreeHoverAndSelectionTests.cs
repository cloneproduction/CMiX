// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Parts;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;

namespace CMiX.Studio.Avalonia.Tests.Tree.Entries
{
    // The hover and the selection of the tree: surfaces and text, measured on the entries and the card areas.
    public class TreeHoverAndSelectionTests : IDisposable
    {
        private readonly Scene scene = CreateScene([2], s => AddKinds(s.Layer));
        private readonly Window window;
        private readonly PanelProjectTree view;

        public TreeHoverAndSelectionTests()
        {
            scene.Tree.SelectedNode = null;
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            view = screen.View;
            window = screen.Window;
        }

        public void Dispose() => window.Close();

        private TreeNode Layer => scene.LayerNodeOfA(0);

        private TreeNode Entities => scene.Group<EntitiesGroup>(0);

        private TreeNode Entity => Entities.Children[0];

        private EntryTree EntryOf(TreeNode node) => Assert.IsType<EntryTree>(view.Entries.EntryOf(TreeKeys.Of(node)));

        private FrameTreeCard AreaOf(TreeNode node) => Assert.IsType<FrameTreeCard>(view.Entries.Surfaces.CardAreaOf(TreeKeys.Of(node)));

        // A point of the entry between the name and the toggles.
        private Point BlankOf(EntryTree entry) => entry.TranslatePoint(new Point(entry.Bounds.Width - 100, entry.Bounds.Height / 2), window)!.Value;

        private void Select(TreeNode node)
        {
            scene.Tree.SelectedNode = node;
            window.Settle();
        }

        // Selection and hover show only in the surface and the band. The kind shows in the icon colour.
        [AvaloniaFact]
        public void Show_AnEntry_HasNoMark()
        {
            Assert.DoesNotContain(EntryOf(Entity).GetVisualDescendants().OfType<Border>(), border => border.Name == "mark");
        }

        [AvaloniaFact]
        public void Show_AnItemAtRest_HasTheRestBand()
        {
            var entry = EntryOf(Entity);

            Assert.Equal(Colors.Transparent, FillOf(entry.Background));
            Assert.Equal(Token("EntryRestBandBrush"), FillOf(Named(entry, "band").Background));
            Assert.Equal(Token("TextQuietBrush"), TextOf(entry));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
        }

        [AvaloniaFact]
        public void Hover_AnItem_LightsTheEntryFullWidth()
        {
            var entry = EntryOf(Entity);

            window.Hover(BlankOf(entry));

            Assert.Equal(Token("EntryHoverBrush"), FillOf(entry.Background));
            Assert.Equal(Colors.Transparent, FillOf(Named(entry, "band").Background));
            Assert.Equal(Token("ForegroundBrush"), TextOf(entry));
            Assert.Equal(1, entry.Opacity);
        }

        [AvaloniaFact]
        public void Hover_TheToggles_LightTheEntry()
        {
            var entry = EntryOf(Entity);

            window.Hover(entry.Toggles.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.IsEffectivelyVisible));

            Assert.Equal(Token("EntryHoverBrush"), FillOf(entry.Background));
        }

        [AvaloniaFact]
        public void Hover_TheLowerHalfOfTheGapUnderAnEntry_LightsTheNextEntry()
        {
            var entry = EntryOf(Entity);
            var next = view.Entries.Layout.Places.Single(place => place.Y == entry.Place!.Y + view.Entries.Sizes.Pitch);
            var below = entry.Box.TranslatePoint(new Point(entry.Box.Bounds.Width - 100, entry.Box.Bounds.Height + view.Entries.EntryGap - 0.5), window)!.Value;

            window.Hover(below);

            Assert.True(view.Entries.EntryOf(next.Key)!.IsPointerOver);
            Assert.Equal(Colors.Transparent, FillOf(entry.Background));
            Assert.All(view.Entries.Layout.Places.Where(place => place.CanToggle),
                place => Assert.Equal(Colors.Transparent, FillOf(view.Entries.Surfaces.CardAreaOf(place.Key)!.Surface.Background)));
        }

        [AvaloniaFact]
        public void Hover_ACard_LightsOnlyItsHeaderEntry()
        {
            var entry = EntryOf(Layer);

            window.Hover(BlankOf(entry));

            Assert.Equal(Token("EntryHoverBrush"), FillOf(entry.Background));
            Assert.Equal(Colors.Transparent, FillOf(Named(entry, "band").Background));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
            Assert.Equal(Token("ForegroundBrush"), TextOf(entry));
            Assert.Equal(Token("TextQuietBrush"), TextOf(EntryOf(Entity)));
        }

        [AvaloniaFact]
        public void Select_AnItem_LightsTheEntryWithWhiteText()
        {
            Select(Entity);
            var entry = EntryOf(Entity);

            Assert.Equal(Token("EntrySelectedBrush"), FillOf(entry.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(entry));
            Assert.NotEqual(Token("ActiveForegroundBrush"), FillOf(entry.GetVisualDescendants().OfType<AppIcon>().First(icon => icon.Name == "PART_KindIcon").Foreground));
        }

        [AvaloniaFact]
        public void Select_ACard_LightsItsHeaderEntryAndLeavesItsChildrenAtRest()
        {
            Select(Layer);
            var entry = EntryOf(Layer);

            Assert.Equal(Token("EntrySelectedBrush"), FillOf(entry.Background));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(entry));
            Assert.Equal(Token("TextQuietBrush"), TextOf(EntryOf(Entities)));
            Assert.Equal(Token("TextQuietBrush"), TextOf(EntryOf(Entity)));
            Assert.Equal(Colors.Transparent, FillOf(EntryOf(Entity).Background));
        }

        [AvaloniaFact]
        public void Entry_TheInspectedEntry_HasTheInspectedTint()
        {
            scene.Tree.Inspect(Entity);
            window.Settle();
            var entry = EntryOf(Entity);
            var toggle = entry.Toggles.GetVisualDescendants().OfType<ToggleButton>().First(button => button.IsEffectivelyVisible);

            Assert.Equal(KindOf(Entity).Inspected, FillOf(entry.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(entry));
            Assert.Equal(Token("ActiveForegroundBrush"), FillOf(toggle.Foreground));

            window.Hover(BlankOf(entry));

            Assert.Equal(KindOf(Entity).InspectedHover, FillOf(entry.Background));
        }

        [AvaloniaFact]
        public void Entry_ASelectedInspectedEntry_HasTheInspectedTintAndWhiteText()
        {
            Select(Entity);
            scene.Tree.Inspect(Entity);
            window.Settle();
            var entry = EntryOf(Entity);

            Assert.Equal(KindOf(Entity).Inspected, FillOf(entry.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(entry));
        }

        [AvaloniaFact]
        public void Hover_ASelectedItem_IsTwentyPercentWithWhiteText()
        {
            Select(Entity);
            var entry = EntryOf(Entity);

            window.Hover(BlankOf(entry));

            Assert.Equal(Token("EntrySelectedHoverBrush"), FillOf(entry.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(entry));
        }

        [AvaloniaFact]
        public void Hover_ASelectedCard_IsTwentyPercent()
        {
            Select(Layer);
            var entry = EntryOf(Layer);

            window.Hover(BlankOf(entry));

            Assert.Equal(Token("EntrySelectedHoverBrush"), FillOf(entry.Background));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
        }

        [AvaloniaFact]
        public void Hover_AnItemInASelectedCard_LightsTheItemAsAHover()
        {
            Select(Layer);
            var entry = EntryOf(Entity);

            window.Hover(BlankOf(entry));

            Assert.Equal(Token("EntrySelectedBrush"), FillOf(EntryOf(Layer).Background));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
            Assert.Equal(Token("EntryHoverBrush"), FillOf(entry.Background));
            Assert.Equal(Colors.Transparent, FillOf(Named(entry, "band").Background));
            Assert.Equal(Token("ForegroundBrush"), TextOf(entry));
        }

        [AvaloniaFact]
        public void Hover_ACardInASelectedCard_LightsOnlyItsHeaderEntry()
        {
            Select(Layer);
            var entry = EntryOf(Entities);

            window.Hover(BlankOf(entry));

            Assert.Equal(Token("EntrySelectedBrush"), FillOf(EntryOf(Layer).Background));
            Assert.Equal(Token("EntryHoverBrush"), FillOf(entry.Background));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Entities).Surface.Background));
        }

        [AvaloniaFact]
        public void Show_NestedCards_PaintTheInnerCardAbove()
        {
            Entities.IsExpanded = false;
            window.Settle();
            Entities.IsExpanded = true;
            window.Settle();

            Assert.True(AreaOf(Entities).ZIndex > AreaOf(Layer).ZIndex);
            var highestArea = view.Entries.Surfaces.Areas.Max(area => area.ZIndex);
            Assert.All(view.Entries.RealizedEntries, entry => Assert.True(entry.ZIndex > highestArea));
        }

        [AvaloniaFact]
        public void Arrange_TheCardAreas_AreUnderTheEntriesAndSpanTheirCards()
        {
            var area = AreaOf(Layer);
            var place = area.Place!;

            Assert.Equal(TreeLayers.CardArea + place.Depth, area.ZIndex);
            Assert.True(area.ZIndex < EntryOf(Layer).ZIndex);
            Assert.Equal(place.Y, area.Bounds.Y);
            Assert.Equal(place.AreaHeight, area.Bounds.Height);
            Assert.Equal(view.Entries.Bounds.Width, area.Bounds.Width);
            Assert.False(area.IsHitTestVisible);
        }

        [AvaloniaFact]
        public void Click_AnEntry_SelectsItsNodeAndMovesTheCursor()
        {
            window.Click(BlankOf(EntryOf(Entity)));

            Assert.Same(Entity, scene.Tree.SelectedNode);
            Assert.Same(Entity, scene.Tree.CursorNode);
            Assert.True(EntryOf(Entity).IsSelected);
        }

        [AvaloniaFact]
        public void Click_TheIconOfAnItem_SelectsIt()
        {
            window.Click(EntryOf(Entity).IconHit);

            Assert.Same(Entity, scene.Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void Click_TheIconOfACard_KeepsTheCardAndTheSelectionAsTheyAre()
        {
            window.Click(EntryOf(Layer).IconHit);

            Assert.True(Layer.IsExpanded);
            Assert.Null(scene.Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void Click_AToggle_OnlyDoesTheToggle()
        {
            var visibility = EntryOf(Entity).Toggles.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Name == "visibilityToggle");
            var before = visibility.IsChecked;

            window.Click(visibility);

            Assert.NotEqual(before, visibility.IsChecked);
            Assert.Null(scene.Tree.SelectedNode);
        }
    }
}
