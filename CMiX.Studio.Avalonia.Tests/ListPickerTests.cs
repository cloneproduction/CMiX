using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Pickers;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The list of entries in a popup. A long list scrolls inside the popup and does not leave the screen.
    public class ListPickerTests : IDisposable
    {
        private sealed record Item(string Name);

        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static double Token(string key) => System.Convert.ToDouble(Application.Current!.FindResource(key)!);

        private (ListPicker List, ObservableCollection<Item> Items) Show(int count, ICommand? command = null)
        {
            var items = new ObservableCollection<Item>(Enumerable.Range(1, count).Select(i => new Item($"Entity {i}")));
            var list = new ListPicker { ItemsSource = items, TextPath = nameof(Item.Name), ItemCommand = command, Width = 200 };
            windows.Add(new Window { Content = list, Width = 400, Height = 1000 }).Show();
            Dispatcher.UIThread.RunJobs();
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

            Assert.Equal(new object[] { "Entity 1", "Entity 2" }, Entries(list).Select(entry => entry.Content).ToArray());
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
}
