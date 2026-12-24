// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Search;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Choices;

// The list of a ComboBoxCaptioned shows a line above each entry of GroupStarts. The line is a part of no entry.
public class ComboBoxCaptionedGroupStartsTests
{
    private static readonly string[] Items = ["Normal", "Darken", "Multiply", "Lighten", "Screen"];
    private static readonly string[] Starts = ["Darken", "Lighten"];

    private static (Window Window, ComboBoxCaptioned Combo, ComboBox Inner) ShowOpen(IEnumerable<string> items, string[]? starts)
    {
        var combo = new ComboBoxCaptioned
        {
            Width = 300, Height = 30, ItemsSource = items, SelectedItem = "Multiply", GroupStarts = starts, IsSearchable = true,
        };
        var window = TestWindow.Show(combo, 400, 400);
        var inner = combo.GetVisualDescendants().OfType<ComboBox>().Single();
        inner.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        return (window, combo, inner);
    }

    private static TextBoxSearch SearchFieldOf(ComboBox inner) =>
        inner.GetVisualDescendants().OfType<Popup>().Single().Child!.GetVisualDescendants().OfType<TextBoxSearch>().Single();

    private static Control Entry(ComboBox inner, int index) => inner.ContainerFromIndex(index)!;

    private static Border Root(ComboBox inner, int index) => Support.Parts.Find<Border>(Entry(inner, index), "root");

    private static Separator Line(ComboBox inner, int index) => Support.Parts.Find<Separator>(Entry(inner, index), "groupLine");

    private static double TopInList(ComboBox inner, Visual part) =>
        part.TranslatePoint(default, Entry(inner, 0).GetVisualParent()!)!.Value.Y;

    private static List<string> EntriesWithALine(ComboBox inner) =>
        Enumerable.Range(0, inner.ItemCount).Where(index => Line(inner, index).IsEffectivelyVisible).Select(index => (string)inner.Items[index]!).ToList();

    private static Color FillOf(ComboBox inner, int index) => ((ISolidColorBrush)Root(inner, index).Background!).Color;

    [AvaloniaFact]
    public void Open_TwoGroupStarts_PutsALineInTheRoomAboveEachOfThem()
    {
        var (_, _, inner) = ShowOpen(Items, Starts);

        Assert.Equal(Starts, EntriesWithALine(inner));

        var rule = Tokens.Get<Thickness>("PaddingRule");
        var line = Line(inner, 1);
        var bottomOfTheEntryBefore = TopInList(inner, Root(inner, 0)) + Tokens.EntryHeight;
        var topOfTheLine = TopInList(inner, line);
        Assert.Equal(bottomOfTheEntryBefore + Tokens.SpacingItem + rule.Top, topOfTheLine, 0.5);
        Assert.Equal(topOfTheLine + line.Bounds.Height + rule.Bottom + Tokens.SpacingItem, TopInList(inner, Root(inner, 1)), 0.5);
    }

    [AvaloniaFact]
    public void Open_TwoGroupStarts_KeepsTheHeightOfEveryEntry()
    {
        var (_, _, inner) = ShowOpen(Items, Starts);

        for (var index = 0; index < inner.ItemCount; index++)
            Assert.Equal(Tokens.EntryHeight, Root(inner, index).Bounds.Height);
    }

    [AvaloniaFact]
    public void Open_NoGroupStarts_HasNoLineAndTheEntriesOnOnePitch()
    {
        var (_, _, inner) = ShowOpen(Items, null);

        Assert.Empty(EntriesWithALine(inner));
        for (var index = 0; index < inner.ItemCount; index++)
        {
            Assert.Equal(Tokens.EntryHeight, Entry(inner, index).Bounds.Height);
            Assert.Equal(Tokens.EntryHeight, Root(inner, index).Bounds.Height);
            Assert.Equal(index * Tokens.EntryPitch, Entry(inner, index).Bounds.Y);
        }
    }

    [AvaloniaFact]
    public void Open_TheFirstItemIsAGroupStart_ShowsNoLineAboveIt()
    {
        var (_, _, inner) = ShowOpen(Items, ["Normal", "Lighten"]);

        Assert.Equal(["Lighten"], EntriesWithALine(inner));
    }

    [AvaloniaFact]
    public void Remove_TheItemsBeforeAGroupStart_RemovesItsLine()
    {
        var items = new ObservableCollection<string>(Items);
        var (_, _, inner) = ShowOpen(items, Starts);

        items.RemoveAt(0);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["Lighten"], EntriesWithALine(inner));
    }

    [AvaloniaFact]
    public void GroupStarts_SetToNullWhileOpen_RemovesEveryLine()
    {
        var (_, combo, inner) = ShowOpen(Items, Starts);

        combo.GroupStarts = null;
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(EntriesWithALine(inner));
    }

    [AvaloniaFact]
    public void Type_InTheSearchField_HidesEveryLineUntilTheFieldIsEmpty()
    {
        var (_, _, inner) = ShowOpen(Items, Starts);

        SearchFieldOf(inner).Text = "en";
        Dispatcher.UIThread.RunJobs();
        Assert.True(Entry(inner, 1).IsVisible);
        Assert.Empty(EntriesWithALine(inner));
        Assert.Equal(Tokens.EntryHeight, Entry(inner, 1).Bounds.Height);
        Assert.Equal(Tokens.EntryPitch, Entry(inner, 3).Bounds.Y);

        SearchFieldOf(inner).Text = string.Empty;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Starts, EntriesWithALine(inner));
    }

    [AvaloniaFact]
    public void Press_DownOnTheLastEntryOfAGroup_GoesToTheFirstEntryOfTheNextGroup()
    {
        var (_, combo, inner) = ShowOpen(Items, Starts);
        Assert.Contains("highlighted", Entry(inner, 2).Classes);

        KeyInput.Press(SearchFieldOf(inner), Key.Down);
        Assert.Contains("highlighted", Entry(inner, 3).Classes);

        KeyInput.Press(SearchFieldOf(inner), Key.Enter);
        Assert.Equal("Lighten", combo.SelectedItem);
        Assert.Equal(3, inner.SelectedIndex);
    }

    // The headless mouse hit-tests the window, as a real move and a real click do.
    [AvaloniaFact]
    public void Click_OnTheLine_LightsAndPicksNoEntry()
    {
        var (window, combo, inner) = ShowOpen(Items, Starts);
        var onTheEntry = PointerInput.CenterOf(window, Root(inner, 3));
        var onTheLine = PointerInput.CenterOf(window, Line(inner, 3));

        PointerInput.Move(window, onTheEntry);
        Assert.True(Entry(inner, 3).IsPointerOver);
        Assert.Equal(Tokens.Color("EntryHoverBrush"), FillOf(inner, 3));

        PointerInput.Move(window, onTheLine);
        Assert.False(Entry(inner, 3).IsPointerOver);

        PointerInput.Click(window, onTheLine);
        Assert.Equal("Multiply", combo.SelectedItem);
        Assert.True(inner.IsDropDownOpen);
    }
}
