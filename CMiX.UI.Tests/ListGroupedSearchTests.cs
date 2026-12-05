using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The list of groups with a search field: the state of the groups, the search, the keys and the clicks.
    public class ListGroupedSearchTests
    {
        private static readonly string[] Content = { "Entity", "Fullscreen quad", "Text", "Camera", "Light" };

        private static readonly string[] Filters =
            { "Alpha", "Ascii", "Blend", "Blur", "Displace", "Dither", "Echo", "Edge", "Feedback", "HSCB", "Halftone", "Kaleidoscope" };

        private static readonly string[] Modifiers =
            { "Orbit", "Target", "Zoom", "Alpha", "Color", "Visibility", "Flip", "Grid", "Rotation", "Scale" };

        private static PickerGroup Group(string header, string[] names, string kind) =>
            new(header, names.Select(name => new PickerItem(name, name)).ToList(), kind);

        private static (Window Window, ListGroupedSearch List, List<PickerPickedEventArgs> Picks) Show() => Show(NewList());

        private static (Window Window, ListGroupedSearch List, List<PickerPickedEventArgs> Picks) ShowWithNoSearch()
        {
            var list = NewList();
            list.ShowsSearch = false;
            var shown = Show(list);
            Dispatcher.UIThread.RunJobs();
            return shown;
        }

        private static (Window Window, ListGroupedSearch List, List<PickerPickedEventArgs> Picks) Show(ListGroupedSearch list)
        {
            var picks = new List<PickerPickedEventArgs>();
            list.Picked += (_, e) => picks.Add(e);
            return (TestWindow.Show(list, 400, 600), list, picks);
        }

        private static ListGroupedSearch NewList() =>
            new()
            {
                Groups = new[] { Group("Content", Content, "content"), Group("Filter", Filters, "filter"), Group("Modifier", Modifiers, "modifier") },
                KindBrush = kind => kind switch
                {
                    "content" => Brushes.Red,
                    "filter" => Brushes.Green,
                    _ => null,
                },
                KindIconKey = _ => "Add",
                Width = 240,
            };

        private static TextBox Search(ListGroupedSearch list) =>
            list.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");

        private static void Type(ListGroupedSearch list, string text)
        {
            Search(list).Text = text;
            Dispatcher.UIThread.RunJobs();
        }

        private static void Press(ListGroupedSearch list, Key key, int times = 1) => KeyInput.Press(Search(list), key, times);

        private static void Click(Window window, Control control)
        {
            window.UpdateLayout();
            var point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        private static string[] Opening { get; } = { "Content", "Entity", "Fullscreen quad", "Text", "Camera", "Light", "Filter", "Modifier" };

        [AvaloniaFact]
        public void Show_TheGroups_OpensTheSmallGroupAndClosesTheLargeOnes()
        {
            var (_, list, _) = Show();

            Assert.Equal(Opening, list.VisibleTexts);
        }

        [AvaloniaFact]
        public void Type_ASearchAndClearIt_KeepsTheSameRowControls()
        {
            var (_, list, _) = Show();
            var before = list.RowVisuals.ToList();

            Type(list, "al");
            Type(list, string.Empty);

            Assert.Equal(Opening, list.VisibleTexts);
            Assert.Equal(before, list.RowVisuals);
        }

        [AvaloniaFact]
        public void Show_NotCollapsible_OpensEveryGroupAndTheHeadersAreOnlyNames()
        {
            var (window, list, picks) = Show();
            list.Collapsible = false;
            Dispatcher.UIThread.RunJobs();

            Assert.All(list.Groups!, group => Assert.True(list.IsOpen(group)));
            Assert.Empty(list.GetVisualDescendants().OfType<Chevron>());

            // A click on a header changes nothing and picks nothing, and the highlight skips the headers.
            Click(window, list.RowVisuals.First(row => row.Classes.Contains("header")));
            Assert.Empty(picks);
            Assert.All(list.Groups!, group => Assert.True(list.IsOpen(group)));
            Assert.DoesNotContain("header", list.RowVisuals[list.HighlightedIndex].Classes);
        }

        [AvaloniaFact]
        public void Show_AGroupWithAnEmptyHeader_ShowsNoHeaderRowAndEveryRow()
        {
            var list = NewList();
            list.Groups = new[] { Group(string.Empty, Filters, "filter") };
            var (window, _, picks) = Show(list);

            Assert.Equal(Filters, list.VisibleTexts);
            Assert.DoesNotContain(list.RowVisuals, row => row.Classes.Contains("header"));
            Assert.Equal(0, list.HighlightedIndex);

            Click(window, list.RowVisuals[1]);
            Assert.Equal("Ascii", Assert.Single(picks).Item.Text);
        }

        [AvaloniaFact]
        public void Show_TheGroups_MarksEachHeaderWithAChevronThatShowsItsState()
        {
            var (_, list, _) = Show();

            var headers = list.RowVisuals.Where(row => row.Classes.Contains("header")).ToList();
            var chevrons = headers.Select(header => ((Panel)header.Content!).Children.OfType<Chevron>().Single()).ToList();

            Assert.Equal(list.Groups!.Select(list.IsOpen), chevrons.Select(chevron => chevron.IsOpen));
            Assert.Contains(chevrons, chevron => chevron.IsOpen);
            Assert.Contains(chevrons, chevron => !chevron.IsOpen);
        }

        [AvaloniaFact]
        public void Show_TheGroups_HighlightsTheFirstRowNotTheFirstHeader()
        {
            var (_, list, _) = Show();

            Assert.Equal(1, list.HighlightedIndex);
            Assert.True(list.RowVisuals[1].Classes.Contains("highlighted"));
            Assert.False(list.RowVisuals[0].Classes.Contains("highlighted"));
        }

        // The field and its gap go together: the rows start at the top of the list, and the list has the focus.
        [AvaloniaFact]
        public void Show_WithNoSearch_HidesTheFieldAndPutsTheRowsAtTheTop()
        {
            var (window, list, _) = ShowWithNoSearch();
            var scroll = list.GetVisualDescendants().OfType<ScrollViewer>().First(scroller => scroller.Name == "PART_Scroll");

            Assert.False(list.FindControl<Control>("PART_Search")!.IsVisible);
            Assert.Equal(list.TranslatePoint(default, window)!.Value.Y, scroll.TranslatePoint(default, window)!.Value.Y, 0.01);
            Assert.Same(list, window.FocusManager!.GetFocusedElement());
        }

        [AvaloniaFact]
        public void TypeOnFocus_WithNoSearch_FiltersNothing()
        {
            var (_, list, _) = ShowWithNoSearch();

            KeyInput.TypeOnFocus(list, "c");

            Assert.Equal(string.Empty, list.SearchText);
            Assert.Equal(Opening, list.VisibleTexts);
        }

        [AvaloniaFact]
        public void PressOnFocus_DownAndEnterWithNoSearch_PicksTheSecondRow()
        {
            var (_, list, picks) = ShowWithNoSearch();

            KeyInput.PressOnFocus(list, Key.Down);
            KeyInput.PressOnFocus(list, Key.Enter);

            Assert.Equal("Fullscreen quad", Assert.Single(picks).Item.Text);
        }

        [AvaloniaFact]
        public void Show_TheRows_AreOneControlHeightHigh()
        {
            var (_, list, _) = Show();

            var height = Tokens.Get<double>("ControlHeightMD");
            Assert.All(list.RowVisuals, row => Assert.Equal(height, row.Bounds.Height));
        }

        [AvaloniaFact]
        public void Show_AHeaderWithAColoredKind_ShowsOneCategoryIconInThatColorAndTheRowsShowOnlyText()
        {
            var (_, list, _) = Show();

            var header = (Panel)list.RowVisuals[0].Content!;
            var icon = header.Children.OfType<AppIcon>().Single();

            Assert.Equal(1, header.Children.IndexOf(icon));
            Assert.Equal(Colors.Red, ((ISolidColorBrush)icon.Foreground!).Color);
            Assert.Single(((Panel)list.RowVisuals[1].Content!).Children);
        }

        [AvaloniaFact]
        public void Show_AHeaderWithoutAColor_ShowsNoIcon()
        {
            var (_, list, _) = Show();

            var modifier = list.RowVisuals.First(row => row.Classes.Contains("header") && ((Panel)row.Content!).Children.OfType<TextBlock>().Single().Text == "Modifier");

            Assert.Empty(((Panel)modifier.Content!).Children.OfType<AppIcon>());
        }

        [AvaloniaFact]
        public void Show_ADimmedHeader_ShowsItsIconInIconMutedBrush()
        {
            var list = new ListGroupedSearch
            {
                Groups = new[] { new PickerGroup("Nothing", new[] { new PickerItem("Never", IsEnabled: false) }, "content") },
                KindBrush = _ => Brushes.Red,
                KindIconKey = _ => "Add",
                Width = 240,
            };
            TestWindow.Show(list, 400, 600);

            var icon = ((Panel)list.RowVisuals[0].Content!).Children.OfType<AppIcon>().Single();

            Assert.Contains("dimmed", list.RowVisuals[0].Classes);
            Assert.Equal(Tokens.Color("IconMutedBrush"), ((ISolidColorBrush)icon.Foreground!).Color);
        }

        [AvaloniaFact]
        public void Show_ARowWithoutAColor_ShowsOnlyItsText()
        {
            var list = new ListGroupedSearch
            {
                Groups = new[] { new PickerGroup("Group", new[] { new PickerItem("No color") }) },
                Width = 240,
            };
            TestWindow.Show(list, 400, 600);

            Assert.All(list.RowVisuals.Skip(1), row => Assert.Single(((Panel)row.Content!).Children));
            Assert.Equal(new[] { "Group", "No color" }, list.VisibleTexts);
        }

        [AvaloniaFact]
        public void Show_AGroupHeader_HasNoCount()
        {
            var (_, list, _) = Show();

            Assert.Equal(new[] { "Content", "Filter", "Modifier" }, list.VisibleTexts.Where((_, index) => list.RowVisuals[index].Classes.Contains("header")));
        }


        private static ListGroupedSearch ShowWithDisabledRows(out List<PickerPickedEventArgs> picks)
        {
            var picked = new List<PickerPickedEventArgs>();
            var list = new ListGroupedSearch
            {
                Groups = new[]
                {
                    new PickerGroup("Open", new[] { new PickerItem("First"), new PickerItem("Off", IsEnabled: false), new PickerItem("Last") }),
                    new PickerGroup("Nothing", new[] { new PickerItem("Never", IsEnabled: false) }),
                },
                Width = 240,
            };
            list.Picked += (_, e) => picked.Add(e);
            TestWindow.Show(list, 400, 600);
            picks = picked;
            return list;
        }

        [AvaloniaFact]
        public void Show_ARowThatIsNotEnabled_IsGreyed()
        {
            var list = ShowWithDisabledRows(out _);

            var off = list.RowVisuals[2];

            Assert.Contains("disabled", off.Classes);
            Assert.Equal(Tokens.Get<double>("OpacityDisabled"), off.Opacity);
            Assert.DoesNotContain("disabled", list.RowVisuals[1].Classes);
        }

        [AvaloniaFact]
        public void Show_AGroupWithNoEnabledRow_StartsClosedWithAGreyedHeader()
        {
            var list = ShowWithDisabledRows(out _);

            Assert.Equal(new[] { "Open", "First", "Off", "Last", "Nothing" }, list.VisibleTexts);
            Assert.Contains("dimmed", list.RowVisuals[4].Classes);
            Assert.Equal(0.5, list.RowVisuals[4].Opacity);
        }

        [AvaloniaFact]
        public void Press_DownAndUp_SkipARowThatIsNotEnabled()
        {
            var list = ShowWithDisabledRows(out _);
            Assert.Equal(1, list.HighlightedIndex);

            Press(list, Key.Down);
            Assert.Equal(3, list.HighlightedIndex);

            Press(list, Key.Up);
            Assert.Equal(1, list.HighlightedIndex);
        }

        [AvaloniaFact]
        public void Click_ARowThatIsNotEnabled_PicksNothingAndMovesNoHighlight()
        {
            var list = ShowWithDisabledRows(out var picks);
            var window = (Window)list.GetVisualRoot()!;

            Click(window, list.RowVisuals[2]);

            Assert.Empty(picks);
            Assert.Equal(1, list.HighlightedIndex);
        }

        [AvaloniaFact]
        public void Type_TextOfARowThatIsNotEnabled_ShowsItGreyedAndPicksNothing()
        {
            var list = ShowWithDisabledRows(out var picks);

            Type(list, "off");
            Press(list, Key.Enter);

            Assert.Equal(new[] { "Open", "Off" }, list.VisibleTexts);
            Assert.Contains("disabled", list.RowVisuals[1].Classes);
            Assert.Empty(picks);
        }

        [AvaloniaFact]
        public void Show_TheRows_HaveAnOverlayScrollBar()
        {
            var (_, list, _) = Show();

            var scroll = list.GetVisualDescendants().OfType<ScrollViewer>().Single(viewer => viewer.Name == "PART_Scroll");

            Assert.Equal(ScrollBarVisibility.Auto, scroll.VerticalScrollBarVisibility);
            Assert.Equal(ScrollBarVisibility.Disabled, scroll.HorizontalScrollBarVisibility);
            Assert.Same(Tokens.Theme("ScrollViewerOverlayVertical"), scroll.Theme);
            Assert.Same(Tokens.Theme("ScrollViewerOverlay"), scroll.Theme.BasedOn);
        }

        [AvaloniaFact]
        public void Click_AClosedHeader_OpensItsGroup()
        {
            var (window, list, _) = Show();

            Click(window, list.RowVisuals[6]);

            Assert.Equal(Opening.Take(7).Concat(Filters).Append("Modifier"), list.VisibleTexts);
        }

        [AvaloniaFact]
        public void Click_AnOpenHeader_ClosesItsGroup()
        {
            var (window, list, _) = Show();

            Click(window, list.RowVisuals[0]);

            Assert.Equal(new[] { "Content", "Filter", "Modifier" }, list.VisibleTexts);
        }

        [AvaloniaFact]
        public void Click_ARow_RaisesPickedWithTheRowAndItsGroup()
        {
            var (window, list, picks) = Show();

            Click(window, list.RowVisuals[3]);

            var pick = Assert.Single(picks);
            Assert.Equal("Text", pick.Item.Text);
            Assert.Equal("Content", pick.Group.Header);
        }

        [AvaloniaFact]
        public void Type_Text_ShowsTheMatchingRowsOfEveryGroupAndOpensThem()
        {
            var (_, list, _) = Show();

            Type(list, "bl");

            Assert.Equal(new[] { "Filter", "Blend", "Blur" }, list.VisibleTexts);
        }

        [AvaloniaFact]
        public void Type_Text_MatchesInAnyCaseAndInEveryGroup()
        {
            var (_, list, _) = Show();

            Type(list, "AL");

            Assert.Equal(new[] { "Filter", "Alpha", "Halftone", "Kaleidoscope", "Modifier", "Alpha", "Scale" }, list.VisibleTexts);
        }

        [AvaloniaFact]
        public void Type_ThenClear_GoesBackToTheFirstState()
        {
            var (_, list, _) = Show();

            Type(list, "bl");
            Type(list, "");

            Assert.Equal(Opening, list.VisibleTexts);
        }

        [AvaloniaFact]
        public void Type_TextWithNoMatch_ShowsTheNoMatchLine()
        {
            var (_, list, _) = Show();

            Type(list, "zzz");

            var line = list.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "PART_NoMatch");
            Assert.Empty(list.VisibleTexts);
            Assert.True(line.IsVisible);
        }

        [AvaloniaFact]
        public void Press_DownAndUp_MoveTheHighlightOverHeadersAndRows()
        {
            var (_, list, _) = Show();

            Press(list, Key.Down);
            Assert.Equal(2, list.HighlightedIndex);

            Press(list, Key.Up, 2);
            Assert.Equal(0, list.HighlightedIndex);

            Press(list, Key.Up);
            Assert.Equal(0, list.HighlightedIndex);

            Press(list, Key.Down, 50);
            Assert.Equal(list.VisibleTexts.Count - 1, list.HighlightedIndex);
        }

        [AvaloniaFact]
        public void Press_HomeAndEndInTheSearchField_MoveTheCaretAndNotTheHighlight()
        {
            var (_, list, _) = Show();
            Type(list, "a");
            Press(list, Key.Down);
            var before = list.HighlightedIndex;

            Press(list, Key.Home);
            Assert.Equal(before, list.HighlightedIndex);
            Assert.Equal(0, Search(list).CaretIndex);

            Press(list, Key.End);
            Assert.Equal(before, list.HighlightedIndex);
            Assert.Equal(1, Search(list).CaretIndex);
        }

        [AvaloniaFact]
        public void Press_EnterOnARow_RaisesPicked()
        {
            var (_, list, picks) = Show();

            Press(list, Key.Down);
            Press(list, Key.Enter);

            Assert.Equal("Fullscreen quad", Assert.Single(picks).Item.Text);
        }

        [AvaloniaFact]
        public void Press_EnterOnAHeader_OpensTheGroupAndKeepsTheHighlightOnIt()
        {
            var (_, list, picks) = Show();

            Press(list, Key.Down, 5);
            Assert.Equal("Filter", list.VisibleTexts[list.HighlightedIndex]);
            Press(list, Key.Enter);

            Assert.Empty(picks);
            Assert.Contains("Alpha", list.VisibleTexts);
            Assert.Equal("Filter", list.VisibleTexts[list.HighlightedIndex]);
        }

        [AvaloniaFact]
        public void Press_RightAndLeftOnAHeader_OpenAndCloseTheGroup()
        {
            var (_, list, _) = Show();

            Press(list, Key.Down, 5);
            Press(list, Key.Right);
            Assert.Contains("Alpha", list.VisibleTexts);

            Press(list, Key.Left);
            Assert.DoesNotContain("Alpha", list.VisibleTexts);
        }

        [AvaloniaFact]
        public void Press_EnterWhileSearching_PicksTheFirstMatch()
        {
            var (_, list, picks) = Show();

            Type(list, "bl");
            Press(list, Key.Enter);

            Assert.Equal("Blend", Assert.Single(picks).Item.Text);
        }

        [AvaloniaFact]
        public void Press_Escape_ClearsTheTextThenRaisesCancelled()
        {
            var (_, list, _) = Show();
            var cancelled = 0;
            list.Cancelled += (_, _) => cancelled++;

            Type(list, "bl");
            Press(list, Key.Escape);
            Assert.Equal(string.Empty, Search(list).Text);
            Assert.Equal(0, cancelled);

            Press(list, Key.Escape);
            Assert.Equal(1, cancelled);
        }

        [AvaloniaFact]
        public void Move_ThePointerOverARow_MovesTheHighlightToIt()
        {
            var (window, list, _) = Show();
            window.UpdateLayout();

            var row = list.RowVisuals[4];
            window.MouseMove(row.TranslatePoint(new Point(10, 10), window)!.Value);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(4, list.HighlightedIndex);
        }

        // As in the add menu of Blender: a press on a header or a row keeps the focus in the search field, so the typing goes on.
        [AvaloniaFact]
        public void Press_OnAHeaderAndARowWhileSearching_KeepsTheFocusInTheSearchField()
        {
            var (window, list, _) = Show();
            var search = Search(list);
            search.Focus();
            Dispatcher.UIThread.RunJobs();

            KeyInput.TypeOnFocus(search, "b");
            window.UpdateLayout();
            PointerInput.Press(window, list.RowVisuals[0], MouseButton.Left);
            PointerInput.Press(window, list.RowVisuals[1], MouseButton.Left);
            KeyInput.TypeOnFocus(search, "l");

            Assert.True(search.IsKeyboardFocusWithin);
            Assert.Equal("bl", search.Text);
        }

        [AvaloniaFact]
        public void CollapseFrom_Changed_ChangesWhichGroupsStartClosed()
        {
            var (_, list, _) = Show();

            list.CollapseFrom = 4;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { "Content", "Filter", "Modifier" }, list.VisibleTexts);
        }

        // As the Add Modifier menu of Blender: a group is one row, and its items open in a card beside the row.
        private static (Window Window, ListGroupedSearch List, List<PickerPickedEventArgs> Picks) ShowBeside()
        {
            var list = NewList();
            list.Collapsible = false;
            list.GroupsOpenBeside = true;
            return Show(list);
        }

        private static ContentControl GroupRow(ListGroupedSearch list, string header) =>
            list.RowVisuals[list.VisibleTexts.ToList().IndexOf(header)];

        private static string[] CardTexts(ListGroupedSearch list) =>
            list.Card.RowVisuals.Select(row => row.GetVisualDescendants().OfType<TextBlock>().Single().Text!).ToArray();

        private static Rect RectIn(Window window, Control control) =>
            new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);

        // The headless dispatcher runs a due timer and places an open popup at a settle.
        private static void Settle(Window window)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(60);
            window.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }

        // The await lets the dispatcher run its timers. Under load the timer fires late, so the test waits again until the card opens.
        private static async Task WaitUntilTheCardOpens(Window window, ListGroupedSearch list)
        {
            var waited = System.Diagnostics.Stopwatch.StartNew();
            while (!list.Card.IsOpen && waited.Elapsed < TimeSpan.FromSeconds(5))
            {
                await Task.Delay(20);
                Settle(window);
            }
        }

        [AvaloniaFact]
        public void Show_GroupsOpenBeside_ShowsOneRowWithAnArrowPerGroupAndNoItemRows()
        {
            var (_, list, _) = ShowBeside();

            Assert.Equal(new[] { "Content", "Filter", "Modifier" }, list.VisibleTexts);
            Assert.All(list.RowVisuals, row =>
            {
                Assert.Contains("opens", row.Classes);
                var arrow = Assert.Single(row.GetVisualDescendants().OfType<Chevron>());
                Assert.False(arrow.IsOpen);
            });
            Assert.False(list.Card.IsOpen);
        }

        [AvaloniaFact]
        public void Show_GroupsOpenBesideAndAGroupWithNoHeader_ShowsThatGroupInOneLevel()
        {
            var list = NewList();
            list.Collapsible = false;
            list.GroupsOpenBeside = true;
            list.Groups = new[] { Group(string.Empty, Content, "content"), Group("Filter", Filters, "filter") };
            Show(list);

            Assert.Equal(Content.Append("Filter"), list.VisibleTexts);
        }

        [AvaloniaFact]
        public void Press_AGroupRow_OpensTheCardBesideTheListWithItsFirstRowAtTheRow()
        {
            var (window, list, _) = ShowBeside();
            window.UpdateLayout();
            var row = GroupRow(list, "Filter");

            PointerInput.Press(window, row, MouseButton.Left);
            Settle(window);

            Assert.True(list.Card.IsOpen);
            Assert.Equal("Filter", list.Card.Group!.Header);
            Assert.Equal(Filters, CardTexts(list));
            Assert.Equal(new[] { "Content", "Filter", "Modifier" }, list.VisibleTexts);

            var first = list.Card.RowVisuals[0];
            var surface = PopupAnchoring.CardAround(first);
            Assert.NotNull(surface);
            Assert.Equal(RectIn(window, list).Right, RectIn(window, surface!).X, 0.51);
            Assert.Equal(RectIn(window, row).Y, RectIn(window, first).Y, 0.51);
        }

        // The window has room for the card beside the dropdown.
        private static (Window Window, ToggleButtonPopup Toggle) ShowInADropdown(ListGroupedSearch list)
        {
            var toggle = new ToggleButtonPopup
            {
                Content = "Add",
                PopupContent = list,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            };
            var window = TestWindow.Show(toggle, 900, 800);
            toggle.IsChecked = true;
            Settle(window);
            PointerInput.Press(window, GroupRow(list, "Filter"), MouseButton.Left);
            Settle(window);
            return (window, toggle);
        }

        // The card is taller than the dropdown. The pointer on its last row is far from the dropdown, and the dropdown stays open.
        [AvaloniaFact]
        public void Move_ThePointerToTheLastRowOfTheCard_KeepsTheDropdownAndTheCardOpen()
        {
            var list = NewList();
            list.Collapsible = false;
            list.GroupsOpenBeside = true;
            var (window, toggle) = ShowInADropdown(list);
            Assert.True(list.Card.IsOpen);

            var last = list.Card.RowVisuals[^1];
            window.MouseMove(last.TranslatePoint(new Point(10, 10), window)!.Value);
            Settle(window);

            Assert.True(list.Card.IsOpen);
            Assert.True(toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Click_ARowOfTheCardInADropdown_PicksItAndClosesTheDropdown()
        {
            var list = NewList();
            list.Collapsible = false;
            list.GroupsOpenBeside = true;
            var picks = new List<PickerPickedEventArgs>();
            list.Picked += (_, e) => picks.Add(e);
            var (window, toggle) = ShowInADropdown(list);
            Assert.True(list.Card.IsOpen);

            PointerInput.Click(window, list.Card.RowVisuals[Array.IndexOf(Filters, "Blur")], MouseButton.Left);
            Settle(window);

            Assert.Equal("Blur", Assert.Single(picks).Item.Text);
            Assert.False(list.Card.IsOpen);
            Assert.False(toggle.IsChecked);
        }

        [AvaloniaFact]
        public async Task Hover_AGroupRow_OpensItsCardAfterTheDelay()
        {
            var (window, list, _) = ShowBeside();
            window.UpdateLayout();
            var row = GroupRow(list, "Modifier");

            window.MouseMove(row.TranslatePoint(new Point(10, 10), window)!.Value);
            Dispatcher.UIThread.RunJobs();
            Assert.False(list.Card.IsOpen);

            await WaitUntilTheCardOpens(window, list);

            Assert.True(list.Card.IsOpen);
            Assert.Equal(Modifiers, CardTexts(list));
        }

        [AvaloniaFact]
        public void Click_ARowOfTheCard_RaisesPickedWithItsGroupAndItemAndThePopupPick()
        {
            var (window, list, picks) = ShowBeside();
            window.UpdateLayout();
            var popupPicks = 0;
            list.AddHandler(PopupClose.PickedEvent, (_, _) => popupPicks++);
            PointerInput.Press(window, GroupRow(list, "Filter"), MouseButton.Left);
            Settle(window);

            PointerInput.Click(window, list.Card.RowVisuals[Array.IndexOf(Filters, "Blur")], MouseButton.Left);

            var pick = Assert.Single(picks);
            Assert.Equal("Filter", pick.Group.Header);
            Assert.Equal("Blur", pick.Item.Text);
            Assert.Equal(1, popupPicks);
            Assert.False(list.Card.IsOpen);
        }

        [AvaloniaFact]
        public void Type_TextWithGroupsOpenBeside_ShowsTheMatchesInOneLevelAndHidesTheGroupRows()
        {
            var (_, list, _) = ShowBeside();

            Type(list, "bl");
            Assert.Equal(new[] { "Blend", "Blur" }, list.VisibleTexts);
            Assert.DoesNotContain(list.RowVisuals, row => row.Classes.Contains("opens"));

            Type(list, string.Empty);
            Assert.Equal(new[] { "Content", "Filter", "Modifier" }, list.VisibleTexts);
        }

        [AvaloniaFact]
        public void Press_RightAndLeftOnAGroupRow_OpenAndCloseTheCard()
        {
            var (_, list, _) = ShowBeside();
            Assert.Equal(0, list.HighlightedIndex);

            Press(list, Key.Right);
            Assert.True(list.Card.IsOpen);
            Assert.Equal("Content", list.Card.Group!.Header);
            Assert.Equal(0, list.Card.HighlightedIndex);

            Press(list, Key.Left);
            Assert.False(list.Card.IsOpen);
            Assert.Equal(0, list.HighlightedIndex);
        }

        [AvaloniaFact]
        public void Press_DownAndEnterInTheCard_PicksTheSecondRowOfTheGroup()
        {
            var (_, list, picks) = ShowBeside();

            Press(list, Key.Down);
            Press(list, Key.Right);
            Press(list, Key.Down);
            Press(list, Key.Enter);

            var pick = Assert.Single(picks);
            Assert.Equal("Filter", pick.Group.Header);
            Assert.Equal("Ascii", pick.Item.Text);
        }

        [AvaloniaFact]
        public void Press_EscapeInTheCardThenRightOnTheNextGroupRow_ClosesTheCardAndOpensTheNextOne()
        {
            var (_, list, _) = ShowBeside();
            var cancelled = 0;
            list.Cancelled += (_, _) => cancelled++;

            Press(list, Key.Right);
            Press(list, Key.Escape);
            Assert.False(list.Card.IsOpen);
            Assert.Equal(0, cancelled);

            Press(list, Key.Down);
            Press(list, Key.Right);

            Assert.True(list.Card.IsOpen);
            Assert.Equal("Filter", list.Card.Group!.Header);
        }
    }
}
