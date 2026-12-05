// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Texts;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;

namespace CMiX.Studio.Avalonia.Tests.Tree.Move
{
    // The panel of the tree during a drag: the entries at the places of a candidate, the dragged entry, the dimmed entries and the drop target.
    public class PanelTreeEntriesDragTests : IDisposable
    {
        private readonly TreeDropRules service = new();
        private readonly Scene scene;
        private readonly Window window;
        private readonly PanelProjectTree view;

        // Layer 1 of A has two entities, a filter and modifiers. Layer 2 of A is empty. Every card with entries is open.
        public PanelTreeEntriesDragTests()
        {
            scene = CreateScene([2, 1], s => AddKinds(s.Layer));
            TestServiceProviderFactory.ExpandAll(scene.Tree);
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            view = screen.View;
            window = screen.Window;
        }

        public void Dispose() => window.Close();

        private PanelTreeEntries Panel => view.Entries;

        private TreeNode Entity(int index) => scene.Group<EntitiesGroup>(0).Children[index];

        private TreeDragLook LookOf(TreeNode source, Func<TreeCandidate, bool> pick)
        {
            var live = TreeSnapshot.Of(scene.Tree.Roots);
            var entry = live.EntryOf(source)!;
            var candidates = new TreeCandidates(new TreeSlots(service), service, TreeSizes.Default).Of(live, entry);
            var liveEntries = TreeLiveEntries.Of(live);
            return TreeDragLook.Of(liveEntries, entry, candidates.First(pick), TreeBrightEntries.Of(liveEntries, entry, candidates));
        }

        private TreeDragLook Show(TreeDragLook look)
        {
            Panel.ShowDrag(look);
            window.Settle();
            return look;
        }

        private static bool IsInside(TreeCandidate candidate, TreeNode target) =>
            candidate.Slot.Position == DropPosition.Inside && ReferenceEquals(candidate.Slot.ShownTarget.Model, target.Item);

        private EntryTree EntryOf(TreeEntryKey key) => Assert.IsType<EntryTree>(Panel.EntryOf(key));

        private static Color ColorOf(IBrush? brush) => brush is ISolidColorBrush solid ? solid.Color : Colors.Transparent;

        private static Color Token(string key) => ColorOf((IBrush)Application.Current!.FindResource(key)!);

        private static Color TextOf(EntryTree entry) => ColorOf(entry.NameText.Foreground);

        [AvaloniaFact]
        public void ShowDrag_ACandidate_PlacesEveryEntryAtItsPlaceInTheCandidate()
        {
            var look = Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));

            Assert.All(look.Layout.Places, place => Assert.Equal(place.Y, PanelTreeEntries.GetTop(EntryOf(place.Key))));
            Assert.Equal(look.Layout.TotalHeight, Panel.Bounds.Height);
        }

        [AvaloniaFact]
        public void ShowDrag_TheDraggedEntry_SnapsIntoItsLandingPlaceAtItsNewDepth()
        {
            var look = Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));
            var dragged = EntryOf(look.Dragged);

            Assert.Equal(look.Candidate.Place.Y, PanelTreeEntries.GetTop(dragged));
            Assert.Equal(look.Candidate.Place.Indent, dragged.IndentPadding.Left);
            Assert.Equal(TreeLayers.DraggedEntry, dragged.ZIndex);
            Assert.Null(dragged.Transitions);
            Assert.Equal(Token("TreeEntryDraggedBrush"), ColorOf(dragged.Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(dragged));
        }

        [AvaloniaFact]
        public void ShowDrag_ADraggedCard_ShowsItClosed()
        {
            var layer = scene.LayerNodeOfA(0);
            var look = Show(LookOf(layer, candidate => candidate.Slot.Position == DropPosition.After && ReferenceEquals(candidate.Slot.Target, scene.LayerNodeOfA(1))));

            Assert.DoesNotContain(look.Layout.Places, place => look.Dragged.Equals(place.Key.Parent));
            Assert.True(layer.IsExpanded);
        }

        [AvaloniaFact]
        public void ShowDrag_AnEntryThatCanNotTakeTheDrop_IsAReadableGreyWithNoOpacity()
        {
            var look = Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));
            var modifier = EntryOf(TreeKeys.Of(scene.Group<ModifiersGroup>(0).Children[0]));

            Assert.Equal(TreeEntryLight.Dimmed, look.LightOf(TreeKeys.Of(scene.Group<ModifiersGroup>(0).Children[0])));
            Assert.Equal(Token("TreeEntryDimmedBandBrush"), ColorOf(modifier.Band.Background));
            Assert.Equal(Token("TextMutedBrush"), TextOf(modifier));
            Assert.Equal(Token("IconMutedBrush"), IconOf(modifier));
            Assert.All(modifier.Toggles.GetVisualDescendants().OfType<ToggleButton>(),
                toggle => Assert.Equal(Token("TextMutedBrush"), ColorOf(toggle.GetValue(TextElement.ForegroundProperty))));
            Assert.Equal(1, modifier.Opacity);
        }

        private void PointAt(EntryTree entry)
        {
            TreeDragMouse.Render(window);
            window.MouseMove(entry.TranslatePoint(new Point(entry.Bounds.Width - 100, entry.Bounds.Height / 2), window)!.Value);
            window.Settle();
        }

        [AvaloniaFact]
        public void ShowDrag_TheDraggedEntryUnderThePointer_HasTheDraggedSurface()
        {
            var look = Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));
            var dragged = EntryOf(look.Dragged);

            PointAt(dragged);

            Assert.True(dragged.IsPointerOver);
            Assert.Equal(Token("TreeEntryDraggedBrush"), ColorOf(dragged.Background));
        }

        [AvaloniaFact]
        public void ShowDrag_ADimmedEntryUnderThePointer_ShowsNoHover()
        {
            Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));
            var modifier = EntryOf(TreeKeys.Of(scene.Group<ModifiersGroup>(0).Children[0]));

            PointAt(modifier);

            Assert.True(modifier.IsPointerOver);
            Assert.Equal(Colors.Transparent, ColorOf(modifier.Background));
            Assert.Equal(Token("TreeEntryDimmedBandBrush"), ColorOf(modifier.Band.Background));
        }

        [AvaloniaFact]
        public void ShowDrag_AnEntryThatCanTakeTheDrop_StaysBright()
        {
            var look = Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));
            var sibling = EntryOf(TreeKeys.Of(Entity(1)));

            Assert.Equal(TreeEntryLight.Rest, look.LightOf(TreeKeys.Of(Entity(1))));
            Assert.Equal(Token("EntryRestBandBrush"), ColorOf(sibling.Band.Background));
            Assert.Equal(Token("TextQuietBrush"), TextOf(sibling));
        }

        [AvaloniaFact]
        public void ShowDrag_AMoveIntoAnotherCard_OutlinesThatCard()
        {
            var target = scene.LayerNodeOfA(1);
            Show(LookOf(Entity(0), candidate => IsInside(candidate, target)));

            Assert.Same(target, Panel.Surfaces.DropTarget);
            Assert.True(Panel.Surfaces.Outline.IsVisible);
            Assert.Equal(TreeKeys.Of(target), Panel.Surfaces.Outline.Place!.Key);
        }

        [AvaloniaFact]
        public void ShowDrag_AFullWidthCard_DrawsTheOutlineInsideTheClipOfItsParent()
        {
            Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));
            var outline = Panel.Surfaces.Outline;
            var clip = outline.GetVisualAncestors().OfType<Visual>().First(visual => visual.ClipToBounds);

            var topLeft = outline.TranslatePoint(default, clip)!.Value;
            var bottomRight = outline.TranslatePoint(new Point(outline.Bounds.Width, outline.Bounds.Height), clip)!.Value;

            Assert.True(topLeft.X >= 0, $"left {topLeft.X}");
            Assert.True(topLeft.Y >= 0, $"top {topLeft.Y}");
            Assert.True(bottomRight.X <= clip.Bounds.Width, $"right {bottomRight.X} for a clip of {clip.Bounds.Width}");
            Assert.True(bottomRight.Y <= clip.Bounds.Height, $"bottom {bottomRight.Y} for a clip of {clip.Bounds.Height}");
        }

        [AvaloniaFact]
        public void ShowDrag_ATargetUnderTheFirstEntry_FramesTheBoxNotTheGap()
        {
            Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));
            var outline = Panel.Surfaces.Outline;
            var place = outline.Place!;

            Assert.True(place.Y > 0);
            Assert.Equal(place.Y, outline.Bounds.Y);
            Assert.Equal(place.Y + place.AreaHeight, outline.Bounds.Bottom);
            Assert.Equal(outline.BorderThickness.Left, outline.BorderThickness.Top);
            Assert.True(outline.ZIndex > TreeLayers.CursorEntry);
        }

        [AvaloniaFact]
        public void ShowDrag_ANewCandidate_KeepsTheAreaOfACardThatStays()
        {
            var composition = TreeKeys.Of(scene.NodeA);
            Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));
            var area = Panel.Surfaces.CardAreaOf(composition);

            var look = Show(LookOf(Entity(0), candidate => candidate.Slot.Position == DropPosition.After && ReferenceEquals(candidate.Slot.Target, Entity(1))));

            Assert.NotNull(area);
            Assert.Same(area, Panel.Surfaces.CardAreaOf(composition));
            Assert.Equal(look.Layout.PlaceOf(composition), area.Place);
        }

        [AvaloniaFact]
        public void ShowDrag_AReorderInTheSameParent_ShowsNoOutline()
        {
            var look = Show(LookOf(Entity(0), candidate => candidate.Slot.Position == DropPosition.After && ReferenceEquals(candidate.Slot.Target, Entity(1))));

            Assert.Equal(TreeKeys.Of(Entity(0)).Parent, look.Dragged.Parent);
            Assert.Null(Panel.Surfaces.DropTarget);
            Assert.False(Panel.Surfaces.Outline.IsVisible);
        }

        [AvaloniaFact]
        public void ShowDrag_ASelectedEntry_HidesTheSelectionMark()
        {
            scene.Tree.SelectByClick(Entity(1));
            window.Settle();

            Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));

            Assert.False(EntryOf(TreeKeys.Of(Entity(1))).IsSelected);
        }

        [AvaloniaFact]
        public void ShowLiveTree_AfterADrag_PutsEveryEntryBackAtRest()
        {
            var selected = Entity(1);
            scene.Tree.SelectByClick(selected);
            Show(LookOf(Entity(0), candidate => IsInside(candidate, scene.LayerNodeOfA(1))));

            Panel.ShowLiveTree();
            window.Settle();

            Assert.All(Panel.Layout.Places, place => Assert.Equal(place.Y, PanelTreeEntries.GetTop(EntryOf(place.Key))));
            Assert.All(Panel.Layout.Places, place => Assert.DoesNotContain(EntryTree.DimmedClass, EntryOf(place.Key).Classes));
            Assert.Null(Panel.Surfaces.DropTarget);
            Assert.True(EntryOf(TreeKeys.Of(selected)).IsSelected);
        }
    }
}
