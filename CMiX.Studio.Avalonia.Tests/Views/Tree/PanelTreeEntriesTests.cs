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
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree
{
    public class PanelTreeEntriesTests : IDisposable
    {
        private readonly Scene scene = CreateScene();
        private readonly Window window;
        private readonly PanelProjectTree view;

        public PanelTreeEntriesTests()
        {
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            view = screen.View;
            window = screen.Window;
        }

        public void Dispose() => window.Close();

        private PanelTreeEntries Panel => view.Entries;

        private EntryTree EntryOf(TreeNode node) => Assert.IsType<EntryTree>(Panel.EntryOf(TreeKeys.Of(node)));

        private EntryTree EntryOf(TreePlace place) => Assert.IsType<EntryTree>(Panel.EntryOf(place.Key));

        private static T Named<T>(Control root, string name) where T : Control =>
            root.GetVisualDescendants().OfType<T>().First(control => control.Name == name);

        private Rect BoxOf(EntryTree entry) => new(entry.Box.TranslatePoint(new Point(0, 0), Panel)!.Value, entry.Box.Bounds.Size);

        private Point InWindow(double x, double y) => Panel.TranslatePoint(new Point(x, y), window)!.Value;

        [AvaloniaFact]
        public void Arrange_VisibleEntries_PutsEachEntryAtItsIndexTimesThePitch()
        {
            var places = Panel.Layout.Places;

            Assert.True(places.Count > 3);
            for (var index = 0; index < places.Count; index++)
                Assert.Equal(index * TreeSizes.Default.Pitch, BoxOf(EntryOf(places[index])).Y);
        }

        [AvaloniaFact]
        public void Arrange_EveryEntry_HasABoxOneEntryHighAndAsWideAsThePanel()
        {
            Assert.All(Panel.Layout.Places, place =>
            {
                var box = BoxOf(EntryOf(place));
                Assert.Equal(TreeSizes.Default.EntryHeight, box.Height);
                Assert.Equal(0, box.X);
                Assert.Equal(Panel.Bounds.Width, box.Width);
            });
        }

        [AvaloniaFact]
        public void Arrange_EntriesAtSeveralDepths_IndentTheContentTreeIndentPerDepth()
        {
            Assert.Contains(Panel.Layout.Places, place => place.Depth >= 2);
            Assert.All(Panel.Layout.Places, place =>
            {
                var entry = EntryOf(place);
                Assert.Equal(place.Depth * TokenSize("TreeIndent"), entry.IndentedContent.TranslatePoint(new Point(0, 0), entry)!.Value.X);
            });
        }

        [AvaloniaFact]
        public void Arrange_TwoEntries_AreSpacingXSApartBetweenTheirBoxes()
        {
            var places = Panel.Layout.Places;

            Assert.Equal(TokenSize("SpacingXS"), Panel.EntryGap);
            for (var index = 1; index < places.Count; index++)
            {
                Assert.Equal(BoxOf(EntryOf(places[index - 1])).Bottom + TokenSize("SpacingXS"), BoxOf(EntryOf(places[index])).Y);
                Assert.Equal(EntryOf(places[index - 1]).Bounds.Bottom, EntryOf(places[index]).Bounds.Y);
            }
        }

        [AvaloniaFact]
        public void Press_HalfAPixelAboveTheLowerBox_SelectsTheLowerEntry()
        {
            var lower = EntryOf(Panel.Layout.Places[2]);

            window.Click(InWindow(Panel.Bounds.Width - 100, BoxOf(lower).Y - 0.5));

            Assert.Same(lower.DataContext, scene.Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void Press_HalfAPixelBelowTheUpperBox_SelectsTheUpperEntry()
        {
            var upper = EntryOf(Panel.Layout.Places[1]);

            window.Click(InWindow(Panel.Bounds.Width - 100, BoxOf(upper).Bottom + 0.5));

            Assert.Same(upper.DataContext, scene.Tree.SelectedNode);
        }

        [AvaloniaTheory]
        [InlineData(0)]
        [InlineData(2)]
        public void Arrange_AnEntryAtADepth_HasTheBandAndTheOutlineAtFullWidth(int depth)
        {
            var entry = EntryOf(Panel.Layout.Places.First(place => place.Depth == depth));

            Assert.All(new[] { entry.Band, Named<Border>(entry, "outline") }, box =>
            {
                Assert.Equal(0, box.TranslatePoint(new Point(0, 0), entry)!.Value.X);
                Assert.Equal(entry.Bounds.Width, box.Bounds.Width);
            });
        }

        [AvaloniaFact]
        public void Arrange_EveryEntry_DrawsFourEdgesOfOutlineThicknessAndAllCorners()
        {
            Assert.All(Panel.Layout.Places, place =>
            {
                var entry = EntryOf(place);
                var outline = Named<Border>(entry, "outline");

                Assert.Equal(Token("OutlineWidgetBrush"), ColorOf(outline.BorderBrush));
                Assert.Equal(TokenThickness("OutlineThickness"), outline.BorderThickness);
                Assert.Equal(BoxOf(entry), new Rect(outline.TranslatePoint(new Point(0, 0), Panel)!.Value, outline.Bounds.Size));
                Assert.Equal(TokenCorner("CornerRadiusAll"), outline.CornerRadius);
                Assert.Equal(TokenCorner("CornerRadiusAll"), entry.CornerRadius);
            });
        }

        private static CornerRadius TokenCorner(string key) => (CornerRadius)Application.Current!.FindResource(key)!;

        [AvaloniaFact]
        public void CursorFrame_AMiddleEntry_FramesTheBoxOfTheEntry()
        {
            var places = Panel.Layout.Places;
            var above = EntryOf(places[1]);
            var entry = EntryOf(places[2]);
            scene.Tree.CursorNode = (TreeNode)entry.DataContext!;
            window.Settle();

            var frame = Named<Border>(entry, "cursorFrame");

            Assert.True(frame.IsEffectivelyVisible);
            Assert.Equal(places[2].Y, frame.TranslatePoint(new Point(0, 0), Panel)!.Value.Y);
            Assert.Equal(places[2].EntryHeight, frame.Bounds.Height);
            Assert.Equal(frame.BorderThickness.Left, frame.BorderThickness.Top);
            Assert.True(entry.ZIndex > above.ZIndex);
            Assert.All(frame.GetVisualAncestors().TakeWhile(visual => visual != Panel), visual => Assert.False(visual.ClipToBounds, visual.GetType().Name));
        }

        [AvaloniaFact]
        public void CursorFrame_TheFirstEntry_StaysInsideTheBox()
        {
            var entry = EntryOf(Panel.Layout.Places[0]);
            scene.Tree.CursorNode = (TreeNode)entry.DataContext!;
            window.Settle();

            var frame = Named<Border>(entry, "cursorFrame");

            Assert.Equal(BoxOf(entry).Y, frame.TranslatePoint(new Point(0, 0), Panel)!.Value.Y);
            Assert.Equal(BoxOf(entry).Height, frame.Bounds.Height);
        }

        [AvaloniaFact]
        public void Arrange_EveryEntry_HasTheEntryLayer()
        {
            Assert.All(Panel.Layout.Places, place => Assert.Equal(TreeLayers.Entry, EntryOf(place).ZIndex));
        }

        [AvaloniaFact]
        public void IsExpanded_AClosedCard_HidesItsEntriesAndMovesTheNextEntriesUp()
        {
            var layer = scene.LayerNodeOfA(0);
            var topOfB = BoxOf(EntryOf(scene.NodeB)).Y;

            scene.NodeA.IsExpanded = false;
            window.Settle();

            Assert.Null(Panel.EntryOf(TreeKeys.Of(layer)));
            var indexOfB = Panel.Layout.Places.ToList().FindIndex(place => place.Key == TreeKeys.Of(scene.NodeB));
            Assert.True(BoxOf(EntryOf(scene.NodeB)).Y < topOfB);
            Assert.Equal(indexOfB * TreeSizes.Default.Pitch, BoxOf(EntryOf(scene.NodeB)).Y);
        }

        [AvaloniaFact]
        public void IsExpanded_ACardClosesAndOpens_KeepsTheEntryControlOfEachShownEntry()
        {
            var entryB = EntryOf(scene.NodeB);

            scene.NodeA.IsExpanded = false;
            window.Settle();
            scene.NodeA.IsExpanded = true;
            window.Settle();

            Assert.Same(entryB, EntryOf(scene.NodeB));
        }

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void OnEntryTapped_TheIconOfACard_KeepsTheCardAsItIs(bool isExpanded)
        {
            scene.NodeA.IsExpanded = isExpanded;
            window.Settle();

            window.Click(EntryOf(scene.NodeA).IconHit);

            Assert.Equal(isExpanded, scene.NodeA.IsExpanded);
        }

        [AvaloniaFact]
        public void OnEntryTapped_TheIconOfAnItem_ChangesNothing()
        {
            var place = Panel.Layout.Places.First(candidate => !candidate.CanToggle);
            var entry = EntryOf(place);
            var node = Assert.IsType<TreeNode>(entry.DataContext);
            var wasExpanded = node.IsExpanded;
            var entryCount = Panel.Layout.Places.Count;

            window.Click(entry.IconHit);

            Assert.Equal(wasExpanded, node.IsExpanded);
            Assert.Equal(entryCount, Panel.Layout.Places.Count);
        }

        [AvaloniaFact]
        public void Arrange_TheTogglesOfALayer_SitAtTheRightEdgeWithTheTokenGap()
        {
            var entry = EntryOf(scene.LayerNodeOfA(0));
            var slots = entry.Toggles.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("slot")).ToList();
            var visibility = slots.Single(slot => slot.Classes.Contains("visibility"));
            var solo = slots.Single(slot => slot.Classes.Contains("solo"));

            var visibilityLeft = visibility.TranslatePoint(new Point(0, 0), entry)!.Value.X;
            var soloLeft = solo.TranslatePoint(new Point(0, 0), entry)!.Value.X;

            Assert.Equal(TokenSize("TreeToggleSize"), visibility.Bounds.Width);
            Assert.Equal(TokenSize("TreeToggleSize"), solo.Bounds.Width);
            Assert.Equal(entry.Bounds.Width - TokenThickness("EntryContentMargin").Right, visibilityLeft + visibility.Bounds.Width, 0.5);
            Assert.Equal(TokenSize("TreeToggleGap"), visibilityLeft - (soloLeft + solo.Bounds.Width), 0.5);
        }

        [AvaloniaFact]
        public void Arrange_TheTogglesAtEveryDepth_LineUp()
        {
            var rights = Panel.Layout.Places.Select(place => EntryOf(place).Toggles)
                .Select(toggles => toggles.TranslatePoint(new Point(toggles.Bounds.Width, 0), Panel)!.Value.X).Distinct().ToList();

            Assert.Single(rights);
        }

        [AvaloniaFact]
        public void Show_AnEntryThatMovesWithTheDefaultTime_SlidesItsRenderIn160MillisecondsAndNotItsTop()
        {
            var moved = CreateScene([1, 1]);
            var other = new PanelProjectTree { DataContext = moved.Tree };
            var screen = new Window { Content = other, Width = 400, Height = 600 };
            screen.Show();
            TreeTestScreen.Settle(screen);
            var entry = Assert.IsType<EntryTree>(other.Entries.EntryOf(moved.Tree.CompositionNodes()[1]));
            var before = PanelTreeEntries.GetTop(entry);

            moved.Tree.CompositionNodes()[0].IsExpanded = false;
            other.Entries.ApplyTreeChanges();

            var transition = Assert.Single(entry.Transitions!.OfType<TransformOperationsTransition>());
            var top = PanelTreeEntries.GetTop(entry);
            var shown = TreeEntrySlide.ShownTopOf(entry);
            screen.Close();

            Assert.Same(Visual.RenderTransformProperty, transition.Property);
            Assert.Equal(TimeSpan.FromMilliseconds(160), transition.Duration);
            Assert.True(top < before);
            Assert.True(shown > top);
        }

        [AvaloniaFact]
        public void Show_AnEntry_HasTheRestBandAndTheRestText()
        {
            var entry = EntryOf(scene.LayerNodeOfA(0));

            Assert.Equal(Token("EntryRestBandBrush"), ColorOf(Named<Border>(entry, "band").Background));
            Assert.Equal(Token("TextQuietBrush"), ColorOf(Named<TextBoxEditable>(entry, "PART_Name").Foreground));
        }

        [AvaloniaFact]
        public void Show_TheIconOfAnEntry_HasTheKindColourAndTheIconSize()
        {
            var node = scene.NodeA;
            var icon = Named<AppIcon>(EntryOf(node), "PART_KindIcon");
            var expected = CategoryPalette.FromApplication().For(node.Category!.Value, node.ComposableDepth, node.KindDepth).Of(ToneRole.KindSelected);

            Assert.Equal(expected, ColorOf(icon.Foreground));
            Assert.Equal((double)icon.FindResource("IconSize")!, icon.Size);
            Assert.Equal(TokenThickness("IconCellMargin").Left + (double)icon.FindResource("ChevronSize")! + (double)icon.FindResource("SpacingIcons")!, icon.TranslatePoint(new Point(0, 0), Named<Border>(EntryOf(node), "PART_Icons"))!.Value.X);
        }

        [AvaloniaFact]
        public void Entry_TheKindIcon_IsSpacingIconsAfterTheChevronCellAndIconCellMarginBeforeTheEndOfItsCell()
        {
            var entry = EntryOf(scene.LayerNodeOfA(0));
            var icon = Named<AppIcon>(entry, "PART_KindIcon");
            var cell = Named<Border>(entry, "PART_Icons");
            var origin = icon.TranslatePoint(new Point(0, 0), entry.Box)!.Value;
            var chevronRight = entry.ChevronHit.TranslatePoint(new Point(entry.ChevronHit.Bounds.Width, 0), entry.Box)!.Value.X;

            Assert.Equal((double)entry.FindResource("ControlHeightMD")!, entry.Box.Bounds.Height);
            Assert.Equal((double)entry.FindResource("SpacingIcons")!, origin.X - chevronRight, 0.5);
            Assert.Equal(TokenThickness("IconCellMargin").Right, cell.TranslatePoint(new Point(cell.Bounds.Width, 0), entry.Box)!.Value.X - (origin.X + icon.Bounds.Width), 0.5);
            var inset = ((double)entry.FindResource("ControlHeightMD")! - (double)entry.FindResource("IconSize")!) / 2;
            var square = icon.GetVisualDescendants().OfType<Viewbox>().Single();
            var top = square.TranslatePoint(new Point(0, 0), entry.Box)!.Value.Y;
            Assert.Equal(inset, top, 0.5);
            Assert.Equal(inset, entry.Box.Bounds.Height - (top + square.Bounds.Height), 0.5);
        }

        private static Chevron ChevronOf(EntryTree entry) => entry.GetVisualDescendants().OfType<Chevron>().Single();

        private static double LeftIn(Visual part, Visual root) => part.TranslatePoint(new Point(0, 0), root)!.Value.X;

        [AvaloniaFact]
        public void Entry_TheChevronOfACard_IsChevronSizeAtIconCellMarginFromTheIndentBeforeTheKindIcon()
        {
            var entry = EntryOf(scene.NodeA);
            var chevron = ChevronOf(entry);
            var indented = entry.IndentedContent;
            var size = (double)entry.FindResource("ChevronSize")!;
            var margin = TokenThickness("IconCellMargin");

            Assert.True(chevron.IsVisible);
            Assert.Equal(size, chevron.Bounds.Width, 0.5);
            Assert.Equal(size, chevron.Bounds.Height, 0.5);
            Assert.Equal(margin.Left, LeftIn(chevron, entry) - LeftIn(indented, entry), 0.5);
            Assert.Equal(LeftIn(chevron, entry) + size + (double)entry.FindResource("SpacingIcons")!, LeftIn(entry.IconHit, entry), 0.5);
            Assert.Equal(entry.Bounds.Height / 2, chevron.TranslatePoint(new Point(0, size / 2), entry)!.Value.Y, 0.5);
        }

        [AvaloniaFact]
        public void Entry_AnItem_HasAnEmptyChevronCellAndItsIconWhereTheIconOfACardIsAtTheSameDepth()
        {
            var item = Panel.Layout.Places.First(place => !place.CanToggle);
            var card = Panel.Layout.Places.First(place => place.CanToggle);
            var itemEntry = EntryOf(item);
            var cardEntry = EntryOf(card);

            Assert.False(ChevronOf(itemEntry).IsVisible);
            Assert.Equal(cardEntry.ChevronHit.Bounds.Width, itemEntry.ChevronHit.Bounds.Width);
            Assert.Equal(LeftIn(Named<AppIcon>(cardEntry, "PART_KindIcon"), cardEntry) - card.Indent, LeftIn(Named<AppIcon>(itemEntry, "PART_KindIcon"), itemEntry) - item.Indent);
            Assert.Equal(LeftIn(cardEntry.NameText, cardEntry) - card.Indent, LeftIn(itemEntry.NameText, itemEntry) - item.Indent);
        }

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void OnEntryTapped_TheChevronOfACard_ClosesAndOpensTheCard(bool isExpanded)
        {
            scene.NodeA.IsExpanded = isExpanded;
            window.Settle();

            window.Click(EntryOf(scene.NodeA).ChevronHit);

            Assert.Equal(!isExpanded, scene.NodeA.IsExpanded);
        }

        [AvaloniaFact]
        public void OnEntryTapped_TheChevronOfACard_KeepsTheSelection()
        {
            scene.Tree.SelectedNode = scene.NodeB;
            window.Settle();

            window.Click(EntryOf(scene.NodeA).ChevronHit);

            Assert.Same(scene.NodeB, scene.Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void IsExpanded_ACard_TurnsItsChevronDownWhenOpenAndRightWhenClosed()
        {
            var chevron = ChevronOf(EntryOf(scene.NodeA));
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
            var chevron = ChevronOf(EntryOf(scene.NodeA));

            scene.NodeA.IsExpanded = false;
            Panel.ApplyTreeChanges();
            Dispatcher.UIThread.RunJobs();

            Assert.NotEqual(-90, chevron.Angle);
        }

        [AvaloniaFact]
        public void Entry_AReusedEntryOfAnOpenCard_ShowsTheOpenChevronAtOnce()
        {
            scene.LayerNodeOfB(0).IsExpanded = true;
            scene.NodeB.IsExpanded = false;
            window.Settle();
            var entriesOfA = Panel.Children.OfType<EntryTree>().Where(entry => entry.DataContext is TreeNode node && node.IsOrIsUnder(scene.NodeA)).ToList();
            scene.NodeA.IsExpanded = false;
            window.Settle();

            scene.NodeB.IsExpanded = true;
            Panel.ApplyTreeChanges();
            Dispatcher.UIThread.RunJobs();

            var reused = EntryOf(scene.LayerNodeOfB(0));
            Assert.Contains(reused, entriesOfA);
            Assert.True(ChevronOf(reused).IsOpen);
            Assert.Equal(0, ChevronOf(reused).Angle);
        }

        [AvaloniaFact]
        public void Entry_TheName_StartsSpacingSMAfterTheIconCell()
        {
            var entry = EntryOf(scene.LayerNodeOfA(0));
            var cell = Named<Border>(entry, "PART_Icons");
            var text = Named<TextBlockHighlighted>(entry, "textDisplay");
            var cellRight = cell.TranslatePoint(new Point(cell.Bounds.Width, 0), entry)!.Value.X;
            var textStart = text.TranslatePoint(new Point(0, 0), entry)!.Value.X + text.Padding.Left;

            Assert.Equal((double)entry.FindResource("SpacingSM")!, textStart - cellRight, 0.5);
        }

        [AvaloniaFact]
        public void Entry_TheTwoToggles_AreSpacingIconsApartAndEndSpacingIconsBeforeTheEntryEnd()
        {
            var entry = EntryOf(scene.LayerNodeOfA(0));
            var slots = entry.Toggles.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("slot")).ToList();
            var solo = ToggleOf(slots.Single(slot => slot.Classes.Contains("solo")));
            var eye = ToggleOf(slots.Single(slot => slot.Classes.Contains("visibility")));

            var soloRight = solo.TranslatePoint(new Point(solo.Bounds.Width, 0), entry)!.Value.X;
            var eyeLeft = eye.TranslatePoint(new Point(0, 0), entry)!.Value.X;
            var eyeRight = eye.TranslatePoint(new Point(eye.Bounds.Width, 0), entry)!.Value.X;

            Assert.Equal((double)solo.FindResource("ControlHeightXS")!, solo.Bounds.Width, 0.5);
            Assert.Equal((double)eye.FindResource("ControlHeightXS")!, eye.Bounds.Width, 0.5);
            Assert.Equal((double)eye.FindResource("SpacingIcons")!, eyeLeft - soloRight, 0.5);
            Assert.Equal((double)eye.FindResource("SpacingIcons")!, entry.Bounds.Width - eyeRight, 0.5);
        }

        private static ToggleButton ToggleOf(Border slot) =>
            slot.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.IsVisible);

        [AvaloniaFact]
        public void Entry_AReusedEntry_TakesTheCursorClassOfItsNewNode()
        {
            scene.NodeB.IsExpanded = false;
            window.Settle();
            var layerOfA = scene.LayerNodeOfA(0);
            scene.Tree.CursorNode = layerOfA;
            window.Settle();
            var entriesOfA = Panel.Children.OfType<EntryTree>().Where(entry => entry.DataContext is TreeNode node && node.IsOrIsUnder(scene.NodeA)).ToList();
            Assert.Contains("cursor", EntryOf(layerOfA).Classes);

            scene.NodeA.IsExpanded = false;
            window.Settle();
            scene.NodeB.IsExpanded = true;
            window.Settle();
            var layerOfB = scene.LayerNodeOfB(0);
            scene.Tree.CursorNode = layerOfB;
            window.Settle();

            var reused = EntryOf(layerOfB);
            Assert.Contains(reused, entriesOfA);
            Assert.Contains("cursor", reused.Classes);
            Assert.All(Panel.Children.OfType<EntryTree>().Where(entry => entry.IsVisible),
                entry => Assert.Equal(((TreeNode)entry.DataContext!).IsCursor, entry.Classes.Contains("cursor")));
        }

        [AvaloniaFact]
        public void Entry_TheInspectedNode_HasTheInspectedClass()
        {
            var inspected = scene.LayerNodeOfA(0);

            scene.Tree.Inspect(inspected);
            window.Settle();

            Assert.Contains("inspected", EntryOf(inspected).Classes);
            Assert.DoesNotContain("inspected", EntryOf(scene.LayerNodeOfA(1)).Classes);
        }

        [AvaloniaFact]
        public void Entry_AtRest_HasTheBandAtFullWidthAndTheContentFromItsIndent()
        {
            var layer = scene.LayerNodeOfA(0);
            scene.Tree.SelectedNode = null;
            scene.Tree.CursorNode = scene.NodeA;
            window.Settle();
            var entry = EntryOf(layer);
            var band = Named<Border>(entry, "band");
            var indent = entry.Place!.Indent;

            Assert.True(indent > 0);
            Assert.Equal(Colors.Transparent, TreeLook.FillOf(entry.Background));
            Assert.Equal(Token("EntryRestBandBrush"), ColorOf(band.Background));
            Assert.Equal(0, band.Bounds.X);
            Assert.Equal(entry.Bounds.Width, band.Bounds.Width);
            Assert.Equal(indent, entry.IndentedContent.Bounds.X);
            Assert.Equal(entry.Bounds.Width - indent, entry.IndentedContent.Bounds.Width);
        }

        [AvaloniaFact]
        public void Entry_TheCursorEntry_HasTheBandAtFullWidth()
        {
            var layer = scene.LayerNodeOfA(0);
            scene.Tree.SelectedNode = null;
            scene.Tree.CursorNode = layer;
            window.Settle();
            var entry = EntryOf(layer);

            Assert.True(entry.Place!.Indent > 0);
            Assert.Equal(Token("EntryRestBandBrush"), ColorOf(entry.Background));
            Assert.Equal(Colors.Transparent, TreeLook.FillOf(Named<Border>(entry, "band").Background));
            Assert.Equal(0, entry.Bounds.X);
            Assert.Equal(Panel.Bounds.Width, entry.Bounds.Width);
        }

        [AvaloniaFact]
        public void Show_AGroupEntry_HasTheFolderIcon()
        {
            var group = Scene.LayersOf(scene.NodeA);

            Assert.Equal("Folder", EntryOf(group).IconKey);
        }

        [AvaloniaFact]
        public void Show_TheNameOfACardAndOfAnItem_IsTwelvePixelsNormal()
        {
            var cardName = Named<TextBoxEditable>(EntryOf(scene.NodeA), "PART_Name");
            var itemPlace = Panel.Layout.Places.First(place => !place.CanToggle);
            var itemName = Named<TextBoxEditable>(EntryOf(itemPlace), "PART_Name");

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
            var nameBox = Named<TextBoxEditable>(EntryOf(scene.LayerNodeOfA(0)), "PART_Name");

            Assert.Equal(scene.Layer.Name.Value, nameBox.Text);
            nameBox.Text = "Renamed";
            Assert.Equal("Renamed", scene.Layer.Name.Value);
        }
    }
}
