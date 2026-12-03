// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Themes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Layout;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.String;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;

namespace CMiX.Studio.Avalonia.Tests
{
    public class PanelTreeRowsTests : IDisposable
    {
        private readonly Scene scene = CreateScene();
        private readonly Window window;
        private readonly PanelProjectTree view;

        public PanelTreeRowsTests()
        {
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            view = screen.View;
            window = screen.Window;
        }

        public void Dispose() => window.Close();

        private PanelTreeRows Panel => view.Rows;

        private RowTree RowOf(TreeNode node) => Assert.IsType<RowTree>(Panel.RowOf(TreeKeys.Of(node)));

        private RowTree RowOf(TreePlace place) => Assert.IsType<RowTree>(Panel.RowOf(place.Key));

        private static T Named<T>(Control root, string name) where T : Control =>
            root.GetVisualDescendants().OfType<T>().First(control => control.Name == name);

        private Rect BoxOf(RowTree row) => new(row.Box.TranslatePoint(new Point(0, 0), Panel)!.Value, row.Box.Bounds.Size);

        private Point InWindow(double x, double y) => Panel.TranslatePoint(new Point(x, y), window)!.Value;

        [AvaloniaFact]
        public void Arrange_VisibleRows_PutsEachRowAtItsIndexTimesThePitch()
        {
            var places = Panel.Layout.Places;

            Assert.True(places.Count > 3);
            for (var index = 0; index < places.Count; index++)
                Assert.Equal(index * TreeSizes.Default.Pitch, BoxOf(RowOf(places[index])).Y);
        }

        [AvaloniaFact]
        public void Arrange_EveryRow_HasABoxOneRowHighAndAsWideAsThePanel()
        {
            Assert.All(Panel.Layout.Places, place =>
            {
                var box = BoxOf(RowOf(place));
                Assert.Equal(TreeSizes.Default.RowHeight, box.Height);
                Assert.Equal(0, box.X);
                Assert.Equal(Panel.Bounds.Width, box.Width);
            });
        }

        [AvaloniaFact]
        public void Arrange_RowsAtSeveralDepths_IndentTheContentSixteenPerDepth()
        {
            Assert.Contains(Panel.Layout.Places, place => place.Depth >= 2);
            Assert.All(Panel.Layout.Places, place =>
            {
                var row = RowOf(place);
                Assert.Equal(place.Depth * 16, row.IndentedContent.TranslatePoint(new Point(0, 0), row)!.Value.X);
            });
        }

        [AvaloniaFact]
        public void Arrange_TwoRows_AreSpacingXSApartBetweenTheirBoxes()
        {
            var places = Panel.Layout.Places;

            Assert.Equal(TokenSize("SpacingXS"), Panel.RowGap);
            for (var index = 1; index < places.Count; index++)
            {
                Assert.Equal(BoxOf(RowOf(places[index - 1])).Bottom + TokenSize("SpacingXS"), BoxOf(RowOf(places[index])).Y);
                Assert.Equal(RowOf(places[index - 1]).Bounds.Bottom, RowOf(places[index]).Bounds.Y);
            }
        }

        [AvaloniaFact]
        public void Press_HalfAPixelAboveTheLowerBox_SelectsTheLowerRow()
        {
            var lower = RowOf(Panel.Layout.Places[2]);

            window.Click(InWindow(Panel.Bounds.Width - 100, BoxOf(lower).Y - 0.5));

            Assert.Same(lower.DataContext, scene.Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void Press_HalfAPixelBelowTheUpperBox_SelectsTheUpperRow()
        {
            var upper = RowOf(Panel.Layout.Places[1]);

            window.Click(InWindow(Panel.Bounds.Width - 100, BoxOf(upper).Bottom + 0.5));

            Assert.Same(upper.DataContext, scene.Tree.SelectedNode);
        }

        [AvaloniaTheory]
        [InlineData(0)]
        [InlineData(2)]
        public void Arrange_ARowAtADepth_HasTheBandAndTheOutlineAtFullWidth(int depth)
        {
            var row = RowOf(Panel.Layout.Places.First(place => place.Depth == depth));

            Assert.All(new[] { row.Band, Named<Border>(row, "outline") }, box =>
            {
                Assert.Equal(0, box.TranslatePoint(new Point(0, 0), row)!.Value.X);
                Assert.Equal(row.Bounds.Width, box.Bounds.Width);
            });
        }

        [AvaloniaFact]
        public void Arrange_EveryRow_DrawsFourEdgesOfOutlineThicknessAndAllCorners()
        {
            Assert.All(Panel.Layout.Places, place =>
            {
                var row = RowOf(place);
                var outline = Named<Border>(row, "outline");

                Assert.Equal(Token("OutlineWidgetBrush"), ColorOf(outline.BorderBrush));
                Assert.Equal(TokenThickness("OutlineThickness"), outline.BorderThickness);
                Assert.Equal(BoxOf(row), new Rect(outline.TranslatePoint(new Point(0, 0), Panel)!.Value, outline.Bounds.Size));
                Assert.Equal(TokenCorner("CornerRadiusAll"), outline.CornerRadius);
                Assert.Equal(TokenCorner("CornerRadiusAll"), row.CornerRadius);
            });
        }

        private static CornerRadius TokenCorner(string key) => (CornerRadius)Application.Current!.FindResource(key)!;

        [AvaloniaFact]
        public void CursorFrame_AMiddleRow_FramesTheBoxOfTheRow()
        {
            var places = Panel.Layout.Places;
            var above = RowOf(places[1]);
            var row = RowOf(places[2]);
            scene.Tree.CursorNode = (TreeNode)row.DataContext!;
            window.Settle();

            var frame = Named<Border>(row, "cursorFrame");

            Assert.True(frame.IsEffectivelyVisible);
            Assert.Equal(places[2].Y, frame.TranslatePoint(new Point(0, 0), Panel)!.Value.Y);
            Assert.Equal(places[2].RowHeight, frame.Bounds.Height);
            Assert.Equal(frame.BorderThickness.Left, frame.BorderThickness.Top);
            Assert.True(row.ZIndex > above.ZIndex);
            Assert.All(frame.GetVisualAncestors().TakeWhile(visual => visual != Panel), visual => Assert.False(visual.ClipToBounds, visual.GetType().Name));
        }

        [AvaloniaFact]
        public void CursorFrame_TheFirstRow_StaysInsideTheBox()
        {
            var row = RowOf(Panel.Layout.Places[0]);
            scene.Tree.CursorNode = (TreeNode)row.DataContext!;
            window.Settle();

            var frame = Named<Border>(row, "cursorFrame");

            Assert.Equal(BoxOf(row).Y, frame.TranslatePoint(new Point(0, 0), Panel)!.Value.Y);
            Assert.Equal(BoxOf(row).Height, frame.Bounds.Height);
        }

        [AvaloniaFact]
        public void Arrange_EveryRow_HasTheRowLayer()
        {
            Assert.All(Panel.Layout.Places, place => Assert.Equal(TreeLayers.Row, RowOf(place).ZIndex));
        }

        [AvaloniaFact]
        public void IsExpanded_AClosedCard_HidesItsRowsAndMovesTheNextRowsUp()
        {
            var layer = scene.LayerNodeOfA(0);
            var topOfB = BoxOf(RowOf(scene.NodeB)).Y;

            scene.NodeA.IsExpanded = false;
            window.Settle();

            Assert.Null(Panel.RowOf(TreeKeys.Of(layer)));
            var indexOfB = Panel.Layout.Places.ToList().FindIndex(place => place.Key == TreeKeys.Of(scene.NodeB));
            Assert.True(BoxOf(RowOf(scene.NodeB)).Y < topOfB);
            Assert.Equal(indexOfB * TreeSizes.Default.Pitch, BoxOf(RowOf(scene.NodeB)).Y);
        }

        [AvaloniaFact]
        public void IsExpanded_ACardClosesAndOpens_KeepsTheRowControlOfEachShownRow()
        {
            var rowB = RowOf(scene.NodeB);

            scene.NodeA.IsExpanded = false;
            window.Settle();
            scene.NodeA.IsExpanded = true;
            window.Settle();

            Assert.Same(rowB, RowOf(scene.NodeB));
        }

        // Two clicks at once are a double click, so each state takes one click.
        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void OnRowTapped_TheIconOfACard_ClosesAndOpensTheCard(bool isExpanded)
        {
            scene.NodeA.IsExpanded = isExpanded;
            window.Settle();

            window.Click(RowOf(scene.NodeA).IconHit);

            Assert.Equal(!isExpanded, scene.NodeA.IsExpanded);
        }

        [AvaloniaFact]
        public void OnRowTapped_TheIconOfAnItem_ChangesNothing()
        {
            var place = Panel.Layout.Places.First(candidate => !candidate.CanToggle);
            var row = RowOf(place);
            var node = Assert.IsType<TreeNode>(row.DataContext);
            var wasExpanded = node.IsExpanded;
            var rowCount = Panel.Layout.Places.Count;

            window.Click(row.IconHit);

            Assert.Equal(wasExpanded, node.IsExpanded);
            Assert.Equal(rowCount, Panel.Layout.Places.Count);
        }

        [AvaloniaFact]
        public void Arrange_TheTogglesOfALayer_SitAtTheRightEdgeWithTheTokenGap()
        {
            var row = RowOf(scene.LayerNodeOfA(0));
            var slots = row.Toggles.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("slot")).ToList();
            var visibility = slots.Single(slot => slot.Classes.Contains("visibility"));
            var mask = slots.Single(slot => slot.Classes.Contains("mask"));

            var visibilityLeft = visibility.TranslatePoint(new Point(0, 0), row)!.Value.X;
            var maskLeft = mask.TranslatePoint(new Point(0, 0), row)!.Value.X;

            Assert.Equal(TokenSize("TreeToggleSize"), visibility.Bounds.Width);
            Assert.Equal(TokenSize("TreeToggleSize"), mask.Bounds.Width);
            Assert.Equal(row.Bounds.Width - TokenThickness("RowContentMargin").Right, visibilityLeft + visibility.Bounds.Width, 0.5);
            Assert.Equal(TokenSize("TreeToggleGap"), visibilityLeft - (maskLeft + mask.Bounds.Width), 0.5);
        }

        [AvaloniaFact]
        public void Arrange_TheTogglesAtEveryDepth_LineUp()
        {
            var rights = Panel.Layout.Places.Select(place => RowOf(place).Toggles)
                .Select(toggles => toggles.TranslatePoint(new Point(toggles.Bounds.Width, 0), Panel)!.Value.X).Distinct().ToList();

            Assert.Single(rights);
        }

        [AvaloniaFact]
        public void Show_ARowThatMovesWithTheDefaultTime_SlidesItsRenderIn160MillisecondsAndNotItsTop()
        {
            var moved = CreateScene([1, 1]);
            var other = new PanelProjectTree { DataContext = moved.Tree };
            var screen = new Window { Content = other, Width = 400, Height = 600 };
            screen.Show();
            TreeTestScreen.Settle(screen);
            var row = Assert.IsType<RowTree>(other.Rows.RowOf(moved.Tree.CompositionNodes()[1]));
            var before = PanelTreeRows.GetTop(row);

            moved.Tree.CompositionNodes()[0].IsExpanded = false;
            other.Rows.ApplyTreeChanges();

            var transition = Assert.Single(row.Transitions!.OfType<TransformOperationsTransition>());
            var top = PanelTreeRows.GetTop(row);
            var shown = TreeRowSlide.ShownTopOf(row);
            screen.Close();

            Assert.Same(Visual.RenderTransformProperty, transition.Property);
            Assert.Equal(TimeSpan.FromMilliseconds(160), transition.Duration);
            Assert.True(top < before);
            Assert.True(shown > top);
        }

        [AvaloniaFact]
        public void Show_ARow_HasTheRestBandAndTheRestText()
        {
            var row = RowOf(scene.LayerNodeOfA(0));

            Assert.Equal(Token("RowRestBandBrush"), ColorOf(Named<Border>(row, "band").Background));
            Assert.Equal(Token("TextQuietBrush"), ColorOf(Named<TextBoxEditable>(row, "PART_Name").Foreground));
        }

        [AvaloniaFact]
        public void Show_TheIconOfARow_HasTheKindColourAndTheIconSize()
        {
            var node = scene.NodeA;
            var icon = Named<AppIcon>(RowOf(node), "PART_KindIcon");
            var expected = CategoryPalette.FromApplication().For(node.Category!.Value, node.ComposableDepth, node.KindDepth).Of(ToneRole.KindSelected);

            Assert.Equal(expected, ColorOf(icon.Foreground));
            Assert.Equal((double)icon.FindResource("IconSize")!, icon.Size);
            Assert.Equal(TokenThickness("IconCellMargin").Left + icon.Size + (double)icon.FindResource("SpacingIcons")!, icon.TranslatePoint(new Point(0, 0), Named<Border>(RowOf(node), "PART_Icons"))!.Value.X);
        }

        [AvaloniaFact]
        public void Row_TheKindIcon_IsSpacingIconsAfterTheChevronCellAndIconCellMarginBeforeTheEndOfItsCell()
        {
            var row = RowOf(scene.LayerNodeOfA(0));
            var icon = Named<AppIcon>(row, "PART_KindIcon");
            var cell = Named<Border>(row, "PART_Icons");
            var origin = icon.TranslatePoint(new Point(0, 0), row.Box)!.Value;
            var chevronRight = row.ChevronHit.TranslatePoint(new Point(row.ChevronHit.Bounds.Width, 0), row.Box)!.Value.X;

            Assert.Equal((double)row.FindResource("ControlHeightMD")!, row.Box.Bounds.Height);
            Assert.Equal((double)row.FindResource("SpacingIcons")!, origin.X - chevronRight, 0.5);
            Assert.Equal(TokenThickness("IconCellMargin").Right, cell.TranslatePoint(new Point(cell.Bounds.Width, 0), row.Box)!.Value.X - (origin.X + icon.Bounds.Width), 0.5);
            Assert.Equal(5, origin.Y, 0.5);
            Assert.Equal(5, row.Box.Bounds.Height - (origin.Y + icon.Bounds.Height), 0.5);
        }

        private static Chevron ChevronOf(RowTree row) => row.GetVisualDescendants().OfType<Chevron>().Single();

        private static double LeftIn(Visual part, Visual root) => part.TranslatePoint(new Point(0, 0), root)!.Value.X;

        [AvaloniaFact]
        public void Row_TheChevronOfACard_IsIconSizeAtIconCellMarginFromTheIndentBeforeTheKindIcon()
        {
            var row = RowOf(scene.NodeA);
            var chevron = ChevronOf(row);
            var indented = row.IndentedContent;
            var size = (double)row.FindResource("IconSize")!;
            var margin = TokenThickness("IconCellMargin");

            Assert.True(chevron.IsVisible);
            Assert.Equal(size, chevron.Bounds.Width, 0.5);
            Assert.Equal(size, chevron.Bounds.Height, 0.5);
            Assert.Equal(margin.Left, LeftIn(chevron, row) - LeftIn(indented, row), 0.5);
            Assert.Equal(LeftIn(chevron, row) + size + (double)row.FindResource("SpacingIcons")!, LeftIn(row.IconHit, row), 0.5);
            Assert.Equal(row.Bounds.Height / 2, chevron.TranslatePoint(new Point(0, size / 2), row)!.Value.Y, 0.5);
        }

        [AvaloniaFact]
        public void Row_AnItem_HasAnEmptyChevronCellAndItsIconWhereTheIconOfACardIsAtTheSameDepth()
        {
            var item = Panel.Layout.Places.First(place => !place.CanToggle);
            var card = Panel.Layout.Places.First(place => place.CanToggle);
            var itemRow = RowOf(item);
            var cardRow = RowOf(card);

            Assert.False(ChevronOf(itemRow).IsVisible);
            Assert.Equal(cardRow.ChevronHit.Bounds.Width, itemRow.ChevronHit.Bounds.Width);
            Assert.Equal(LeftIn(Named<AppIcon>(cardRow, "PART_KindIcon"), cardRow) - card.Indent, LeftIn(Named<AppIcon>(itemRow, "PART_KindIcon"), itemRow) - item.Indent);
            Assert.Equal(LeftIn(cardRow.NameText, cardRow) - card.Indent, LeftIn(itemRow.NameText, itemRow) - item.Indent);
        }

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void OnRowTapped_TheChevronOfACard_ClosesAndOpensTheCard(bool isExpanded)
        {
            scene.NodeA.IsExpanded = isExpanded;
            window.Settle();

            window.Click(RowOf(scene.NodeA).ChevronHit);

            Assert.Equal(!isExpanded, scene.NodeA.IsExpanded);
        }

        [AvaloniaFact]
        public void OnRowTapped_TheChevronOfACard_KeepsTheSelection()
        {
            scene.Tree.SelectedNode = scene.NodeB;
            window.Settle();

            window.Click(RowOf(scene.NodeA).ChevronHit);

            Assert.Same(scene.NodeB, scene.Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void IsExpanded_ACard_TurnsItsChevronDownWhenOpenAndRightWhenClosed()
        {
            var chevron = ChevronOf(RowOf(scene.NodeA));
            Assert.Equal(-90, chevron.ClosedAngle);
            Assert.Equal(0, chevron.OpenAngle);
            Assert.True(chevron.IsOpen);
            Assert.Equal(0, chevron.Angle);

            scene.NodeA.IsExpanded = false;
            window.Settle();

            Assert.False(chevron.IsOpen);
        }

        [AvaloniaFact]
        public void IsExpanded_ACardThatCloses_TurnsItsChevronAsAnAnimation()
        {
            var chevron = ChevronOf(RowOf(scene.NodeA));

            scene.NodeA.IsExpanded = false;
            Panel.ApplyTreeChanges();
            Dispatcher.UIThread.RunJobs();

            Assert.NotEqual(-90, chevron.Angle);
        }

        [AvaloniaFact]
        public void Row_AReusedRowOfAnOpenCard_ShowsTheOpenChevronAtOnce()
        {
            scene.LayerNodeOfB(0).IsExpanded = true;
            scene.NodeB.IsExpanded = false;
            window.Settle();
            var rowsOfA = Panel.Children.OfType<RowTree>().Where(row => row.DataContext is TreeNode node && node.IsOrIsUnder(scene.NodeA)).ToList();
            scene.NodeA.IsExpanded = false;
            window.Settle();

            scene.NodeB.IsExpanded = true;
            Panel.ApplyTreeChanges();
            Dispatcher.UIThread.RunJobs();

            var reused = RowOf(scene.LayerNodeOfB(0));
            Assert.Contains(reused, rowsOfA);
            Assert.True(ChevronOf(reused).IsOpen);
            Assert.Equal(0, ChevronOf(reused).Angle);
        }

        [AvaloniaFact]
        public void Row_TheName_StartsSpacingSMAfterTheIconCell()
        {
            var row = RowOf(scene.LayerNodeOfA(0));
            var cell = Named<Border>(row, "PART_Icons");
            var text = Named<TextBlockHighlighted>(row, "textDisplay");
            var cellRight = cell.TranslatePoint(new Point(cell.Bounds.Width, 0), row)!.Value.X;
            var textStart = text.TranslatePoint(new Point(0, 0), row)!.Value.X + text.Padding.Left;

            Assert.Equal((double)row.FindResource("SpacingSM")!, textStart - cellRight, 0.5);
        }

        [AvaloniaFact]
        public void Row_TheTwoToggles_AreSpacingIconsApartAndEndSpacingIconsBeforeTheRowEnd()
        {
            var row = RowOf(scene.LayerNodeOfA(0));
            var slots = row.Toggles.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("slot")).ToList();
            var mask = ToggleOf(slots.Single(slot => slot.Classes.Contains("mask")));
            var eye = ToggleOf(slots.Single(slot => slot.Classes.Contains("visibility")));

            var maskRight = mask.TranslatePoint(new Point(mask.Bounds.Width, 0), row)!.Value.X;
            var eyeLeft = eye.TranslatePoint(new Point(0, 0), row)!.Value.X;
            var eyeRight = eye.TranslatePoint(new Point(eye.Bounds.Width, 0), row)!.Value.X;

            Assert.Equal((double)mask.FindResource("ControlHeightXS")!, mask.Bounds.Width, 0.5);
            Assert.Equal((double)eye.FindResource("ControlHeightXS")!, eye.Bounds.Width, 0.5);
            Assert.Equal((double)eye.FindResource("SpacingIcons")!, eyeLeft - maskRight, 0.5);
            Assert.Equal((double)eye.FindResource("SpacingIcons")!, row.Bounds.Width - eyeRight, 0.5);
        }

        private static ToggleButton ToggleOf(Border slot) =>
            slot.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.IsVisible);

        [AvaloniaFact]
        public void Row_AReusedRow_TakesTheCursorClassOfItsNewNode()
        {
            scene.NodeB.IsExpanded = false;
            window.Settle();
            var layerOfA = scene.LayerNodeOfA(0);
            scene.Tree.CursorNode = layerOfA;
            window.Settle();
            var rowsOfA = Panel.Children.OfType<RowTree>().Where(row => row.DataContext is TreeNode node && node.IsOrIsUnder(scene.NodeA)).ToList();
            Assert.Contains("cursor", RowOf(layerOfA).Classes);

            scene.NodeA.IsExpanded = false;
            window.Settle();
            scene.NodeB.IsExpanded = true;
            window.Settle();
            var layerOfB = scene.LayerNodeOfB(0);
            scene.Tree.CursorNode = layerOfB;
            window.Settle();

            var reused = RowOf(layerOfB);
            Assert.Contains(reused, rowsOfA);
            Assert.Contains("cursor", reused.Classes);
            Assert.All(Panel.Children.OfType<RowTree>().Where(row => row.IsVisible),
                row => Assert.Equal(((TreeNode)row.DataContext!).IsCursor, row.Classes.Contains("cursor")));
        }

        [AvaloniaFact]
        public void Row_TheInspectedNode_HasTheInspectedClass()
        {
            var inspected = scene.LayerNodeOfA(0);

            scene.Tree.Inspect(inspected);
            window.Settle();

            Assert.Contains("inspected", RowOf(inspected).Classes);
            Assert.DoesNotContain("inspected", RowOf(scene.LayerNodeOfA(1)).Classes);
        }

        [AvaloniaFact]
        public void Row_AtRest_HasTheBandAtFullWidthAndTheContentFromItsIndent()
        {
            var layer = scene.LayerNodeOfA(0);
            scene.Tree.SelectedNode = null;
            scene.Tree.CursorNode = scene.NodeA;
            window.Settle();
            var row = RowOf(layer);
            var band = Named<Border>(row, "band");
            var indent = row.Place!.Indent;

            Assert.True(indent > 0);
            Assert.Equal(Colors.Transparent, TreeLook.FillOf(row.Background));
            Assert.Equal(Token("RowRestBandBrush"), ColorOf(band.Background));
            Assert.Equal(0, band.Bounds.X);
            Assert.Equal(row.Bounds.Width, band.Bounds.Width);
            Assert.Equal(indent, row.IndentedContent.Bounds.X);
            Assert.Equal(row.Bounds.Width - indent, row.IndentedContent.Bounds.Width);
        }

        [AvaloniaFact]
        public void Row_TheCursorRow_HasTheBandAtFullWidth()
        {
            var layer = scene.LayerNodeOfA(0);
            scene.Tree.SelectedNode = null;
            scene.Tree.CursorNode = layer;
            window.Settle();
            var row = RowOf(layer);

            Assert.True(row.Place!.Indent > 0);
            Assert.Equal(Token("RowRestBandBrush"), ColorOf(row.Background));
            Assert.Equal(Colors.Transparent, TreeLook.FillOf(Named<Border>(row, "band").Background));
            Assert.Equal(0, row.Bounds.X);
            Assert.Equal(Panel.Bounds.Width, row.Bounds.Width);
        }

        [AvaloniaFact]
        public void Show_AGroupRow_HasTheFolderIcon()
        {
            var group = Scene.LayersOf(scene.NodeA);

            Assert.Equal("Folder", RowOf(group).IconKey);
        }

        [AvaloniaFact]
        public void Show_TheNameOfACardAndOfAnItem_IsTwelvePixelsNormal()
        {
            var cardName = Named<TextBoxEditable>(RowOf(scene.NodeA), "PART_Name");
            var itemPlace = Panel.Layout.Places.First(place => !place.CanToggle);
            var itemName = Named<TextBoxEditable>(RowOf(itemPlace), "PART_Name");

            Assert.Equal(12, cardName.FontSize);
            Assert.Equal(FontWeight.Normal, cardName.FontWeight);
            Assert.Equal(FontWeight.Normal, itemName.FontWeight);
        }

        [AvaloniaFact]
        public void Roots_OfThePanel_AreTheRootsOfTheTree()
        {
            Assert.Same(scene.Tree.Roots, Panel.Roots);
        }

        [AvaloniaFact]
        public void Text_TheNameBoxOfALayer_ShowsAndWritesTheNameOfTheLayer()
        {
            var nameBox = Named<TextBoxEditable>(RowOf(scene.LayerNodeOfA(0)), "PART_Name");

            Assert.Equal(scene.Layer.PrefabService.Name.Value, nameBox.Text);
            nameBox.Text = "Renamed";
            Assert.Equal("Renamed", scene.Layer.PrefabService.Name.Value);
        }
    }
}
