using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Search;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Choices;

// A ComboBox with a search field finds the words of the search in its entries, in any order and in any case, and Enter picks the first entry that is left.
public class ComboBoxSearchTests
{
    private static readonly string[] Modes = ["Add", "Multiply", "Screen", "Overlay", "Soft Light"];

    private static (Window Window, ComboBox Combo) Show(bool searchable)
    {
        var combo = new ComboBox { ItemsSource = Modes, Width = 200 };
        ComboBoxSearch.SetIsSearchable(combo, searchable);
        var window = TestWindow.Show(combo, 400, 400);
        combo.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        return (window, combo);
    }

    private static TextBoxSearch BoxOf(ComboBox combo) =>
        ((Visual)combo.GetVisualDescendants().OfType<Popup>().Single().Child!).GetVisualDescendants().OfType<TextBoxSearch>().Single(box => box.Name == ComboBoxSearch.PartName);

    private static List<string> VisibleEntries(ComboBox combo) =>
        Enumerable.Range(0, combo.ItemCount)
            .Where(index => combo.ContainerFromIndex(index)?.IsVisible == true)
            .Select(index => (string)combo.Items[index]!)
            .ToList();

    [AvaloniaFact]
    public void Open_WhenNotSearchable_HidesTheSearchField()
    {
        var (_, combo) = Show(searchable: false);

        Assert.False(BoxOf(combo).IsVisible);
    }

    [AvaloniaFact]
    public void Open_WhenSearchable_ShowsTheSearchFieldAndEveryEntry()
    {
        var (_, combo) = Show(searchable: true);

        Assert.True(BoxOf(combo).IsVisible);
        Assert.Equal(Modes, VisibleEntries(combo));
    }

    [AvaloniaFact]
    public void Type_InTheSearchField_KeepsTheEntriesThatHoldTheText()
    {
        var (_, combo) = Show(searchable: true);

        BoxOf(combo).Text = "I";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new[] { "Multiply", "Soft Light" }, VisibleEntries(combo));
    }

    [AvaloniaFact]
    public void Type_TheWordsInAnotherOrder_FindsTheEntry()
    {
        var (_, combo) = Show(searchable: true);

        BoxOf(combo).Text = "light soft";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new[] { "Soft Light" }, VisibleEntries(combo));
    }

    [AvaloniaFact]
    public void Type_AWordThatIsInNoText_FindsNothing()
    {
        var (_, combo) = Show(searchable: true);

        BoxOf(combo).Text = "light hard";
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(VisibleEntries(combo));
    }

    // The shown text of PNormA is "P-Norm A".
    [AvaloniaFact]
    public void Type_TheWordsOfTheShownTextInAnotherOrder_FindsTheEntry()
    {
        var combo = ShowClosed(item => new TextBlock { Text = ShownText(item) });
        combo.IsDropDownOpen = true;

        BoxOf(combo).Text = "a p-norm";

        Assert.Equal(new[] { "PNormA" }, VisibleEntries(combo));
    }

    private static ComboBox ShowClosed(Func<string, Control> entryOf)
    {
        var combo = new ComboBox
        {
            ItemsSource = new[] { "Add", "PNormA", "Screen" },
            ItemTemplate = new FuncDataTemplate<string>((item, _) => entryOf(item)),
            Width = 200,
        };
        ComboBoxSearch.SetIsSearchable(combo, true);
        TestWindow.Show(combo, 400, 400);
        return combo;
    }

    private static string ShownText(string item)
    {
        if (item == "PNormA")
            return "P-Norm A";

        return item;
    }

    // The test types at once after the open, with no pass of the layout between them.
    [AvaloniaTheory]
    [InlineData("pnorm")]
    [InlineData("p-norm")]
    public void Type_AtOnceAfterTheOpen_FindsAnEntryByItsToStringAndByItsShownText(string text)
    {
        var combo = ShowClosed(item => new TextBlock { Text = ShownText(item) });
        combo.IsDropDownOpen = true;

        BoxOf(combo).Text = text;

        Assert.Equal(new[] { "PNormA" }, VisibleEntries(combo));
    }

    [AvaloniaTheory]
    [InlineData("pnorm")]
    [InlineData("p-norm")]
    public void Type_InAListOfIconsAndNames_FindsAnEntryByItsToStringAndByItsShownText(string text)
    {
        var combo = ShowClosed(item => new ContentIconName { IconKey = "Close", Text = ShownText(item) });
        combo.IsDropDownOpen = true;

        BoxOf(combo).Text = text;

        Assert.Equal(new[] { "PNormA" }, VisibleEntries(combo));
    }

    [AvaloniaFact]
    public void Type_AfterASearchThatHidTheEntry_FindsItByItsShownText()
    {
        var combo = ShowClosed(item => new ContentIconName { IconKey = "Close", Text = ShownText(item) });
        combo.IsDropDownOpen = true;
        BoxOf(combo).Text = "screen";
        Dispatcher.UIThread.RunJobs();

        BoxOf(combo).Text = "p-norm";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new[] { "PNormA" }, VisibleEntries(combo));
    }

    // The card of the open list, on the screen.
    private static Rect CardOnScreen(ComboBox combo)
    {
        var card = ((Visual)combo.GetVisualDescendants().OfType<Popup>().Single().Child!).GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Surface");
        return new Rect(card.PointToScreen(default).ToPoint(1), card.Bounds.Size);
    }

    // The headless screen is 1280 high. The box is near its bottom, so the list opens above it.
    [AvaloniaFact]
    public void Type_InAListThatOpenedAbove_KeepsTheListAboveTheBox()
    {
        var combo = new ComboBox { ItemsSource = Modes, Width = 200, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(40, 1220, 0, 0) };
        ComboBoxSearch.SetIsSearchable(combo, true);
        TestWindow.Show(combo, 400, 1280);
        combo.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        var before = CardOnScreen(combo);

        BoxOf(combo).Text = "I";
        Dispatcher.UIThread.RunJobs();

        var after = CardOnScreen(combo);
        var popup = combo.GetVisualDescendants().OfType<Popup>().Single();
        Assert.Equal(PopupSide.Top, PopupAnchoring.GetSide(popup));
        Assert.True(after.Height < before.Height, $"The list is {after.Height} high, it was {before.Height}.");
        Assert.Equal(before.Bottom, after.Bottom);
        Assert.Equal(combo.PointToScreen(default).Y - Tokens.Get<double>("SpacingStitched"), after.Bottom);
    }

    [AvaloniaFact]
    public void Open_Again_StartsWithAnEmptyField()
    {
        var (_, combo) = Show(searchable: true);
        BoxOf(combo).Text = "add";
        Dispatcher.UIThread.RunJobs();

        combo.IsDropDownOpen = false;
        combo.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(string.Empty, BoxOf(combo).Text);
        Assert.Equal(Modes, VisibleEntries(combo));
    }


    private static void Press(ComboBox combo, Key key) => KeyInput.Press(BoxOf(combo), key);

    [AvaloniaFact]
    public void Press_DownAfterASearch_MovesTheHighlightAndEnterPicksThatEntry()
    {
        var (_, combo) = Show(searchable: true);
        BoxOf(combo).Text = "o";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new[] { "Overlay", "Soft Light" }, VisibleEntries(combo));
        Assert.Contains("highlighted", combo.ContainerFromIndex(3)!.Classes);

        Press(combo, Key.Down);
        Assert.DoesNotContain("highlighted", combo.ContainerFromIndex(3)!.Classes);
        Assert.Contains("highlighted", combo.ContainerFromIndex(4)!.Classes);

        Press(combo, Key.Down);
        Assert.Contains("highlighted", combo.ContainerFromIndex(4)!.Classes);

        Press(combo, Key.Up);
        Assert.Contains("highlighted", combo.ContainerFromIndex(3)!.Classes);

        Press(combo, Key.Down);
        Press(combo, Key.Enter);

        Assert.Equal("Soft Light", combo.SelectedItem);
        Assert.False(combo.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Press_EnterWithoutAnArrow_PicksTheFirstEntryThatIsLeft()
    {
        var (_, combo) = Show(searchable: true);
        BoxOf(combo).Text = "sc";
        Dispatcher.UIThread.RunJobs();

        Press(combo, Key.Enter);

        Assert.Equal("Screen", combo.SelectedItem);
    }

    [AvaloniaFact]
    public void Press_EnterAndUpWithNoEntryLeft_PickNothingAndKeepTheDropDownOpen()
    {
        var (_, combo) = Show(searchable: true);
        combo.SelectedIndex = 1;
        BoxOf(combo).Text = "zzz";
        Dispatcher.UIThread.RunJobs();

        Press(combo, Key.Up);
        Assert.DoesNotContain(Enumerable.Range(0, combo.ItemCount), index => combo.ContainerFromIndex(index)!.Classes.Contains("highlighted"));

        var enter = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter };
        BoxOf(combo).RaiseEvent(enter);

        Assert.True(enter.Handled);
        Assert.Equal(1, combo.SelectedIndex);
        Assert.True(combo.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Press_EscapeWhileSearching_ClearsTheTextThenClosesTheDropDown()
    {
        var (_, combo) = Show(searchable: true);
        BoxOf(combo).Text = "o";
        Dispatcher.UIThread.RunJobs();

        Press(combo, Key.Escape);
        Assert.Equal(string.Empty, BoxOf(combo).Text);
        Assert.Equal(Modes, VisibleEntries(combo));
        Assert.True(combo.IsDropDownOpen);

        Press(combo, Key.Escape);
        Assert.False(combo.IsDropDownOpen);
    }

    private static ScrollViewer ScrollOf(ComboBox combo) =>
        ((Visual)combo.GetVisualDescendants().OfType<Popup>().Single().Child!).GetVisualDescendants().OfType<ScrollViewer>().Single(scroll => scroll.Name == "DropDownScrollViewer");

    private static void Wheel(ScrollViewer scroll, double delta)
    {
        var presenter = scroll.GetVisualDescendants().OfType<ScrollContentPresenter>().First();
        var args = new PointerWheelEventArgs(
            presenter, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), TopLevel.GetTopLevel(scroll)!,
            new Point(20, 20), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
            KeyModifiers.None, new Vector(0, delta))
        { RoutedEvent = InputElement.PointerWheelChangedEvent };

        presenter.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
    }

    // A press on the entries that selects nothing keeps the focus in the search field, so the typing goes on.
    [AvaloniaFact]
    public void Press_OnTheEntriesWhileSearching_KeepsTheFocusInTheSearchField()
    {
        var (window, combo) = Show(searchable: true);
        var field = BoxOf(combo).GetVisualDescendants().OfType<TextBox>().Single();
        field.Focus();
        Dispatcher.UIThread.RunJobs();

        KeyInput.TypeOnFocus(field, "o");
        var entries = ScrollOf(combo).GetVisualDescendants().OfType<ItemsPresenter>().Single();
        PointerInput.Press(window, entries, MouseButton.Left);
        KeyInput.TypeOnFocus(field, "v");

        Assert.True(combo.IsDropDownOpen);
        Assert.True(field.IsKeyboardFocusWithin);
        Assert.Equal("ov", field.Text);
        Assert.Null(combo.SelectedItem);
    }

    [AvaloniaFact]
    public void Wheel_InASearchableCombo_KeepsTheEntriesOnAWholePitch()
    {
        var (_, combo) = Show(searchable: true);
        var first = (Control)combo.ContainerFromIndex(0)!;
        var second = (Control)combo.ContainerFromIndex(1)!;

        Assert.Equal(Tokens.EntryPitch, second.Bounds.Y - first.Bounds.Y);

        var scroll = ScrollOf(combo);
        foreach (var delta in new double[] { -1, -1, 1, -1 })
        {
            Wheel(scroll, delta);
            Assert.Equal(0, scroll.Offset.Y % Tokens.EntryPitch);
        }
    }

    [AvaloniaFact]
    public void Filter_HiddenEntries_LeaveNoGap()
    {
        var (_, combo) = Show(searchable: true);

        BoxOf(combo).Text = "o";
        Dispatcher.UIThread.RunJobs();
        combo.UpdateLayout();

        var first = (Control)combo.ContainerFromIndex(3)!;
        var second = (Control)combo.ContainerFromIndex(4)!;
        Assert.Equal(0, first.Bounds.Y);
        Assert.Equal(Tokens.EntryPitch, second.Bounds.Y);
    }

    [AvaloniaFact]
    public void Open_WhenSearchable_GivesTheFieldTheSizeOfAnEntry()
    {
        var (_, combo) = Show(searchable: true);
        var box = BoxOf(combo);
        var entry = (Control)combo.ContainerFromIndex(0)!;
        var scroll = ScrollOf(combo);

        Assert.Equal(entry.Bounds.Width, box.Bounds.Width);
        Assert.Equal(entry.Bounds.Height, box.Bounds.Height);
        var dock = scroll.GetVisualAncestors().OfType<DockPanel>().First();
        var scrollBottom = scroll.TranslatePoint(new Point(0, scroll.Bounds.Height), dock)!.Value.Y;
        var boxTop = box.TranslatePoint(new Point(0, 0), dock)!.Value.Y;
        Assert.Equal(scrollBottom + Tokens.SpacingSM, boxTop);
    }

    [AvaloniaFact]
    public void Open_WhenNotSearchable_LeavesNoGapAboveTheEntries()
    {
        var (_, combo) = Show(searchable: false);

        Assert.Equal(0, ScrollOf(combo).Bounds.Y);
    }

    [AvaloniaFact]
    public void Matches_NoText_KeepsEveryItem()
    {
        Assert.True(ComboBoxSearch.Matches("Add", null));
        Assert.True(ComboBoxSearch.Matches("Add", ""));
        Assert.False(ComboBoxSearch.Matches("Add", "z"));
    }
}
