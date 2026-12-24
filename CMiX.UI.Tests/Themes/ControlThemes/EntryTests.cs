// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Entries;
using CMiX.UI.Popups.Input;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes;

// The entries of the menus, of the lists to pick from and of the search lists have one look: Entry.
public class EntryTests
{
    [AvaloniaTheory]
    [InlineData("MenuItemContext")]
    [InlineData("ButtonItem")]
    [InlineData("ContentControlEntry")]
    [InlineData("ComboBoxItem")]
    [InlineData("ListBoxItem")]
    public void Theme_EveryEntry_IsBasedOnEntry(string key)
    {
        var entryTheme = Tokens.Theme("Entry");
        var theme = ThemeOf(key).BasedOn;
        while (theme is not null && theme != entryTheme)
            theme = theme.BasedOn;
        Assert.Same(entryTheme, theme);
    }

    // A setter of a theme also reaches the parts of the template that have its target type. Only the entry itself is an entry.
    [AvaloniaTheory]
    [InlineData("MenuItemContext")]
    [InlineData("ButtonItem")]
    [InlineData("ContentControlEntry")]
    [InlineData("ComboBoxItem")]
    [InlineData("ListBoxItem")]
    public void Show_EveryEntry_IsAnEntryAndItsPartsAreNot(string theme)
    {
        var entry = Entry(theme);
        TestWindow.Show(entry, 300, 100);

        Assert.True(PopupPressDrag.GetIsEntry(entry));
        Assert.DoesNotContain(entry.GetVisualDescendants().OfType<Control>(), PopupPressDrag.GetIsEntry);
    }

    // ButtonItem, ComboBoxItem and ContentControlEntry use the one template of EntryWithContent.
    [AvaloniaFact]
    public void Show_TheThreeContentEntries_PutTheRootAndTheTextAtTheSamePlace()
    {
        var places = new[] { "ButtonItem", "ComboBoxItem", "ContentControlEntry" }.Select(theme =>
        {
            var entry = Entry(theme);
            entry.Width = 200;
            TestWindow.Show(entry, 300, 100);
            var root = Parts.Find<Border>(entry, "root");
            var presenter = Parts.Find<ContentPresenter>(entry, "PART_ContentPresenter");
            var text = presenter.GetVisualDescendants().OfType<TextBlock>().Single();
            return (root.Bounds, Text: text.TranslatePoint(new Point(0, 0), entry)!.Value);
        }).ToList();

        Assert.All(places, place => Assert.Equal(places[0].Bounds, place.Bounds));
        Assert.All(places, place => Assert.Equal(places[0].Text, place.Text));
    }

    // The template of EntryWithContent holds the line of a group. Only an entry of a combo box shows it.
    [AvaloniaTheory]
    [InlineData("ButtonItem")]
    [InlineData("ContentControlEntry")]
    [InlineData("ComboBoxItem")]
    public void Show_AContentEntry_HidesTheLineOfAGroupAndFillsItsHeight(string theme)
    {
        var entry = Entry(theme);
        TestWindow.Show(entry, 300, 100);

        Assert.False(Parts.Find<Separator>(entry, "groupLine").IsVisible);
        Assert.Equal(Tokens.EntryHeight, entry.Bounds.Height);
        Assert.Equal(new Rect(entry.Bounds.Size), Parts.Find<Border>(entry, "root").Bounds);
    }

    private static Control Entry(string theme)
    {
        if (theme == "ButtonItem")
            return new Button { Theme = Tokens.Theme(theme), Content = "Entry" };
        if (theme == "ComboBoxItem")
            return new ComboBoxItem { Content = "Entry" };
        if (theme == "ListBoxItem")
            return new ListBoxItem { Content = "Entry" };
        if (theme == "ContentControlEntry")
            return new ContentControl { Theme = Tokens.Theme(theme), Content = "Entry" };
        return new MenuItem { Theme = Tokens.Theme(theme), Header = "Entry" };
    }

    // A ComboBoxItem and a ListBoxItem name no theme: they take the theme of their type.
    private static ControlTheme ThemeOf(string entry)
    {
        if (entry == "ComboBoxItem")
            return Tokens.Theme(typeof(ComboBoxItem));
        if (entry == "ListBoxItem")
            return Tokens.Theme(typeof(ListBoxItem));
        return Tokens.Theme(entry);
    }

    private static Color FillIn(string theme, params string[] states)
    {
        var entry = Entry(theme);
        TestWindow.Show(entry, 300, 100);
        foreach (var state in states)
            PseudoClassInput.Set(entry, state);
        Dispatcher.UIThread.RunJobs();
        return ((ISolidColorBrush)Parts.Find<Border>(entry, "root").Background!).Color;
    }

    [AvaloniaTheory]
    [InlineData("ButtonItem", "EntryHoverBrush", "EntrySelectedBrush", "EntrySelectedHoverBrush")]
    [InlineData("ComboBoxItem", "EntryHoverBrush", "EntrySelectedBrush", "EntrySelectedHoverBrush")]
    [InlineData("ListBoxItem", "EntryHoverBrush", "EntrySelectedBrush", "EntrySelectedHoverBrush")]
    [InlineData("MenuItemContext", "EntryHoverBrush", "EntryHoverBrush", "EntryHoverBrush")]
    public void Background_HoverSelectedAndBoth_IsTheBrushOfTheState(string theme, string hover, string selected, string selectedHover)
    {
        Assert.Equal(Tokens.Color(hover), FillIn(theme, ":pointerover"));
        Assert.Equal(Tokens.Color(selected), FillIn(theme, ":selected"));
        Assert.Equal(Tokens.Color(selectedHover), FillIn(theme, ":selected", ":pointerover"));
    }

    // The owner of a ContentControlEntry moves the highlight. The pointer alone does not light it.
    [AvaloniaFact]
    public void Background_ContentControlEntry_IsLitByTheHighlightOnly()
    {
        Assert.Equal(Colors.Transparent, FillIn("ContentControlEntry", ":pointerover"));

        var entry = Entry("ContentControlEntry");
        TestWindow.Show(entry, 300, 100);
        entry.Classes.Add("highlighted");
        PseudoClassInput.Set(entry, ":pointerover");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Tokens.Color("EntryHoverBrush"), ((ISolidColorBrush)Parts.Find<Border>(entry, "root").Background!).Color);
    }

    // A ContentControl has no :selected state. The class selected gives it the look of a selected entry.
    [AvaloniaFact]
    public void Background_ContentControlEntryWithTheClassSelected_IsTheSelectedBrushOfEachState()
    {
        var entry = Entry("ContentControlEntry");
        entry.Classes.Add("selected");
        TestWindow.Show(entry, 300, 100);
        Dispatcher.UIThread.RunJobs();
        var root = Parts.Find<Border>(entry, "root");
        Assert.Equal(Tokens.Color("EntrySelectedBrush"), ((ISolidColorBrush)root.Background!).Color);

        PseudoClassInput.Set(entry, ":pointerover");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Tokens.Color("EntrySelectedBrush"), ((ISolidColorBrush)root.Background!).Color);

        entry.Classes.Add("highlighted");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Tokens.Color("EntrySelectedHoverBrush"), ((ISolidColorBrush)root.Background!).Color);
    }

    private static double LeftIn(Visual entry, Visual part) => part.TranslatePoint(new Point(0, 0), entry)!.Value.X;

    private static double TextLeftIn(Visual entry, TextBlock text) => LeftIn(entry, text) + text.Padding.Left;

    [AvaloniaFact]
    public void Show_AMenuEntryAndATreeEntryWithAnIcon_PutTheIconAndTheTextAtTheSameX()
    {
        var size = Tokens.Get<double>("IconSize");
        var menuEntry = new MenuItem { Theme = Tokens.Theme("MenuItemContext"), Header = "Entry", Icon = new AppIcon { IconKey = "Close", Size = size }, Width = 200 };
        var treeEntry = new EntryContent { IconKey = "Close", Text = "Entry", Width = 200 };
        TestWindow.Show(menuEntry, 300, 100);
        TestWindow.Show(treeEntry, 300, 100);

        var menuIcon = Parts.Find<ContentControl>(menuEntry, "PART_IconPresenter");
        var menuText = menuEntry.GetVisualDescendants().OfType<AccessText>().Single();
        var treeText = Parts.Find<TextBlock>(treeEntry, "textDisplay");

        Assert.Equal(LeftIn(treeEntry, treeEntry.KindIcon!), LeftIn(menuEntry, menuIcon), 0.5);
        Assert.Equal(TextLeftIn(treeEntry, treeText), TextLeftIn(menuEntry, menuText), 0.5);
    }
}
