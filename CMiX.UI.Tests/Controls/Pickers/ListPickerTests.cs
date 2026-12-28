using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Pickers;

// The list of entries in a popup. A long list scrolls inside the popup and does not leave the screen.
public class ListPickerTests
{
    private sealed record Item(string Name);

    private static double Token(string key) => System.Convert.ToDouble(Application.Current!.FindResource(key)!);

    private (ListPicker List, ObservableCollection<Item> Items) Show(int count, ICommand? command = null)
    {
        var items = new ObservableCollection<Item>(Enumerable.Range(1, count).Select(i => new Item($"Entity {i}")));
        var list = new ListPicker { ItemsSource = items, TextPath = nameof(Item.Name), ItemCommand = command, Width = 200 };
        TestWindow.Show(list, 400, 1000);
        return (list, items);
    }

    private static ScrollViewer Scroll(ListPicker list) =>
        list.GetVisualDescendants().OfType<ScrollViewer>().Single(scroll => scroll.Name == "PART_Scroll");

    private static IReadOnlyList<Button> Entries(ListPicker list) =>
        list.GetVisualDescendants().OfType<Button>().ToList();

    [AvaloniaFact]
    public void Show_ALongList_IsAsHighAsTheVisibleEntriesAndScrolls()
    {
        var (list, _) = Show(40);

        var entry = Token("ControlHeightMD");
        var visible = (int)Token("ComboBoxVisibleItems");
        var scroll = Scroll(list);

        var gap = Token("SpacingItem");
        Assert.Equal(visible * (entry + gap) - gap, scroll.MaxHeight);
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height);
        Assert.Equal(scroll.MaxHeight, scroll.Viewport.Height);
    }

    [AvaloniaFact]
    public void Show_AShortList_IsAsHighAsItsEntriesAndDoesNotScroll()
    {
        var (list, _) = Show(3);

        var scroll = Scroll(list);

        Assert.Equal(scroll.Extent.Height, scroll.Viewport.Height);
        Assert.Equal(3, Entries(list).Count);
    }

    [AvaloniaFact]
    public void Show_AnEntry_ShowsTheTextOfThePath()
    {
        var (list, _) = Show(2);

        Assert.Equal(["Entity 1", "Entity 2"], Entries(list).Select(entry => entry.Content).ToArray());
    }

    [AvaloniaFact]
    public void Show_WithATemplate_ShowsTheTemplateAndSearchesTheTextOfThePath()
    {
        var list = new ListPickerSearch
        {
            ItemsSource = new[] { new Item("Blur"), new Item("Layer") },
            TextPath = nameof(Item.Name),
            ItemTemplate = new FuncDataTemplate<Item>((item, _) => new TextBlock { Text = $"<{item.Name}>" }),
        };
        TestWindow.Show(list, 400, 600);
        var picker = list.GetVisualDescendants().OfType<ListPicker>().Single();

        string?[] Shown() => Entries(picker).Select(entry => entry.GetVisualDescendants().OfType<TextBlock>().Single().Text).ToArray();
        Assert.Equal(["<Blur>", "<Layer>"], Shown());

        list.SearchText = "blur";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["<Blur>"], Shown());
    }

    [AvaloniaFact]
    public void Click_AnEntry_RunsTheCommandWithTheItem()
    {
        object? received = null;
        var (list, items) = Show(5, new RelayCommand<object>(item => received = item));

        Entries(list)[2].Command!.Execute(Entries(list)[2].CommandParameter);

        Assert.Same(items[2], received);
    }

    [AvaloniaFact]
    public void Add_AnItem_AddsAnEntry()
    {
        var (list, items) = Show(2);

        items.Add(new Item("Entity 3"));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(3, Entries(list).Count);
    }
}
