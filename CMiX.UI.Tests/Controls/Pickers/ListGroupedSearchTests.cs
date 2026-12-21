using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Pickers;

using Parts = CMiX.UI.Tests.Support.Parts;

// The list of groups with a search field: the state of the groups, the search, the keys and the clicks.
public class ListGroupedSearchTests
{
    private static readonly string[] Content = ["Entity", "Fullscreen quad", "Text", "Camera", "Light"];

    private static readonly string[] Filters =
        ["Alpha", "Ascii", "Blend", "Blur", "Displace", "Dither", "Echo", "Edge", "Feedback", "HSCB", "Halftone", "Kaleidoscope"];

    private static readonly string[] Modifiers =
        ["Orbit", "Target", "Zoom", "Alpha", "Color", "Visibility", "Flip", "Grid", "Rotation", "Scale"];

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
            Groups = [Group("Content", Content, "content"), Group("Filter", Filters, "filter"), Group("Modifier", Modifiers, "modifier")],
            KindIconKey = kind => kind switch
            {
                "content" => "Add",
                "filter" => "Add",
                _ => null,
            },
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

    private static string[] Opening { get; } = ["Content", "Entity", "Fullscreen quad", "Text", "Camera", "Light", "Filter", "Modifier"];

    [AvaloniaFact]
    public void Show_TheGroups_OpensTheSmallGroupAndClosesTheLargeOnes()
    {
        var (_, list, _) = Show();

        Assert.Equal(Opening, list.VisibleTexts);
    }

    [AvaloniaFact]
    public void Type_ASearchAndClearIt_KeepsTheSameEntryControls()
    {
        var (_, list, _) = Show();
        var before = list.EntryVisuals.ToList();

        Type(list, "al");
        Type(list, string.Empty);

        Assert.Equal(Opening, list.VisibleTexts);
        Assert.Equal(before, list.EntryVisuals);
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
        Click(window, list.EntryVisuals.First(entry => entry.Classes.Contains("header")));
        Assert.Empty(picks);
        Assert.All(list.Groups!, group => Assert.True(list.IsOpen(group)));
        Assert.DoesNotContain("header", list.EntryVisuals[list.HighlightedIndex].Classes);
    }

    [AvaloniaFact]
    public void Show_AGroupWithAnEmptyHeader_ShowsNoHeaderEntryAndEveryEntry()
    {
        var list = NewList();
        list.Groups = [Group(string.Empty, Filters, "filter")];
        var (window, _, picks) = Show(list);

        Assert.Equal(Filters, list.VisibleTexts);
        Assert.DoesNotContain(list.EntryVisuals, entry => entry.Classes.Contains("header"));
        Assert.Equal(0, list.HighlightedIndex);

        Click(window, list.EntryVisuals[1]);
        Assert.Equal("Ascii", Assert.Single(picks).Item.Text);
    }

    [AvaloniaFact]
    public void Show_TheGroups_MarksEachHeaderWithAChevronThatShowsItsState()
    {
        var (_, list, _) = Show();

        var headers = list.EntryVisuals.Where(entry => entry.Classes.Contains("header")).ToList();
        var chevrons = headers.Select(header => ((Panel)header.Content!).Children.OfType<Chevron>().Single()).ToList();

        Assert.Equal(list.Groups!.Select(list.IsOpen), chevrons.Select(chevron => chevron.IsOpen));
        Assert.Contains(chevrons, chevron => chevron.IsOpen);
        Assert.Contains(chevrons, chevron => !chevron.IsOpen);
    }

    [AvaloniaFact]
    public void Show_TheGroups_HighlightsTheFirstEntryNotTheFirstHeader()
    {
        var (_, list, _) = Show();

        Assert.Equal(1, list.HighlightedIndex);
        Assert.True(list.EntryVisuals[1].Classes.Contains("highlighted"));
        Assert.False(list.EntryVisuals[0].Classes.Contains("highlighted"));
    }

    // The field and its gap go together: the entries start at the top of the list, and the list has the focus.
    [AvaloniaFact]
    public void Show_WithNoSearch_HidesTheFieldAndPutsTheEntriesAtTheTop()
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
    public void PressOnFocus_DownAndEnterWithNoSearch_PicksTheSecondEntry()
    {
        var (_, list, picks) = ShowWithNoSearch();

        KeyInput.PressOnFocus(list, Key.Down);
        KeyInput.PressOnFocus(list, Key.Enter);

        Assert.Equal("Fullscreen quad", Assert.Single(picks).Item.Text);
    }

    [AvaloniaFact]
    public void Show_TheEntries_AreOneControlHeightHigh()
    {
        var (_, list, _) = Show();

        var height = Tokens.Get<double>("ControlHeightMD");
        Assert.All(list.EntryVisuals, entry => Assert.Equal(height, entry.Bounds.Height));
    }

    private static ListGroupedSearch ShowFlat(params PickerGroup[] groups)
    {
        var list = new ListGroupedSearch { Groups = groups, Collapsible = false, KindIconKey = _ => "Add", Width = 240 };
        TestWindow.Show(list, 400, 600);
        list.UpdateLayout();
        return list;
    }

    private static ContentControl EntryWithText(ListGroupedSearch list, string text) =>
        list.EntryVisuals.Single(entry => ((Panel)entry.Content!).Children.OfType<TextBlock>().Any(block => block.Text == text));

    // The left of the box of a part, from the left of the content of its entry.
    private static double StartOf(Control part, ContentControl entry)
    {
        var panel = (Panel)entry.Content!;
        return part.TranslatePoint(default, panel)!.Value.X + panel.Margin.Left;
    }

    private static TextBlock TextOf(ContentControl entry, string text) =>
        ((Panel)entry.Content!).Children.OfType<TextBlock>().Single(block => block.Text == text);

    private static double TextStartOf(ListGroupedSearch list, string text)
    {
        var entry = EntryWithText(list, text);
        return StartOf(TextOf(entry, text), entry);
    }

    private static double EntryTextStart => Tokens.Get<double>("IconSize") + Tokens.Get<double>("SpacingIcon");

    [AvaloniaFact]
    public void Show_KindIcons_PutsTheIconOnTheEntryAndNotOnTheHeader()
    {
        var list = ShowFlat(Group("Content", ["Entity", "Camera"], "content"));

        var header = EntryWithText(list, "Content");
        var entry = EntryWithText(list, "Entity");
        var icon = ((Panel)entry.Content!).Children.OfType<AppIcon>().Single();
        var text = TextOf(entry, "Entity");

        Assert.Empty(((Panel)header.Content!).Children.OfType<AppIcon>());
        Assert.Equal(Tokens.Color("TextQuietBrush"), ((ISolidColorBrush)TextOf(header, "Content").Foreground!).Color);
        Assert.Equal(0, TextStartOf(list, "Content"), 0.01);
        Assert.Equal(0, StartOf(icon, entry), 0.01);
        Assert.Equal(EntryTextStart, TextStartOf(list, "Entity"), 0.01);
        Assert.Null(icon.CategoryBrush);
        Assert.Equal(((ISolidColorBrush)text.Foreground!).Color, ((ISolidColorBrush)icon.Foreground!).Color);
    }

    [AvaloniaFact]
    public void Show_ASubHeader_StartsItsTextSpacingMDIn()
    {
        var list = ShowFlat(new PickerGroup("Filter", [], "filter"), Group("Color", ["Dither", "HSCB"], "filter") with { IsSub = true });

        Assert.Equal(Tokens.Get<double>("SpacingMD"), TextStartOf(list, "Color"), 0.01);
        Assert.Equal(0, TextStartOf(list, "Filter"), 0.01);
    }

    [AvaloniaFact]
    public void Show_AnEntryUnderASubHeader_StartsItsTextWhereAnEntryUnderATopHeaderStarts()
    {
        var list = ShowFlat(
            Group("Content", ["Entity"], "content"),
            new PickerGroup("Filter", [], "filter"),
            Group("Color", ["Dither"], "filter") with { IsSub = true });

        Assert.Equal(EntryTextStart, TextStartOf(list, "Entity"), 0.01);
        Assert.Equal(TextStartOf(list, "Entity"), TextStartOf(list, "Dither"), 0.01);
    }

    [AvaloniaFact]
    public void Show_AGroupWithNoItem_IsNotDimmed()
    {
        var list = ShowFlat(new PickerGroup("Filter", [], "filter"), Group("Color", ["Dither"], "filter") with { IsSub = true });

        var title = EntryWithText(list, "Filter");

        Assert.DoesNotContain("dimmed", title.Classes);
        Assert.Equal(1, title.Opacity);
    }

    [AvaloniaFact]
    public void Show_AGroupWithOnlyDisabledItems_IsDimmed()
    {
        var list = ShowFlat(new PickerGroup("Nothing", [new PickerItem("Never", IsEnabled: false)], "content"));

        var header = EntryWithText(list, "Nothing");

        Assert.Contains("dimmed", header.Classes);
        Assert.Equal(0.5, header.Opacity);
    }

    [AvaloniaFact]
    public void Show_AHeaderWithoutAnIconKey_ShowsNoIcon()
    {
        var (_, list, _) = Show();

        var modifier = list.EntryVisuals.First(entry => entry.Classes.Contains("header") && ((Panel)entry.Content!).Children.OfType<TextBlock>().Single().Text == "Modifier");

        Assert.Empty(((Panel)modifier.Content!).Children.OfType<AppIcon>());
    }

    [AvaloniaFact]
    public void Show_AnEntryWithoutAColor_ShowsOnlyItsText()
    {
        var list = new ListGroupedSearch
        {
            Groups = [new PickerGroup("Group", [new PickerItem("No color")])],
            Width = 240,
        };
        TestWindow.Show(list, 400, 600);

        Assert.All(list.EntryVisuals.Skip(1), entry => Assert.Single(((Panel)entry.Content!).Children));
        Assert.Equal(["Group", "No color"], list.VisibleTexts);
    }

    [AvaloniaFact]
    public void Show_AGroupHeader_HasNoCount()
    {
        var (_, list, _) = Show();

        Assert.Equal(["Content", "Filter", "Modifier"], list.VisibleTexts.Where((_, index) => list.EntryVisuals[index].Classes.Contains("header")));
    }

    private static ListGroupedSearch ShowOneItem(PickerItem item)
    {
        var list = new ListGroupedSearch { Groups = [new PickerGroup("Group", [item])], Width = 240 };
        TestWindow.Show(list, 400, 600);
        list.UpdateLayout();
        return list;
    }

    private static Rect BoxIn(Control control, Visual parent) => new(control.TranslatePoint(default, parent)!.Value, control.Bounds.Size);

    [AvaloniaFact]
    public void Show_AnItemWithATypeLabel_EndsTheLabelAtTheRightEdgeOfTheEntry()
    {
        var list = ShowOneItem(new PickerItem("Blur", "Blur") { TypeLabel = "Filter" });

        var panel = (Panel)list.EntryVisuals[1].Content!;
        var label = panel.Children.OfType<TextBlock>().Single(text => text.Text == "Filter");

        Assert.Equal(panel.Bounds.Width, BoxIn(label, panel).Right, 0.01);
        Assert.Equal(Tokens.Color("TextMutedBrush"), ((ISolidColorBrush)label.Foreground!).Color);
    }

    [AvaloniaFact]
    public void Show_AnItemWithoutATypeLabel_ShowsNoLabel()
    {
        var list = ShowOneItem(new PickerItem("Blur", "Blur"));

        Assert.Single(((Panel)list.EntryVisuals[1].Content!).Children);
    }

    [AvaloniaFact]
    public void Show_ALongNameAndATypeLabel_EndsTheNameBeforeTheLabel()
    {
        var list = ShowOneItem(new PickerItem("Render Sequence Entity Render Sequence Entity", "Long") { TypeLabel = "Modifier" });

        var panel = (Panel)list.EntryVisuals[1].Content!;
        var label = panel.Children.OfType<TextBlock>().Single(text => text.Text == "Modifier");
        var name = panel.Children.OfType<TextBlock>().Single(text => text != label);

        Assert.True(BoxIn(name, panel).Right <= BoxIn(label, panel).Left);
        Assert.Contains(name.TextLayout.TextLines, line => line.HasCollapsed);
    }


    private static ListGroupedSearch ShowWithDisabledEntries(out List<PickerPickedEventArgs> picks)
    {
        var picked = new List<PickerPickedEventArgs>();
        var list = new ListGroupedSearch
        {
            Groups =
            [
                new PickerGroup("Open", [new PickerItem("First"), new PickerItem("Off", IsEnabled: false), new PickerItem("Last")]),
                new PickerGroup("Nothing", [new PickerItem("Never", IsEnabled: false)]),
            ],
            Width = 240,
        };
        list.Picked += (_, e) => picked.Add(e);
        TestWindow.Show(list, 400, 600);
        picks = picked;
        return list;
    }

    [AvaloniaFact]
    public void Show_AnEntryThatIsNotEnabled_IsGreyed()
    {
        var list = ShowWithDisabledEntries(out _);

        var off = list.EntryVisuals[2];

        Assert.Contains("disabled", off.Classes);
        Assert.Equal(Tokens.Get<double>("OpacityDisabled"), off.Opacity);
        Assert.DoesNotContain("disabled", list.EntryVisuals[1].Classes);
    }

    [AvaloniaFact]
    public void Show_AGroupWithNoEnabledEntry_StartsClosedWithAGreyedHeader()
    {
        var list = ShowWithDisabledEntries(out _);

        Assert.Equal(["Open", "First", "Off", "Last", "Nothing"], list.VisibleTexts);
        Assert.Contains("dimmed", list.EntryVisuals[4].Classes);
        Assert.Equal(0.5, list.EntryVisuals[4].Opacity);
    }

    [AvaloniaFact]
    public void Press_DownAndUp_SkipAnEntryThatIsNotEnabled()
    {
        var list = ShowWithDisabledEntries(out _);
        Assert.Equal(1, list.HighlightedIndex);

        Press(list, Key.Down);
        Assert.Equal(3, list.HighlightedIndex);

        Press(list, Key.Up);
        Assert.Equal(1, list.HighlightedIndex);
    }

    [AvaloniaFact]
    public void Click_AnEntryThatIsNotEnabled_PicksNothingAndMovesNoHighlight()
    {
        var list = ShowWithDisabledEntries(out var picks);
        var window = (Window)list.GetVisualRoot()!;

        Click(window, list.EntryVisuals[2]);

        Assert.Empty(picks);
        Assert.Equal(1, list.HighlightedIndex);
    }

    [AvaloniaFact]
    public void Type_TextOfAnEntryThatIsNotEnabled_ShowsItGreyedAndPicksNothing()
    {
        var list = ShowWithDisabledEntries(out var picks);

        Type(list, "off");
        Press(list, Key.Enter);

        Assert.Equal(["Off"], list.VisibleTexts);
        Assert.Contains("disabled", list.EntryVisuals[0].Classes);
        Assert.Empty(picks);
    }

    [AvaloniaFact]
    public void Show_TheEntries_HaveAnOverlayScrollBar()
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

        Click(window, list.EntryVisuals[6]);

        Assert.Equal(Opening.Take(7).Concat(Filters).Append("Modifier"), list.VisibleTexts);
    }

    [AvaloniaFact]
    public void Click_AnOpenHeader_ClosesItsGroup()
    {
        var (window, list, _) = Show();

        Click(window, list.EntryVisuals[0]);

        Assert.Equal(["Content", "Filter", "Modifier"], list.VisibleTexts);
    }

    [AvaloniaFact]
    public void Click_AnEntry_RaisesPickedWithTheEntryAndItsGroup()
    {
        var (window, list, picks) = Show();

        Click(window, list.EntryVisuals[3]);

        var pick = Assert.Single(picks);
        Assert.Equal("Text", pick.Item.Text);
        Assert.Equal("Content", pick.Group.Header);
    }

    [AvaloniaFact]
    public void Type_Text_ShowsTheMatchingEntriesOfEveryGroupAndOpensThem()
    {
        var (_, list, _) = Show();

        Type(list, "bl");

        Assert.Equal(["Blend", "Blur"], list.VisibleTexts);
    }

    [AvaloniaFact]
    public void Type_Text_MatchesInAnyCaseAndInEveryGroup()
    {
        var (_, list, _) = Show();

        Type(list, "AL");

        Assert.Equal(["Alpha", "Halftone", "Kaleidoscope", "Alpha", "Scale"], list.VisibleTexts);
    }

    [AvaloniaFact]
    public void Type_AWordOfThePath_ShowsTheItem()
    {
        var list = new ListGroupedSearch
        {
            Groups = [new PickerGroup("Group", [new PickerItem("Blur", "Blur") { Path = "Filter Blur" }, new PickerItem("Orbit", "Orbit")])],
            Width = 240,
        };
        Show(list);

        Type(list, "filter blur");

        Assert.Equal(["Blur"], list.VisibleTexts);
    }

    private static StackPanel EntriesPanel(ListGroupedSearch list) =>
        list.GetVisualDescendants().OfType<StackPanel>().Single(panel => panel.Name == "PART_Entries");

    private static Control[] VisibleChildren(ListGroupedSearch list) =>
        EntriesPanel(list).Children.Where(child => child.IsVisible).ToArray();

    [AvaloniaFact]
    public void Type_Text_ShowsNoHeader()
    {
        var (_, list, _) = Show();

        Type(list, "a");

        Assert.NotEmpty(list.VisibleTexts);
        Assert.DoesNotContain(list.EntryVisuals, entry => entry.Classes.Contains("header"));
        Assert.DoesNotContain("Content", list.VisibleTexts);
        Assert.DoesNotContain("Filter", list.VisibleTexts);
    }

    [AvaloniaFact]
    public void Type_Text_ShowsTheRankedFirstMatchThenTheNameThenThePath()
    {
        var spreading = new PickerItem("Spreading", "Spreading") { Path = "Filter Blur" };
        var blur = new PickerItem("Blur", "Blur") { Path = "Filter Blur" };
        var motion = new PickerItem("Motion Blur", "Motion Blur") { Path = "Filter Blur" };
        var list = new ListGroupedSearch
        {
            Groups =
            [
                new PickerGroup("Filter", [spreading, blur, motion]),
                new PickerGroup("Recent", [motion]) { RanksFirst = true },
            ],
            Width = 240,
        };
        Show(list);

        Type(list, "blur");

        Assert.Equal(["Motion Blur", "Blur", "Spreading"], list.VisibleTexts);
        Assert.Equal(list.EntryVisuals, VisibleChildren(list));
        Assert.Equal(0, list.HighlightedIndex);
    }

    [AvaloniaFact]
    public void Type_AnItemInTwoGroups_ShowsItOnce()
    {
        var blur = new PickerItem("Blur", "Blur");
        var list = new ListGroupedSearch
        {
            Groups = [new PickerGroup("First", [blur]), new PickerGroup("Second", [blur, new PickerItem("Blend", "Blend")])],
            Width = 240,
        };
        var (_, _, picks) = Show(list);

        Type(list, "bl");
        Press(list, Key.Enter);

        Assert.Equal(["Blur", "Blend"], list.VisibleTexts);
        Assert.Same(list.EntryOf(blur), list.EntryVisuals[0]);
        Assert.Equal("First", Assert.Single(picks).Group.Header);
    }

    [AvaloniaFact]
    public void Type_ThenClear_ShowsTheHeadersInTheirFirstOrder()
    {
        var (_, list, _) = Show();
        var first = EntriesPanel(list).Children.ToArray();

        Type(list, "al");
        Assert.Equal(list.EntryVisuals, VisibleChildren(list));
        Type(list, string.Empty);

        Assert.Equal(Opening, list.VisibleTexts);
        Assert.Equal(first, EntriesPanel(list).Children);
        Assert.Equal(list.EntryVisuals, VisibleChildren(list));
    }

    [AvaloniaFact]
    public void Type_TwoWordsOneInTheNameOneInThePath_RanksItAsAPathMatch()
    {
        var list = new ListGroupedSearch
        {
            Groups =
            [
                new PickerGroup("Filter",
                [
                    new PickerItem("Blur", "Blur") { Path = "Filter Blur" },
                    new PickerItem("Filter Blur", "Filter Blur") { Path = "Filter" },
                ]),
            ],
            Width = 240,
        };
        Show(list);

        Type(list, "filter blur");

        Assert.Equal(["Filter Blur", "Blur"], list.VisibleTexts);
    }

    // A move drops the pointer over state of an entry, and the highlight comes from the keys and a pointer move only.
    [AvaloniaFact]
    public void Type_AnEntryMovesUnderTheStillPointer_KeepsTheHighlightOnTheFirstMatch()
    {
        var (window, list, _) = Show();
        window.UpdateLayout();
        var place = list.EntryVisuals[3].TranslatePoint(new Point(10, 10), window)!.Value;
        PointerInput.Move(window, place);
        Assert.Equal(3, list.HighlightedIndex);

        Type(list, "a");
        window.UpdateLayout();
        TestWindow.Render();
        Dispatcher.UIThread.RunJobs();

        Assert.True(list.EntryVisuals.Count > 3);
        Assert.Equal(0, list.HighlightedIndex);
        Assert.Single(list.EntryVisuals, entry => entry.Classes.Contains("highlighted"));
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
    public void Press_DownAndUp_MoveTheHighlightOverHeadersAndEntries()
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
    public void Press_EnterOnAnEntry_RaisesPicked()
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
    public void Move_ThePointerOverAnEntry_MovesTheHighlightToIt()
    {
        var (window, list, _) = Show();
        window.UpdateLayout();

        var entry = list.EntryVisuals[4];
        window.MouseMove(entry.TranslatePoint(new Point(10, 10), window)!.Value);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(4, list.HighlightedIndex);
    }

    // As in the add menu of Blender: a press on a header or an entry keeps the focus in the search field, so the typing goes on.
    [AvaloniaFact]
    public void Press_OnAHeaderAndAnEntryWhileSearching_KeepsTheFocusInTheSearchField()
    {
        var (window, list, _) = Show();
        var search = Search(list);
        search.Focus();
        Dispatcher.UIThread.RunJobs();

        KeyInput.TypeOnFocus(search, "b");
        window.UpdateLayout();
        PointerInput.Press(window, list.EntryVisuals[0], MouseButton.Left);
        PointerInput.Press(window, list.EntryVisuals[1], MouseButton.Left);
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

        Assert.Equal(["Content", "Filter", "Modifier"], list.VisibleTexts);
    }

    // As the Add Modifier menu of Blender: a group is one entry, and its items open in a card beside the entry.
    private static (Window Window, ListGroupedSearch List, List<PickerPickedEventArgs> Picks) ShowBeside()
    {
        var list = NewList();
        list.Collapsible = false;
        list.GroupsOpenBeside = true;
        return Show(list);
    }

    private static ContentControl GroupEntry(ListGroupedSearch list, string header) =>
        list.EntryVisuals[list.VisibleTexts.ToList().IndexOf(header)];

    private static string[] CardTexts(ListGroupedSearch list) =>
        list.Card.EntryVisuals.Select(entry => entry.GetVisualDescendants().OfType<TextBlock>().Single().Text!).ToArray();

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
    public void Show_GroupsOpenBeside_ShowsOneEntryWithAnArrowPerGroupAndNoItemEntries()
    {
        var (_, list, _) = ShowBeside();

        Assert.Equal(["Content", "Filter", "Modifier"], list.VisibleTexts);
        Assert.All(list.EntryVisuals, entry =>
        {
            Assert.Contains("opens", entry.Classes);
            var arrow = Assert.Single(entry.GetVisualDescendants().OfType<Chevron>());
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
        list.Groups = [Group(string.Empty, Content, "content"), Group("Filter", Filters, "filter")];
        Show(list);

        Assert.Equal(Content.Append("Filter"), list.VisibleTexts);
    }

    // The highlight starts on the first group entry with an entry that can be picked, not on a pickable entry further down.
    [AvaloniaFact]
    public void Show_GroupsOpenBesideAfterEntriesThatAreNotEnabled_HighlightsTheFirstGroupEntryThatCanPick()
    {
        var list = NewList();
        list.Collapsible = false;
        list.GroupsOpenBeside = true;
        list.Groups =
        [
            new PickerGroup(string.Empty, [new PickerItem("Layer", "Layer", IsEnabled: false)]),
            new PickerGroup("Texture", [new PickerItem("Noise", "Noise", IsEnabled: false)]),
            Group("Filter", Filters, "filter"),
            new PickerGroup(string.Empty, [new PickerItem("Composition", "Composition")]),
        ];
        Show(list);

        Assert.Equal(["Layer", "Texture", "Filter", "Composition"], list.VisibleTexts);
        Assert.Equal(2, list.HighlightedIndex);
    }

    [AvaloniaFact]
    public void Press_AGroupEntry_OpensTheCardBesideTheListWithItsFirstEntryAtTheEntry()
    {
        var (window, list, _) = ShowBeside();
        window.UpdateLayout();
        var entry = GroupEntry(list, "Filter");

        PointerInput.Press(window, entry, MouseButton.Left);
        Settle(window);

        Assert.True(list.Card.IsOpen);
        Assert.Equal("Filter", list.Card.Group!.Header);
        Assert.Equal(Filters, CardTexts(list));
        Assert.Equal(["Content", "Filter", "Modifier"], list.VisibleTexts);

        var first = list.Card.EntryVisuals[0];
        var surface = PopupAnchoring.CardAround(first);
        Assert.NotNull(surface);
        Assert.Equal(RectIn(window, list).Right, RectIn(window, surface!).X, 0.51);
        Assert.Equal(RectIn(window, entry).Y, RectIn(window, first).Y, 0.51);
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
        PointerInput.Press(window, GroupEntry(list, "Filter"), MouseButton.Left);
        Settle(window);
        return (window, toggle);
    }

    // The card is taller than the dropdown. The pointer on its last entry is far from the dropdown, and the dropdown stays open.
    [AvaloniaFact]
    public void Move_ThePointerToTheLastEntryOfTheCard_KeepsTheDropdownAndTheCardOpen()
    {
        var list = NewList();
        list.Collapsible = false;
        list.GroupsOpenBeside = true;
        var (window, toggle) = ShowInADropdown(list);
        Assert.True(list.Card.IsOpen);

        var last = list.Card.EntryVisuals[^1];
        window.MouseMove(last.TranslatePoint(new Point(10, 10), window)!.Value);
        Settle(window);

        Assert.True(list.Card.IsOpen);
        Assert.True(toggle.IsChecked);
    }

    [AvaloniaFact]
    public void Click_AnEntryOfTheCardInADropdown_PicksItAndClosesTheDropdown()
    {
        var list = NewList();
        list.Collapsible = false;
        list.GroupsOpenBeside = true;
        var picks = new List<PickerPickedEventArgs>();
        list.Picked += (_, e) => picks.Add(e);
        var (window, toggle) = ShowInADropdown(list);
        Assert.True(list.Card.IsOpen);

        PointerInput.Click(window, list.Card.EntryVisuals[Array.IndexOf(Filters, "Blur")], MouseButton.Left);
        Settle(window);

        Assert.Equal("Blur", Assert.Single(picks).Item.Text);
        Assert.False(list.Card.IsOpen);
        Assert.False(toggle.IsChecked);
    }

    [AvaloniaFact]
    public async Task Hover_AGroupEntry_OpensItsCardAfterTheDelay()
    {
        var (window, list, _) = ShowBeside();
        window.UpdateLayout();
        var entry = GroupEntry(list, "Modifier");

        window.MouseMove(entry.TranslatePoint(new Point(10, 10), window)!.Value);
        Dispatcher.UIThread.RunJobs();
        Assert.False(list.Card.IsOpen);

        await WaitUntilTheCardOpens(window, list);

        Assert.True(list.Card.IsOpen);
        Assert.Equal(Modifiers, CardTexts(list));
    }

    [AvaloniaFact]
    public void Click_AnEntryOfTheCard_RaisesPickedWithItsGroupAndItemAndThePopupPick()
    {
        var (window, list, picks) = ShowBeside();
        window.UpdateLayout();
        var popupPicks = 0;
        list.AddHandler(PopupClose.PickedEvent, (_, _) => popupPicks++);
        PointerInput.Press(window, GroupEntry(list, "Filter"), MouseButton.Left);
        Settle(window);

        PointerInput.Click(window, list.Card.EntryVisuals[Array.IndexOf(Filters, "Blur")], MouseButton.Left);

        var pick = Assert.Single(picks);
        Assert.Equal("Filter", pick.Group.Header);
        Assert.Equal("Blur", pick.Item.Text);
        Assert.Equal(1, popupPicks);
        Assert.False(list.Card.IsOpen);
    }

    [AvaloniaFact]
    public void Type_TextWithGroupsOpenBeside_ShowsTheMatchesInOneLevelAndHidesTheGroupEntries()
    {
        var (_, list, _) = ShowBeside();

        Type(list, "bl");
        Assert.Equal(["Blend", "Blur"], list.VisibleTexts);
        Assert.DoesNotContain(list.EntryVisuals, entry => entry.Classes.Contains("opens"));

        Type(list, string.Empty);
        Assert.Equal(["Content", "Filter", "Modifier"], list.VisibleTexts);
    }

    [AvaloniaFact]
    public void Press_RightAndLeftOnAGroupEntry_OpenAndCloseTheCard()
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
    public void Close_TheCard_GivesTheFocusToTheSearchField()
    {
        var (window, list, _) = ShowBeside();
        Press(list, Key.Right);
        window.FocusManager!.ClearFocus();

        list.Card.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.True(Search(list).IsFocused);
    }

    [AvaloniaFact]
    public void Press_DownAndEnterInTheCard_PicksTheSecondEntryOfTheGroup()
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
    public void Press_EscapeInTheCardThenRightOnTheNextGroupEntry_ClosesTheCardAndOpensTheNextOne()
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

    private static readonly string[] ColorFilters = ["Dither", "HSCB", "Invert"];

    private static readonly string[] BlurFilters = ["Blur", "Spreading"];

    // The Filter row opens the rows Color and Blur, which open their filters beside them, and the leaf Echo.
    private static (Window Window, ListGroupedSearch List, List<PickerPickedEventArgs> Picks) ShowNested()
    {
        var list = NewList();
        list.Collapsible = false;
        list.GroupsOpenBeside = true;
        list.Groups =
        [
            Group("Content", Content, "content"),
            new PickerGroup("Filter",
            [
                new PickerItem("Color", "Color", Group: Group("Color", ColorFilters, "filter")),
                new PickerItem("Blur", "Blur", Group: Group("Blur", BlurFilters, "filter")),
                new PickerItem("Echo", "Echo"),
            ], "filter"),
            Group("Modifier", Modifiers, "modifier"),
        ];
        return Show(list);
    }

    private static string[] CardTexts(ListGroupedSearchCard card) =>
        card.EntryVisuals.Select(entry => entry.GetVisualDescendants().OfType<TextBlock>().Single().Text!).ToArray();

    private static void PressFilterThenColor(Window window, ListGroupedSearch list)
    {
        window.UpdateLayout();
        PointerInput.Press(window, GroupEntry(list, "Filter"), MouseButton.Left);
        Settle(window);
        PointerInput.Press(window, list.Card.EntryVisuals[0], MouseButton.Left);
        Settle(window);
    }

    [AvaloniaFact]
    public void Press_OnAnItemWithAGroup_OpensTheGroupBeside()
    {
        var (window, list, picks) = ShowNested();

        PressFilterThenColor(window, list);

        Assert.Equal(new[] { "Color", "Blur", "Echo" }, CardTexts(list.Card));
        Assert.Equal([true, true, false], list.Card.EntryVisuals.Select(entry => entry.Classes.Contains("opens")));
        Assert.True(list.Card.Next!.IsOpen);
        Assert.Equal("Color", list.Card.Next.Group!.Header);
        Assert.Equal(ColorFilters, CardTexts(list.Card.Next));
        Assert.Same(list.Card.Next, list.Card.Innermost);

        var first = PopupAnchoring.CardAround(list.Card.EntryVisuals[0])!;
        var second = PopupAnchoring.CardAround(list.Card.Next.EntryVisuals[0])!;
        Assert.Equal(RectIn(window, first).Right, RectIn(window, second).X, 0.51);

        PointerInput.Click(window, list.Card.Next.EntryVisuals[1], MouseButton.Left);

        var pick = Assert.Single(picks);
        Assert.Equal("Color", pick.Group.Header);
        Assert.Equal("HSCB", pick.Item.Text);
        Assert.False(list.Card.Next.IsOpen);
        Assert.False(list.Card.IsOpen);
    }

    [AvaloniaFact]
    public void Right_OnAnItemWithAGroup_OpensItAndLeftClosesIt()
    {
        var (_, list, picks) = ShowNested();

        Press(list, Key.Down);
        Press(list, Key.Right);
        Assert.True(list.Card.IsOpen);
        Assert.Equal(0, list.Card.HighlightedIndex);

        Press(list, Key.Right);
        Assert.True(list.Card.Next!.IsOpen);
        Assert.Equal("Color", list.Card.Next.Group!.Header);
        Assert.Equal(0, list.Card.Next.HighlightedIndex);

        Press(list, Key.Down);
        Press(list, Key.Enter);
        var pick = Assert.Single(picks);
        Assert.Equal("HSCB", pick.Item.Text);
        Assert.False(list.Card.IsOpen);

        Press(list, Key.Right);
        Press(list, Key.Down);
        Press(list, Key.Enter);
        Assert.True(list.Card.Next.IsOpen);
        Assert.Equal("Blur", list.Card.Next.Group!.Header);

        Press(list, Key.Left);
        Assert.False(list.Card.Next.IsOpen);
        Assert.True(list.Card.IsOpen);
        Assert.Equal(1, list.Card.HighlightedIndex);

        Press(list, Key.Left);
        Assert.False(list.Card.IsOpen);
        Assert.Equal(1, list.HighlightedIndex);
    }

    [AvaloniaFact]
    public void Search_WithNestedGroups_ShowsTheMatchingLeavesInOneLevel()
    {
        var (_, list, picks) = ShowNested();

        Type(list, "hscb");
        Assert.Equal(["HSCB"], list.VisibleTexts);
        Assert.DoesNotContain(list.EntryVisuals, entry => entry.Classes.Contains("opens"));
        var hscb = list.Groups!.SelectMany(group => group.Leaves).Single(item => item.Text == "HSCB");
        Assert.Same(list.EntryVisuals[0], list.EntryOf(hscb));

        // The text of the row Color is not matched: the match is the modifier Color.
        Type(list, "color");
        Assert.Equal(["Color"], list.VisibleTexts);
        Press(list, Key.Enter);
        Assert.Equal("Modifier", Assert.Single(picks).Group.Header);

        Type(list, string.Empty);
        Assert.Equal(["Content", "Filter", "Modifier"], list.VisibleTexts);
    }

    [AvaloniaFact]
    public async Task Hover_OnAnotherRow_ClosesTheCardsAfterIt()
    {
        var (window, list, _) = ShowNested();
        PressFilterThenColor(window, list);
        var echo = list.Card.EntryVisuals[2];

        window.MouseMove(echo.TranslatePoint(new Point(10, 10), window)!.Value);
        Dispatcher.UIThread.RunJobs();
        Assert.True(list.Card.Next!.IsOpen);

        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (list.Card.Next.IsOpen && waited.Elapsed < TimeSpan.FromSeconds(5))
        {
            await Task.Delay(20);
            Settle(window);
        }

        Assert.False(list.Card.Next.IsOpen);
        Assert.True(list.Card.IsOpen);
        Assert.Equal(2, list.Card.HighlightedIndex);
    }

    // Each entry but Light gets a button at its end. A click on the button adds the text of its entry to runs.
    private static (Window Window, ListGroupedSearch List, List<PickerPickedEventArgs> Picks) ShowWithTrailing(List<string> runs)
    {
        var list = NewList();
        list.Groups = [Group(string.Empty, Content, "content")];
        list.TrailingContent = item =>
        {
            if (item.Text == "Light")
                return null;

            return new ButtonIcon { IconKey = "Remove", Command = new RelayCommand(() => runs.Add(item.Text)) };
        };
        return Show(list);
    }

    private static ButtonIcon? TrailingOf(ListGroupedSearch list, string text) =>
        list.EntryVisuals[Array.IndexOf(Content, text)].GetLogicalDescendants().OfType<ButtonIcon>().SingleOrDefault();

    private static void Hover(Window window, Control entry)
    {
        PointerInput.Move(window, entry.TranslatePoint(new Point(10, 10), window)!.Value);
        TestWindow.Render();
    }

    [AvaloniaFact]
    public void TrailingContent_Set_EachEntryHoldsItsControlWithTheClassTrailing()
    {
        var (_, list, _) = ShowWithTrailing([]);

        var trailing = TrailingOf(list, "Text");

        Assert.NotNull(trailing);
        Assert.Contains("trailing", trailing!.Classes);
    }

    [AvaloniaFact]
    public void TrailingContent_GivesNull_TheEntryHoldsNoControl()
    {
        var (_, list, _) = ShowWithTrailing([]);

        Assert.Null(TrailingOf(list, "Light"));
    }

    [AvaloniaFact]
    public void Click_TheTrailingControl_RunsItsCommandAndPicksNothing()
    {
        var runs = new List<string>();
        var (window, list, picks) = ShowWithTrailing(runs);
        var index = Array.IndexOf(Content, "Text");
        Hover(window, list.EntryVisuals[index]);
        Assert.Equal(index, list.HighlightedIndex);

        PointerInput.Click(window, TrailingOf(list, "Text")!, MouseButton.Left);

        Assert.Equal(new[] { "Text" }, runs);
        Assert.Empty(picks);
        Assert.Equal(index, list.HighlightedIndex);
    }

    [AvaloniaFact]
    public void Click_TheTextOfAnEntryWithATrailingControl_PicksTheEntry()
    {
        var runs = new List<string>();
        var (window, list, picks) = ShowWithTrailing(runs);

        Click(window, list.EntryVisuals[Array.IndexOf(Content, "Text")].GetLogicalDescendants().OfType<TextBlock>().Single());

        Assert.Equal("Text", Assert.Single(picks).Item.Text);
        Assert.Empty(runs);
    }

    [AvaloniaFact]
    public void Release_OnTheTrailingControlAfterAPressElsewhere_PicksNothingAndRunsNothing()
    {
        var runs = new List<string>();
        var (window, list, picks) = ShowWithTrailing(runs);
        var entry = list.EntryVisuals[Array.IndexOf(Content, "Text")];

        PointerInput.Press(window, list.EntryVisuals[0], MouseButton.Left);
        Hover(window, entry);
        PointerInput.Release(window, TrailingOf(list, "Text")!, MouseButton.Left);

        Assert.Empty(picks);
        Assert.Empty(runs);
    }

    [AvaloniaFact]
    public void Highlight_AnEntryWithNoPointer_HidesItsTrailingControlUntilThePointerIsOverIt()
    {
        var (window, list, _) = ShowWithTrailing([]);
        var index = Array.IndexOf(Content, "Text");

        Press(list, Key.Down, index);
        Assert.Equal(index, list.HighlightedIndex);
        Assert.False(TrailingOf(list, "Text")!.IsVisible);

        Hover(window, list.EntryVisuals[index]);
        Assert.True(TrailingOf(list, "Text")!.IsVisible);
    }

    private static ListGroupedSearch NewContentList(object? selected)
    {
        var list = NewList();
        list.Groups = [Group(string.Empty, Content, "content")];
        list.SelectedValue = selected;
        return list;
    }

    private static string[] SelectedTexts(ListGroupedSearch list) =>
        list.VisibleTexts.Zip(list.EntryVisuals).Where(pair => pair.Second.Classes.Contains("selected")).Select(pair => pair.First).ToArray();

    private static Color FillOf(Control entry) => ((ISolidColorBrush)Parts.Find<Border>(entry, "root").Background!).Color;

    [AvaloniaFact]
    public void SelectedValue_Set_GivesItsEntryTheClassSelectedAndTheSelectedBrush()
    {
        var (_, list, _) = Show(NewContentList("Camera"));
        var index = Array.IndexOf(Content, "Camera");

        Assert.Equal(new[] { "Camera" }, SelectedTexts(list));
        Assert.Equal(Tokens.Color("EntrySelectedHoverBrush"), FillOf(list.EntryVisuals[index]));

        Press(list, Key.Down);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Tokens.Color("EntrySelectedBrush"), FillOf(list.EntryVisuals[index]));
    }

    [AvaloniaFact]
    public void Show_ASelectedValue_StartsTheHighlightOnItsEntry()
    {
        var (_, list, _) = Show(NewContentList("Camera"));

        Assert.Equal(Array.IndexOf(Content, "Camera"), list.HighlightedIndex);
    }

    [AvaloniaFact]
    public void SelectedValue_Null_SelectsNothingAndHighlightsTheFirstEntry()
    {
        var (_, list, _) = Show(NewContentList(null));

        Assert.Empty(SelectedTexts(list));
        Assert.Equal(0, list.HighlightedIndex);
    }

    [AvaloniaFact]
    public void SelectedValue_Changed_MovesTheClassSelected()
    {
        var (_, list, _) = Show(NewContentList("Camera"));

        list.SelectedValue = "Text";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new[] { "Text" }, SelectedTexts(list));

        list.SelectedValue = null;
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(SelectedTexts(list));
    }
}
