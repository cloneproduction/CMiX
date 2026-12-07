using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using Xunit;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Menus
{
    // The Add panel: the groups it shows, where it opens next to an anchor, where its search field and its tip are, and what a pick does.
    public class PanelAddTests : IDisposable
    {
        private sealed record Shown(Window Window, Button Anchor, PanelAdd Panel, Scene Scene);

        private readonly List<Shown> shown = new();

        // A panel and its window are closed after each test, so one test does not leave a popup open for the next.
        public void Dispose()
        {
            foreach (var setup in shown)
            {
                setup.Panel.Close();
                setup.Window.Close();
            }

            Dispatcher.UIThread.RunJobs();
        }

        private Shown Show(double left = 40, double top = 100, double width = 900)
        {
            var scene = TreeFixtures.CreateScene([2]);
            var anchor = new Button
            {
                Content = "+", Width = 80, Height = 24,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(left, top, 0, 0),
            };
            var window = new Window { Content = new Panel { Children = { anchor } }, Width = width, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var setup = new Shown(window, anchor, PanelAdd.Of(anchor)!, scene);
            shown.Add(setup);
            return setup;
        }

        // Beside the anchor with a tip, as Ctrl+Right opens it beside an entry of the tree. The anchor is its own card.
        private static void OpenBeside(Shown setup, string? title = null, TreeNode? node = null)
        {
            Open(setup, PopupPlace.BesideEntry, PopupAnchor.Entry(setup.Anchor, setup.Anchor), new PanelAddOptions(title) { ShowsTip = true }, node);
        }

        private static void Open(Shown setup, PopupPlace place, PopupAnchor anchor, PanelAddOptions options, TreeNode? node = null)
        {
            setup.Panel.Open(place, anchor, setup.Scene.Tree.GetAddGroups(node ?? setup.Scene.LayerNode), options);
            Dispatcher.UIThread.RunJobs();
            setup.Window.UpdateLayout();
        }

        // At the middle of the anchor, as Shift+A opens it. The search field or the entry picked last goes on the point.
        private static void OpenUnderCursor(Shown setup)
        {
            var middle = setup.Anchor.TranslatePoint(new Point(40, 12), setup.Window)!.Value;
            Open(setup, PopupPlace.UnderCursor, PopupAnchor.Point(middle, null, setup.Anchor), new PanelAddOptions(null));
        }

        private static double Stitched => (double)Application.Current!.FindResource("SpacingStitched")!;

        private static Rect BoxOf(Shown setup)
        {
            var box = setup.Panel.Card.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Surface");
            return new Rect(box.TranslatePoint(default, setup.Window)!.Value, box.Bounds.Size);
        }

        private static StackPanel TitleRowOf(Shown setup) =>
            setup.Panel.Card.GetVisualDescendants().OfType<StackPanel>().Single(panel => panel.Name == "PART_Title");

        private static Rect SearchOf(Shown setup)
        {
            var search = setup.Panel.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");
            return new Rect(search.TranslatePoint(default, setup.Window)!.Value, search.Bounds.Size);
        }

        [AvaloniaFact]
        public void Of_TwoControlsOfOneWindow_GiveTheSamePanel()
        {
            var setup = Show();
            var other = new Button();
            ((Panel)setup.Window.Content!).Children.Add(other);

            Assert.Same(setup.Panel, PanelAdd.Of(other));
        }

        [AvaloniaFact]
        public void Of_TwoWindows_GiveTwoPanels()
        {
            var first = Show();
            var second = Show();

            Assert.NotSame(first.Panel, second.Panel);
        }

        [AvaloniaFact]
        public void Open_AnyNode_OpensEveryGroupEvenALongOne()
        {
            var setup = Show();

            OpenBeside(setup);

            var groups = setup.Panel.List.Groups!.ToList();
            Assert.Contains(groups, group => group.Items.Count > 8);
            Assert.All(groups, group => Assert.True(setup.Panel.List.IsOpen(group)));
        }

        [AvaloniaFact]
        public void Open_ALayerNode_ShowsItsGroups()
        {
            var setup = Show();

            OpenBeside(setup);

            Assert.True(setup.Panel.IsOpen);
            Assert.Equal(TopLevel, setup.Panel.List.VisibleTexts);
            Assert.Equal(new[] { "Composable", "Content", "Filter", "Modifier" }, setup.Panel.List.Groups!.Where(group => group.HasEnabledItems).Select(group => group.Header));

            PanelAddEntries.Reveal(setup.Window, setup.Panel, "Camera");

            Assert.Equal(new[] { "Entity", "Fullscreen Quad", "Text", "Camera", "Light" }, setup.Panel.List.Card.Group!.Items.Select(item => item.Text));
        }

        private static readonly string[] TopLevel = { "Composable", "Content", "Texture", "Filter", "Modifier" };

        [AvaloniaFact]
        public void Open_AtAnyTarget_ShowsTheKindsAsSubmenus()
        {
            var setup = Show();

            foreach (var node in new[] { setup.Scene.LayerNode, setup.Scene.CompositionNode, null })
            {
                setup.Panel.Open(PopupPlace.BesideEntry, PopupAnchor.Entry(setup.Anchor, setup.Anchor), setup.Scene.Tree.GetAddGroups(node), new PanelAddOptions(null));
                Dispatcher.UIThread.RunJobs();
                setup.Window.UpdateLayout();

                Assert.Equal(TopLevel, setup.Panel.List.VisibleTexts);
                Assert.All(setup.Panel.List.EntryVisuals, entry => Assert.Contains("opens", entry.Classes));
                Assert.Equal(new[] { "Composition", "Layer" }, setup.Panel.List.Groups!.First().Items.Select(item => item.Text));
            }
        }

        // The left of the text of each row of the top level, in the window.
        private static double[] TextStartsOf(Shown setup)
        {
            var texts = setup.Panel.List.VisibleTexts;
            return setup.Panel.List.EntryVisuals
                .Select((entry, index) => entry.GetVisualDescendants().OfType<TextBlock>().First(block => block.Text == texts[index]))
                .Select(block => block.TranslatePoint(default, setup.Window)!.Value.X)
                .ToArray();
        }

        [AvaloniaFact]
        public void Open_TheRowsOfTheTopLevel_StartTheirTextAtTheSameX()
        {
            var setup = Show();

            OpenBeside(setup);

            var starts = TextStartsOf(setup);
            Assert.All(starts, start => Assert.Equal(starts[0], start, 0.5));
        }

        // The search field is the widest part of the list, so a row that ends at its right edge takes the full width of the card.
        [AvaloniaFact]
        public void Open_ARowOfTheTopLevel_EndsAtTheRightEdgeOfTheSearchField()
        {
            var setup = Show();

            OpenBeside(setup);

            var search = SearchOf(setup);
            Assert.All(setup.Panel.List.EntryVisuals, entry => Assert.Equal(search.Right, entry.TranslatePoint(new Point(entry.Bounds.Width, 0), setup.Window)!.Value.X, 0.5));
        }

        [AvaloniaFact]
        public void Open_AtATargetWhereAnEntryCannotBeAdded_ShowsTheEntryGreyed()
        {
            var setup = Show();

            OpenBeside(setup);

            var layer = setup.Panel.List.Groups!.SelectMany(group => group.Items).Single(item => item.Text == "Layer");
            Assert.False(layer.IsEnabled);
            Assert.Contains("disabled", setup.Panel.List.EntryOf(layer)!.Classes);
        }

        [AvaloniaFact]
        public void Open_AtAnyTarget_ShowsTheSameTopEntries()
        {
            var setup = Show();
            OpenBeside(setup);
            var atTheLayer = setup.Panel.List.VisibleTexts.ToList();

            OpenBeside(setup, node: setup.Scene.CompositionNode);

            Assert.Equal(atTheLayer, setup.Panel.List.VisibleTexts);
        }

        [AvaloniaFact]
        public void Open_BesideAnEntryWithATip_PutsTheCardTheTipAwayAndTheSearchFieldAndTheTipOnTheEntry()
        {
            var setup = Show();

            OpenBeside(setup);

            var box = BoxOf(setup);
            var search = SearchOf(setup);
            Assert.Equal(40 + 80 + PopupTip.Depth, box.X, 0.51);
            Assert.Equal(100 + 12, search.Center.Y, 0.51);
            Assert.Equal(PopupSide.Left, setup.Panel.Card.TipEdge);
            Assert.True(setup.Panel.Card.ShowsTip);
            Assert.Equal(112 - box.Y, setup.Panel.Card.TipOffset, 0.51);
        }

        [AvaloniaFact]
        public void Open_BesideAnEntryWithoutATip_ShowsNoTipAndTouchesTheCard()
        {
            var setup = Show();

            Open(setup, PopupPlace.BesideEntry, PopupAnchor.Entry(setup.Anchor, setup.Anchor), new PanelAddOptions(null));

            Assert.False(setup.Panel.Card.ShowsTip);
            Assert.Equal(40 + 80, BoxOf(setup).X, 0.51);
            Assert.Equal(112, SearchOf(setup).Center.Y, 0.51);
        }

        // Ctrl+Right opens the panel with a tip, then the + opens the same card without one.
        [AvaloniaFact]
        public void Open_UnderButtonAfterAnOpenWithATip_ShowsNoTip()
        {
            var setup = Show();
            OpenBeside(setup);

            Open(setup, PopupPlace.UnderButton, PopupAnchor.Button(setup.Anchor), new PanelAddOptions(null));

            Assert.True(setup.Panel.IsOpen);
            Assert.False(setup.Panel.Card.ShowsTip);
        }

        [AvaloniaFact]
        public void Open_BesideAnEntryWithATitle_KeepsTheSearchFieldOnTheEntry()
        {
            var setup = Show();

            OpenBeside(setup, "Add to Layer 02");

            Assert.True(TitleRowOf(setup).IsVisible);
            Assert.Equal("Add to Layer 02", setup.Panel.ShownTitle);
            Assert.Equal(112, SearchOf(setup).Center.Y, 0.51);
        }

        [AvaloniaFact]
        public void Open_WithoutATitle_HidesTheTitleLine()
        {
            var setup = Show();

            OpenBeside(setup, "Add to Layer 02");
            OpenBeside(setup);

            Assert.False(TitleRowOf(setup).IsVisible);
            Assert.Equal(112, SearchOf(setup).Center.Y, 0.51);
        }

        [AvaloniaFact]
        public void Open_UnderButtonWithATip_PutsTheCardTheTipAwayAndTheTipOnTheMiddleOfTheButton()
        {
            var setup = Show();

            Open(setup, PopupPlace.UnderButton, PopupAnchor.Button(setup.Anchor), new PanelAddOptions(null) { ShowsTip = true });

            var box = BoxOf(setup);
            Assert.Equal(100 + 24 + PopupTip.Depth, box.Y, 0.51);
            Assert.Equal(PopupSide.Top, setup.Panel.Card.TipEdge);
            Assert.Equal(80 - box.X, setup.Panel.Card.TipOffset, 0.51);
        }

        [AvaloniaFact]
        public void Open_BesideAnEntryNearTheRightEdgeOfTheScreen_OpensOnTheLeft()
        {
            var screenRight = PopupAnchoring.WorkingAreaOf(Show().Anchor).Right;
            var left = screenRight - 120;
            var setup = Show(left: left, width: screenRight);

            OpenBeside(setup);

            var box = BoxOf(setup);
            Assert.Equal(PopupSide.Left, setup.Panel.Anchoring!.Last!.Value.Side);
            Assert.Equal(PopupSide.Right, setup.Panel.Card.TipEdge);
            Assert.Equal(left - PopupTip.Depth, box.Right, 0.51);
        }

        [AvaloniaFact]
        public void Open_NoGroups_OpensNothing()
        {
            var setup = Show();

            setup.Panel.Open(PopupPlace.BesideEntry, PopupAnchor.Entry(setup.Anchor, setup.Anchor), Array.Empty<TreeAddGroup>(), new PanelAddOptions(null));
            Dispatcher.UIThread.RunJobs();

            Assert.False(setup.Panel.IsOpen);
        }

        [AvaloniaFact]
        public void Open_ForAnotherNode_ShowsTheGroupsOfThatNode()
        {
            var setup = Show();

            OpenBeside(setup);
            OpenBeside(setup, node: setup.Scene.CompositionNode);

            Assert.True(setup.Panel.List.Groups!.SelectMany(group => group.Items).Single(item => item.Text == "Layer").IsEnabled);
            Assert.True(setup.Panel.IsOpen);
        }

        [AvaloniaFact]
        public void Open_TheAddPanel_ShowsTheIconsInTheColorOfTheText()
        {
            var setup = Show();

            OpenBeside(setup);

            var texts = setup.Panel.List.VisibleTexts;
            var filterHeader = CMiX.Studio.Avalonia.Tree.Kinds.TreeCategories.Label(CMiX.Studio.Avalonia.Tree.Kinds.TreeCategory.Filter, 1);
            var header = setup.Panel.List.EntryVisuals.Where((visual, index) => visual.Classes.Contains("opens") && texts[index] == filterHeader).First();
            var row = (Panel)header.Content!;
            var icon = row.Children.OfType<CMiX.UI.Controls.Parts.AppIcon>().Single();
            var text = row.Children.OfType<TextBlock>().Single();

            Assert.Equal(CMiX.Studio.Avalonia.Tree.Kinds.TreeIcons.OfCategory(CMiX.Studio.Avalonia.Tree.Kinds.TreeCategory.Filter), icon.IconKey);
            Assert.Null(icon.CategoryBrush);
            Assert.Equal(((ISolidColorBrush)text.Foreground!).Color, ((ISolidColorBrush)icon.Foreground!).Color);
            Assert.All(setup.Panel.List.EntryVisuals.Where(visual => !visual.Classes.Contains("opens")), entry => Assert.Single(((Panel)entry.Content!).Children));
        }

        [AvaloniaFact]
        public void Open_TheAddPanel_ShowsAnIconOnEveryGroupRow()
        {
            var setup = Show();

            OpenBeside(setup);

            var groupRows = setup.Panel.List.EntryVisuals.Where(visual => visual.Classes.Contains("opens")).ToList();

            Assert.NotEmpty(groupRows);
            Assert.All(groupRows, row => Assert.Single(((Panel)row.Content!).Children.OfType<CMiX.UI.Controls.Parts.AppIcon>()));
        }

        [AvaloniaFact]
        public void Pick_AnEntry_ClosesThePanelThenAddsTheItem()
        {
            var setup = Show();
            OpenBeside(setup);
            var camera = PanelAddEntries.Reveal(setup.Window, setup.Panel, "Camera");

            setup.Window.Click(camera);
            Dispatcher.UIThread.RunJobs();

            Assert.False(setup.Panel.IsOpen);
            Assert.IsType<Camera>(Assert.Single(setup.Scene.Layer.CameraManager.ManagerData.Items));
        }

        private static Control? GroupEntryOf(Shown setup, string header) =>
            setup.Panel.List.EntryOf(setup.Panel.List.Groups!.Single(group => group.Header == header));

        private static void Click(Shown setup, Control entry)
        {
            setup.Window.Click(entry);
            Dispatcher.UIThread.RunJobs();
            setup.Window.UpdateLayout();
        }

        // The Filter row opens one row per category, in the order of the enum. A category row opens its filters beside it.
        [AvaloniaFact]
        public void Open_FromShiftA_TheFilterRowOpensTheCategories()
        {
            var setup = Show();
            OpenUnderCursor(setup);
            var list = setup.Panel.List;

            Click(setup, GroupEntryOf(setup, "Filter")!);

            Assert.True(list.Card.IsOpen);
            Assert.Equal(Enum.GetNames<FilterCategory>(), list.Card.Group!.Items.Select(item => item.Text));
            Assert.All(list.Card.EntryVisuals, row => Assert.Contains("opens", row.Classes));
            Assert.All(list.Card.EntryVisuals, row => Assert.Single(((Panel)row.Content!).Children.OfType<CMiX.UI.Controls.Parts.AppIcon>()));

            Click(setup, list.Card.EntryVisuals[0]);

            var colorFilters = AddableTypes.ForInterface(typeof(ITextureFilter))
                .Where(type => FilterCategoryAttribute.Of(type) == FilterCategory.Color)
                .Select(AddableTypes.LabelOf);
            Assert.True(list.Card.Next!.IsOpen);
            Assert.Equal("Color", list.Card.Next.Group!.Header);
            Assert.Equal(colorFilters, list.Card.Next.Group.Items.Select(item => item.Text));
            Assert.All(list.Card.Next.Group.Items, item => Assert.True(item.IsEnabled));
        }

        [AvaloniaFact]
        public void Pick_AFilterInItsCategory_ClosesThePanelThenAddsTheFilter()
        {
            var setup = Show();
            OpenBeside(setup);
            var blur = PanelAddEntries.Reveal(setup.Window, setup.Panel, AddableTypes.LabelOf(typeof(Blur)));

            setup.Window.Click(blur);
            Dispatcher.UIThread.RunJobs();

            Assert.False(setup.Panel.IsOpen);
            Assert.IsType<Blur>(Assert.Single(setup.Scene.Layer.TextureModifierManager.ManagerData.Items));
        }

        [AvaloniaFact]
        public void Open_UnderCursorAfterAPickOfAFilter_PutsTheFilterRowUnderThePointer()
        {
            var setup = Show(top: LowTop);

            var anchor = OpenUnderCursorAfterAPickOf(setup, AddableTypes.LabelOf(typeof(Blur)));

            Assert.Same(GroupEntryOf(setup, "Filter"), anchor);
            Assert.True(MenuAnchor.GetIsAnchor(anchor));
        }

        [AvaloniaFact]
        public void AnchorEntry_BeforeAndAfterAPick_IsTheSearchFieldThenTheEntryOfThePickedGroup()
        {
            var setup = Show();
            OpenUnderCursor(setup);
            var search = setup.Panel.List.GetVisualDescendants().OfType<Control>().First(control => control.Name == "PART_Search");

            Assert.Same(search, setup.Panel.AnchorEntry);
            Assert.True(MenuAnchor.GetIsAnchor(search));

            setup.Window.Click(PanelAddEntries.Reveal(setup.Window, setup.Panel, "Composition"));
            Dispatcher.UIThread.RunJobs();
            OpenUnderCursor(setup);

            var composable = GroupEntryOf(setup, "Composable");
            Assert.Same(composable, setup.Panel.AnchorEntry);
            Assert.True(MenuAnchor.GetIsAnchor(composable!));
            Assert.False(MenuAnchor.GetIsAnchor(search));
        }

        // The top of an anchor with room above it for the entries over the picked entry.
        private const double LowTop = 400;

        // Shift+A, a pick of an add, then Shift+A again: the entry of the add, or of its group, is the anchor entry.
        private static Control OpenUnderCursorAfterAPickOf(Shown setup, string text)
        {
            OpenUnderCursor(setup);
            setup.Window.Click(PanelAddEntries.Reveal(setup.Window, setup.Panel, text));
            Dispatcher.UIThread.RunJobs();
            OpenUnderCursor(setup);
            return setup.Panel.AnchorEntry!;
        }

        private static Control OpenUnderCursorAfterAPickOfCamera(Shown setup) => OpenUnderCursorAfterAPickOf(setup, "Camera");

        private static double MiddleYOf(Shown setup, Control entry) =>
            entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), setup.Window)!.Value.Y;

        [AvaloniaFact]
        public void Open_TheAddPanelAfterAPickOfAComposition_PutsTheComposableEntryUnderThePointer()
        {
            var setup = Show(top: LowTop);

            var anchor = OpenUnderCursorAfterAPickOf(setup, "Composition");

            Assert.Same(GroupEntryOf(setup, "Composable"), anchor);
            Assert.Equal(LowTop + 12, MiddleYOf(setup, anchor), 0.51);
        }

        [AvaloniaFact]
        public void Open_UnderCursorAfterAPickInASubmenu_PutsTheGroupEntryUnderThePointer()
        {
            var setup = Show(top: LowTop);

            var anchor = OpenUnderCursorAfterAPickOfCamera(setup);

            var content = GroupEntryOf(setup, "Content");
            Assert.Same(content, anchor);
            Assert.True(MenuAnchor.GetIsAnchor(anchor));
            Assert.Equal(LowTop + 12, MiddleYOf(setup, anchor), 0.51);
        }

        [AvaloniaFact]
        public void Scroll_TheListOfAPopupUnderCursor_KeepsTheCard()
        {
            var setup = Show(top: LowTop);
            // The top level has fewer entries than the list shows, so the list shows fewer to scroll.
            setup.Panel.List.VisibleEntries = 3;
            var anchor = OpenUnderCursorAfterAPickOfCamera(setup);
            var scroll = setup.Panel.List.GetVisualDescendants().OfType<ScrollViewer>().Single(viewer => viewer.Name == "PART_Scroll");
            var opened = BoxOf(setup);
            var anchorOpened = anchor.TranslatePoint(default, setup.Window)!.Value;

            TreeDragMouse.Render(setup.Window);
            setup.Window.MouseWheel(setup.Window.CenterOf(anchor), new Vector(0, -1));
            setup.Window.Settle();

            Assert.True(scroll.Offset.Y > 0, "The list scrolls.");
            Assert.True(anchor.TranslatePoint(default, setup.Window)!.Value.Y < anchorOpened.Y, "The entry moves up.");
            Assert.Equal(opened, BoxOf(setup));
        }

        [AvaloniaFact]
        public void Type_AFilterThatHidesTheAnchorEntry_KeepsTheCard()
        {
            var setup = Show(top: LowTop);
            OpenUnderCursorAfterAPickOfCamera(setup);
            var search = setup.Panel.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");
            var opened = BoxOf(setup).TopLeft;

            setup.Window.Click(search);
            setup.Window.KeyTextInput("i");
            Dispatcher.UIThread.RunJobs();
            setup.Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("i", search.Text);
            Assert.Contains("Light", setup.Panel.List.VisibleTexts);
            Assert.DoesNotContain("Camera", setup.Panel.List.VisibleTexts);
            Assert.Equal(opened, BoxOf(setup).TopLeft);
        }

        [AvaloniaFact]
        public void Type_AFilterThatMakesTheCardShorter_KeepsTheCard()
        {
            var setup = Show(top: LowTop);
            OpenUnderCursorAfterAPickOfCamera(setup);
            var search = setup.Panel.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");
            var opened = BoxOf(setup);

            setup.Window.Click(search);
            setup.Window.KeyTextInput("Light");
            Dispatcher.UIThread.RunJobs();
            setup.Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Light", search.Text);
            Assert.True(BoxOf(setup).Height < LowTop + 12 - opened.Top, "The card is shorter than the distance to the pointer.");
            Assert.Equal(opened.TopLeft, BoxOf(setup).TopLeft);
        }

        [AvaloniaFact]
        public void Press_EscapeInTheSearchField_ClosesThePanelAndAddsNothing()
        {
            var setup = Show();
            OpenBeside(setup);
            var search = setup.Panel.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");

            search.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
            Dispatcher.UIThread.RunJobs();

            Assert.False(setup.Panel.IsOpen);
            Assert.Empty(setup.Scene.Layer.CameraManager.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Close_ThePanel_RaisesClosed()
        {
            var setup = Show();
            var closed = 0;
            setup.Panel.Closed += (_, _) => closed++;
            OpenBeside(setup);

            setup.Panel.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, closed);
            Assert.False(setup.Panel.IsOpen);
        }
    }
}
