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
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Parts;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;

namespace CMiX.Studio.Avalonia.Tests.Tree.Rows
{
    // The hover and the selection of the tree: surfaces and text, measured on the rows and the card areas.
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

        private RowTree RowOf(TreeNode node) => Assert.IsType<RowTree>(view.Rows.RowOf(TreeKeys.Of(node)));

        private FrameTreeCard AreaOf(TreeNode node) => Assert.IsType<FrameTreeCard>(view.Rows.Surfaces.CardAreaOf(TreeKeys.Of(node)));

        // A point of the row between the name and the toggles.
        private Point BlankOf(RowTree row) => row.TranslatePoint(new Point(row.Bounds.Width - 100, row.Bounds.Height / 2), window)!.Value;

        private void Select(TreeNode node)
        {
            scene.Tree.SelectedNode = node;
            window.Settle();
        }

        // Selection and hover show only in the surface and the band. The kind shows in the icon colour.
        [AvaloniaFact]
        public void Show_ARow_HasNoMark()
        {
            Assert.DoesNotContain(RowOf(Entity).GetVisualDescendants().OfType<Border>(), border => border.Name == "mark");
        }

        [AvaloniaFact]
        public void Show_AnItemAtRest_HasTheRestBand()
        {
            var row = RowOf(Entity);

            Assert.Equal(Colors.Transparent, FillOf(row.Background));
            Assert.Equal(Token("RowRestBandBrush"), FillOf(Named(row, "band").Background));
            Assert.Equal(Token("TextQuietBrush"), TextOf(row));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
        }

        [AvaloniaFact]
        public void Hover_AnItem_LightsTheRowFullWidth()
        {
            var row = RowOf(Entity);

            window.Hover(BlankOf(row));

            Assert.Equal(Token("RowHoverBrush"), FillOf(row.Background));
            Assert.Equal(Colors.Transparent, FillOf(Named(row, "band").Background));
            Assert.Equal(Token("ForegroundBrush"), TextOf(row));
            Assert.Equal(1, row.Opacity);
        }

        [AvaloniaFact]
        public void Hover_TheToggles_LightTheRow()
        {
            var row = RowOf(Entity);

            window.Hover(row.Toggles.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.IsEffectivelyVisible));

            Assert.Equal(Token("RowHoverBrush"), FillOf(row.Background));
        }

        [AvaloniaFact]
        public void Hover_TheLowerHalfOfTheGapUnderARow_LightsTheNextRow()
        {
            var row = RowOf(Entity);
            var next = view.Rows.Layout.Places.Single(place => place.Y == row.Place!.Y + view.Rows.Sizes.Pitch);
            var below = row.Box.TranslatePoint(new Point(row.Box.Bounds.Width - 100, row.Box.Bounds.Height + view.Rows.RowGap - 0.5), window)!.Value;

            window.Hover(below);

            Assert.True(view.Rows.RowOf(next.Key)!.IsPointerOver);
            Assert.Equal(Colors.Transparent, FillOf(row.Background));
            Assert.All(view.Rows.Layout.Places.Where(place => place.CanToggle),
                place => Assert.Equal(Colors.Transparent, FillOf(view.Rows.Surfaces.CardAreaOf(place.Key)!.Surface.Background)));
        }

        [AvaloniaFact]
        public void Hover_ACard_LightsOnlyItsHeaderRow()
        {
            var row = RowOf(Layer);

            window.Hover(BlankOf(row));

            Assert.Equal(Token("RowHoverBrush"), FillOf(row.Background));
            Assert.Equal(Colors.Transparent, FillOf(Named(row, "band").Background));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
            Assert.Equal(Token("ForegroundBrush"), TextOf(row));
            Assert.Equal(Token("TextQuietBrush"), TextOf(RowOf(Entity)));
        }

        [AvaloniaFact]
        public void Select_AnItem_LightsTheRowWithWhiteText()
        {
            Select(Entity);
            var row = RowOf(Entity);

            Assert.Equal(Token("RowSelectedBrush"), FillOf(row.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(row));
            Assert.NotEqual(Token("ActiveForegroundBrush"), FillOf(row.GetVisualDescendants().OfType<AppIcon>().First(icon => icon.Name == "PART_KindIcon").Foreground));
        }

        [AvaloniaFact]
        public void Select_ACard_LightsItsHeaderRowAndLeavesItsChildrenAtRest()
        {
            Select(Layer);
            var row = RowOf(Layer);

            Assert.Equal(Token("RowSelectedBrush"), FillOf(row.Background));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(row));
            Assert.Equal(Token("TextQuietBrush"), TextOf(RowOf(Entities)));
            Assert.Equal(Token("TextQuietBrush"), TextOf(RowOf(Entity)));
            Assert.Equal(Colors.Transparent, FillOf(RowOf(Entity).Background));
        }

        [AvaloniaFact]
        public void Row_TheInspectedRow_HasTheInspectedTint()
        {
            scene.Tree.Inspect(Entity);
            window.Settle();
            var row = RowOf(Entity);
            var toggle = row.Toggles.GetVisualDescendants().OfType<ToggleButton>().First(button => button.IsEffectivelyVisible);

            Assert.Equal(KindOf(Entity).Inspected, FillOf(row.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(row));
            Assert.Equal(Token("ActiveForegroundBrush"), FillOf(toggle.Foreground));

            window.Hover(BlankOf(row));

            Assert.Equal(KindOf(Entity).InspectedHover, FillOf(row.Background));
        }

        [AvaloniaFact]
        public void Row_ASelectedInspectedRow_HasTheInspectedTintAndWhiteText()
        {
            Select(Entity);
            scene.Tree.Inspect(Entity);
            window.Settle();
            var row = RowOf(Entity);

            Assert.Equal(KindOf(Entity).Inspected, FillOf(row.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(row));
        }

        [AvaloniaFact]
        public void Hover_ASelectedItem_IsTwentyPercentWithWhiteText()
        {
            Select(Entity);
            var row = RowOf(Entity);

            window.Hover(BlankOf(row));

            Assert.Equal(Token("RowSelectedHoverBrush"), FillOf(row.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(row));
        }

        [AvaloniaFact]
        public void Hover_ASelectedCard_IsTwentyPercent()
        {
            Select(Layer);
            var row = RowOf(Layer);

            window.Hover(BlankOf(row));

            Assert.Equal(Token("RowSelectedHoverBrush"), FillOf(row.Background));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
        }

        [AvaloniaFact]
        public void Hover_AnItemInASelectedCard_LightsTheItemAsAHover()
        {
            Select(Layer);
            var row = RowOf(Entity);

            window.Hover(BlankOf(row));

            Assert.Equal(Token("RowSelectedBrush"), FillOf(RowOf(Layer).Background));
            Assert.Equal(Colors.Transparent, FillOf(AreaOf(Layer).Surface.Background));
            Assert.Equal(Token("RowHoverBrush"), FillOf(row.Background));
            Assert.Equal(Colors.Transparent, FillOf(Named(row, "band").Background));
            Assert.Equal(Token("ForegroundBrush"), TextOf(row));
        }

        [AvaloniaFact]
        public void Hover_ACardInASelectedCard_LightsOnlyItsHeaderRow()
        {
            Select(Layer);
            var row = RowOf(Entities);

            window.Hover(BlankOf(row));

            Assert.Equal(Token("RowSelectedBrush"), FillOf(RowOf(Layer).Background));
            Assert.Equal(Token("RowHoverBrush"), FillOf(row.Background));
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
            var highestArea = view.Rows.Surfaces.Areas.Max(area => area.ZIndex);
            Assert.All(view.Rows.RealizedRows, row => Assert.True(row.ZIndex > highestArea));
        }

        [AvaloniaFact]
        public void Arrange_TheCardAreas_AreUnderTheRowsAndSpanTheirCards()
        {
            var area = AreaOf(Layer);
            var place = area.Place!;

            Assert.Equal(TreeLayers.CardArea + place.Depth, area.ZIndex);
            Assert.True(area.ZIndex < RowOf(Layer).ZIndex);
            Assert.Equal(place.Y, area.Bounds.Y);
            Assert.Equal(place.AreaHeight, area.Bounds.Height);
            Assert.Equal(view.Rows.Bounds.Width, area.Bounds.Width);
            Assert.False(area.IsHitTestVisible);
        }

        [AvaloniaFact]
        public void Click_ARow_SelectsItsNodeAndMovesTheCursor()
        {
            window.Click(BlankOf(RowOf(Entity)));

            Assert.Same(Entity, scene.Tree.SelectedNode);
            Assert.Same(Entity, scene.Tree.CursorNode);
            Assert.True(RowOf(Entity).IsSelected);
        }

        [AvaloniaFact]
        public void Click_TheIconOfAnItem_SelectsIt()
        {
            window.Click(RowOf(Entity).IconHit);

            Assert.Same(Entity, scene.Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void Click_TheIconOfACard_KeepsTheCardAndTheSelectionAsTheyAre()
        {
            window.Click(RowOf(Layer).IconHit);

            Assert.True(Layer.IsExpanded);
            Assert.Null(scene.Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void Click_AToggle_OnlyDoesTheToggle()
        {
            var visibility = RowOf(Entity).Toggles.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Name == "visibilityToggle");
            var before = visibility.IsChecked;

            window.Click(visibility);

            Assert.NotEqual(before, visibility.IsChecked);
            Assert.Null(scene.Tree.SelectedNode);
        }
    }
}
