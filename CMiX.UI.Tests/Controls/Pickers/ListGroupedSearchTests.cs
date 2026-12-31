using System.Runtime.CompilerServices;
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

// The list of groups with a search field: the headers, the search, the keys and the clicks.
public class ListGroupedSearchTests
{
    private static readonly string[] Content = ["Entity", "Fullscreen quad", "Text", "Camera", "Light"];

    private static readonly string[] Filters =
        ["Alpha", "Ascii", "Blend", "Blur", "Displace", "Dither", "Echo", "Edge", "Feedback", "HSCB", "Halftone", "Kaleidoscope"];

    private static readonly string[] Modifiers =
        ["Orbit", "Target", "Zoom", "Alpha", "Color", "Visibility", "Flip", "Grid", "Rotation", "Scale"];

    private static PickerGroup Group(string header, string[] names, string kind) =>
        new(header, names.Select(name => new PickerItem(name, name) { Kind = kind }).ToList());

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

    private static string[] Opening { get; } = ["Content", .. Content, "Filter", .. Filters, "Modifier", .. Modifiers];

    [AvaloniaFact]
    public void Show_TheGroups_ShowsEveryHeaderAndEveryEntry()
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
    public void Show_TheHeaders_HaveNoChevron()
    {
        var (_, list, _) = Show();

        Assert.Empty(list.GetVisualDescendants().OfType<Chevron>());
    }

    [AvaloniaFact]
    public void Click_AHeader_PicksNothingAndMovesNoHighlight()
    {
        var (window, list, picks) = Show();

        Click(window, list.EntryVisuals[6]);
        Click(window, list.EntryVisuals[0]);

        Assert.Empty(picks);
        Assert.Equal(Opening, list.VisibleTexts);
        Assert.Equal(1, list.HighlightedIndex);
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
        var list = new ListGroupedSearch { Groups = groups, KindIconKey = _ => "Add", Width = 240 };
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
    public void Show_KindIconBrush_ColorsTheIconOfEachEntry()
    {
        var brush = new SolidColorBrush(Tokens.Color("AccentBrush"));
        var list = new ListGroupedSearch { Groups = [Group("Content", ["Entity", "Camera"], "content")], KindIconKey = _ => "Add", KindIconBrush = _ => brush, Width = 240 };
        TestWindow.Show(list, 400, 600);
        list.UpdateLayout();

        var icons = list.EntryVisuals.Where(entry => !entry.Classes.Contains("header"))
            .Select(entry => ((Panel)entry.Content!).Children.OfType<AppIcon>().Single())
            .ToArray();

        Assert.Equal(2, icons.Length);
        Assert.All(icons, icon => Assert.Same(brush, icon.Foreground));
        Assert.Contains("highlighted", EntryWithText(list, "Entity").Classes);
        Assert.Same(brush, icons[0].Foreground);
    }

    [AvaloniaFact]
    public void Show_NoKindIcons_StartsTheTextOfAnEntrySpacingSMIn()
    {
        var list = ShowOneItem(new PickerItem("Blur", "Blur"));

        Assert.Equal(0, TextStartOf(list, "Group"), 0.01);
        Assert.Equal(Tokens.Get<double>("SpacingSM"), TextStartOf(list, "Blur"), 0.01);
    }

    [AvaloniaFact]
    public void Show_AnItemWithItsOwnKind_ShowsItsIconAndTheOtherItemKeepsAnEmptyCell()
    {
        var list = NewList();
        list.Groups = [new PickerGroup(string.Empty, [new PickerItem("Blur", "Blur") { Kind = "filter" }, new PickerItem("Orbit", "Orbit")])];
        Show(list);
        list.UpdateLayout();

        Assert.Equal(["Blur", "Orbit"], list.VisibleTexts);
        Assert.Single(((Panel)((ContentControl)EntryWithText(list, "Blur")).Content!).Children.OfType<AppIcon>());
        Assert.Empty(((Panel)((ContentControl)EntryWithText(list, "Orbit")).Content!).Children.OfType<AppIcon>());
        Assert.Equal(TextStartOf(list, "Blur"), TextStartOf(list, "Orbit"), 0.01);
    }

    [AvaloniaFact]
    public void Show_AGroupWithOnlyDisabledItems_IsDimmed()
    {
        var list = ShowFlat(new PickerGroup("Nothing", [new PickerItem("Never", IsEnabled: false)]));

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
    public void Show_AGroupWithNoEnabledEntry_ShowsItsEntryUnderAGreyedHeader()
    {
        var list = ShowWithDisabledEntries(out _);

        Assert.Equal(["Open", "First", "Off", "Last", "Nothing", "Never"], list.VisibleTexts);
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
    public void Click_AnEntry_RaisesPickedWithTheEntryAndItsGroup()
    {
        var (window, list, picks) = Show();

        Click(window, list.EntryVisuals[3]);

        var pick = Assert.Single(picks);
        Assert.Equal("Text", pick.Item.Text);
        Assert.Equal("Content", pick.Group.Header);
    }

    [AvaloniaFact]
    public void Type_Text_ShowsTheMatchingEntries()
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

        Assert.Equal(["Alpha", "Alpha", "Halftone", "Kaleidoscope", "Scale"], list.VisibleTexts);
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
    public void Type_Text_ShowsTheWholeNameThenAWordOfTheNameThenThePath()
    {
        var spreading = new PickerItem("Spreading", "Spreading") { Path = "Filter Blur" };
        var blur = new PickerItem("Blur", "Blur") { Path = "Filter Blur" };
        var motion = new PickerItem("Motion Blur", "Motion Blur") { Path = "Filter Blur" };
        var list = new ListGroupedSearch
        {
            Groups =
            [
                new PickerGroup("Recent", [motion]),
                new PickerGroup("Filter", [spreading, motion, blur]),
            ],
            Width = 240,
        };
        Show(list);

        Type(list, "blur");

        Assert.Equal(["Blur", "Motion Blur", "Spreading"], list.VisibleTexts);
        Assert.Equal(list.EntryVisuals, VisibleChildren(list));
        Assert.Equal(0, list.HighlightedIndex);
    }

    [AvaloniaTheory]
    [InlineData("bl")]
    [InlineData("b")]
    public void Type_WithARecentGroup_GivesTheSameOrderAsWithout(string text)
    {
        var items = new[] { "Blend", "Blur", "Blur Glow", "Bubble Noise" }.Select(name => new PickerItem(name, name)).ToList();
        string[] TextsAfter(params PickerGroup[] groups)
        {
            var list = new ListGroupedSearch { Groups = groups, Width = 240 };
            Show(list);
            Type(list, text);
            return list.VisibleTexts.ToArray();
        }

        var all = new PickerGroup("Filter", items);

        Assert.Equal(TextsAfter(all), TextsAfter(new PickerGroup("Recent", [items[2], items[1]]), all));
    }

    [AvaloniaFact]
    public void Type_TheInitialsOfAName_ShowsTheEntry()
    {
        var list = new ListGroupedSearch { Groups = [Group("Filter", ["Blur", "Blur Glow", "Subground"], "filter")], Width = 240 };
        Show(list);

        Type(list, "bg");

        Assert.Equal(["Blur Glow", "Subground"], list.VisibleTexts);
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

    // Spreading is before Blur in the list, and its path holds the word too.
    [AvaloniaTheory]
    [InlineData("blur")]
    [InlineData("模糊")]
    [InlineData("filter blur")]
    [InlineData("滤镜 模糊")]
    [InlineData("滤镜 blur")]
    public void Type_ANameInOneOfTheTwoLanguages_ShowsTheNameFirst(string text)
    {
        const string path = "滤镜 Filter 模糊 Blur";
        var list = new ListGroupedSearch
        {
            Groups =
            [
                new PickerGroup("模糊",
                [
                    new PickerItem("扩散", "Spreading") { EnglishText = "Spreading", Path = path },
                    new PickerItem("滤镜模糊", "Blur") { EnglishText = "Filter Blur", Path = path },
                    new PickerItem("轨道", "Orbit") { EnglishText = "Orbit" },
                ]),
            ],
            Width = 240,
        };
        Show(list);
        Assert.Equal(["模糊", "扩散", "滤镜模糊", "轨道"], list.VisibleTexts);

        Type(list, text);

        Assert.Equal(["滤镜模糊", "扩散"], list.VisibleTexts);
        Assert.Equal(0, list.HighlightedIndex);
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
    public void Type_TextWithNoMatch_ShowsTheNoMatchTextOfTheOwnerElseNoMatch()
    {
        var (_, list, _) = Show();
        list.NoMatchText = text => text == "orbiter" ? "Select a camera first" : null;
        var line = list.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "PART_NoMatch");

        Type(list, "orbiter");
        Assert.Equal("Select a camera first", line.Text);

        Type(list, "zzz");
        Assert.Equal("No match", line.Text);
    }

    [AvaloniaFact]
    public void HighlightChanged_AKeyAndASearch_RaiseIt()
    {
        var (_, list, _) = Show();
        var highlights = new List<int>();
        list.HighlightChanged += (_, _) => highlights.Add(list.HighlightedIndex);

        Press(list, Key.Down);
        Assert.Equal(2, Assert.Single(highlights));

        Type(list, "zzz");
        Assert.Equal(-1, highlights[^1]);
    }

    [AvaloniaFact]
    public void Press_DownAndUp_MoveTheHighlightOverTheEntriesAndSkipTheHeaders()
    {
        var (_, list, _) = Show();

        Press(list, Key.Down);
        Assert.Equal(2, list.HighlightedIndex);

        Press(list, Key.Up, 2);
        Assert.Equal(1, list.HighlightedIndex);

        Press(list, Key.Down, 5);
        Assert.Equal("Alpha", list.VisibleTexts[list.HighlightedIndex]);

        Press(list, Key.Up);
        Assert.Equal("Light", list.VisibleTexts[list.HighlightedIndex]);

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
    public void Press_LeftWithNoText_RaisesCancelled()
    {
        var (_, list, _) = Show();
        var cancelled = 0;
        list.Cancelled += (_, _) => cancelled++;

        Type(list, "bl");
        Press(list, Key.Left);
        Assert.Equal(0, cancelled);

        Type(list, string.Empty);
        Press(list, Key.Left);
        Assert.Equal(1, cancelled);
        Assert.Equal(Opening, list.VisibleTexts);
    }

    [AvaloniaTheory]
    [InlineData(false, KeyModifiers.Control, 1)]
    [InlineData(true, KeyModifiers.Control, 0)]
    [InlineData(true, KeyModifiers.None, 1)]
    [InlineData(true, KeyModifiers.Shift, 1)]
    public void Press_EnterWithAKey_ClosesThePopupUnlessItStaysOpenWithControl(bool staysOpen, KeyModifiers modifiers, int closes)
    {
        var (_, list, picks) = Show();
        list.StaysOpenWithControl = staysOpen;
        var raised = 0;
        list.AddHandler(PopupClose.PickedEvent, (_, _) => raised++);

        Search(list).RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, KeyModifiers = modifiers });

        Assert.Equal(closes, raised);
        Assert.Equal(modifiers, Assert.Single(picks).KeyModifiers);
    }

    // An entry with no group, then an entry that holds two items.
    private static ListGroupedSearch NewListWithAGroupInside() =>
        new()
        {
            Groups =
            [
                new PickerGroup(string.Empty,
                [
                    new PickerItem("Camera", "Camera"),
                    new PickerItem("Existing", "Existing") { Group = new PickerGroup(string.Empty, [new PickerItem("Rock", "Rock"), new PickerItem("Tree", "Tree")]) }
                ])
            ],
            Width = 240,
        };

    [AvaloniaFact]
    public void Show_AnEntryWithAGroup_HasTheOnlyChevron()
    {
        var (_, list, _) = Show(NewListWithAGroupInside());

        var chevron = Assert.Single(list.GetVisualDescendants().OfType<Chevron>());
        Assert.Contains(list.EntryVisuals[1], chevron.GetVisualAncestors());
    }

    [AvaloniaFact]
    public void Click_AnEntryWithAGroup_ShowsItsItemsAndPicksOnlyAnItem()
    {
        var (window, list, picks) = Show(NewListWithAGroupInside());

        Click(window, list.EntryVisuals[1]);
        Assert.Empty(picks);
        Assert.Equal(["Rock", "Tree"], list.VisibleTexts);
        Assert.Equal("Existing", list.OpenedItem!.Text);

        Click(window, list.EntryVisuals[1]);
        Assert.Equal("Tree", Assert.Single(picks).Item.Text);
    }

    [AvaloniaFact]
    public void Press_RightOnAnEntryWithNoGroup_OpensNothing()
    {
        var (_, list, _) = Show(NewListWithAGroupInside());

        Press(list, Key.Right);

        Assert.Null(list.OpenedItem);
        Assert.Equal(["Camera", "Existing"], list.VisibleTexts);
    }

    [AvaloniaFact]
    public void Press_LeftInAnOpenGroup_ClosesTheGroupAndCancelsNothing()
    {
        var (_, list, _) = Show(NewListWithAGroupInside());
        var cancelled = 0;
        list.Cancelled += (_, _) => cancelled++;
        Press(list, Key.Down);
        Press(list, Key.Right);
        Assert.Equal(["Rock", "Tree"], list.VisibleTexts);

        Press(list, Key.Left);

        Assert.Equal(["Camera", "Existing"], list.VisibleTexts);
        Assert.Equal(1, list.HighlightedIndex);
        Assert.Equal(0, cancelled);
    }

    [AvaloniaFact]
    public void Groups_ChangedWhileAGroupIsOpen_ShowsTheNewGroups()
    {
        var (window, list, _) = Show(NewListWithAGroupInside());
        Click(window, list.EntryVisuals[1]);

        list.Groups = [Group("Content", Content, "content")];
        Dispatcher.UIThread.RunJobs();

        Assert.Null(list.OpenedItem);
        Assert.Equal(["Content", .. Content], list.VisibleTexts);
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

    // The selectors of an entry look at each ContentControl above it, as the one that holds the button of the Add menu.
    [AvaloniaFact]
    public void Remove_FromAContentControlThatStays_LetsTheListGo()
    {
        var holder = new ContentControl();
        TestWindow.Show(holder, 400, 600);

        TestWindow.AssertCollected(ShowAndRemove(holder), "The content control still holds the removed list.");
        GC.KeepAlive(holder);
    }

    // The list lives only in this frame, so nothing on the stack of the test keeps it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShowAndRemove(ContentControl holder)
    {
        var list = NewList();
        holder.Content = list;
        TestWindow.Render();
        Assert.NotEmpty(list.EntryVisuals);
        holder.Content = null;
        Dispatcher.UIThread.RunJobs();
        return new WeakReference(list);
    }
}
