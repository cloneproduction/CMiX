using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Lists;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.Popups;
using CMiX.UI.Popups.Frames;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Menus
{
    // The menu of a row in the lists of prefabs. Each kind of list gets its own rows.
    public class ContextMenuPrefabTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (PrefabManager Manager, ListBox List) Show(Control view, PrefabManager manager, int itemCount)
        {
            windows.Add(new Window { Content = view, Width = 500, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();
            for (var i = 0; i < itemCount; i++)
                manager.AddItem(typeof(Entity));
            Dispatcher.UIThread.RunJobs();
            return (manager, view.GetVisualDescendants().OfType<ListBox>().First());
        }

        private (PrefabManager Manager, ListBox List) ShowSlotList(RowMenuKind kind, int itemCount)
        {
            var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
            return Show(new ListPrefabSlot { DataContext = manager, RowMenu = kind }, manager, itemCount);
        }

        private (PrefabManager Manager, ListBox List) ShowRepositoryList(RowMenuKind kind, int itemCount)
        {
            var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
            return Show(new ListRepository { DataContext = manager, ItemsSource = manager.ManagerData.Items, RowMenu = kind }, manager, itemCount);
        }

        private static Control RowAt(ListBox list, int index) => list.ContainerFromIndex(index)!;

        // The right click of a user raises ContextRequested on the row.
        private static List<MenuItem> OpenMenu(Control row)
        {
            row.RaiseEvent(new ContextRequestedEventArgs { Source = row });
            Dispatcher.UIThread.RunJobs();
            return row.ContextMenu!.Items.OfType<MenuItem>().ToList();
        }

        private static object?[] HeadersOf(IEnumerable<MenuItem> rows) => rows.Select(row => row.Header).ToArray();

        private static string NameAt(PrefabManager manager, int index) =>
            ((IPrefab)manager.ManagerData.Items[index]).PrefabService.Name.Value;

        [AvaloniaFact]
        public void SlotMenu_EachRow_HasAnIconOfItsAction()
        {
            CMiX.Studio.Avalonia.Themes.StudioIcons.Register();
            var (_, list) = ShowSlotList(RowMenuKind.Slot, 2);

            var rows = OpenMenu(RowAt(list, 0)).Where(row => row.Header is string text && text.Length > 1 && row.IsVisible).ToList();

            var icons = rows.ToDictionary(row => (string)row.Header!, row => ((CMiX.UI.Controls.Parts.AppIcon)row.Icon!).IconKey);
            Assert.Equal("Duplicate", icons["Duplicate"]);
            Assert.Equal("Rename", icons["Rename"]);
            Assert.Equal("ArrowUp", icons["Move Up"]);
            Assert.Equal("ArrowDown", icons["Move Down"]);
            Assert.Equal("MoveToTop", icons["Move To Top"]);
            Assert.Equal("MoveToBottom", icons["Move To Bottom"]);
            Assert.Equal("Remove", icons["Remove"]);
            Assert.All(icons.Values, key => Assert.True(CMiX.UI.Themes.Icons.Kinds.ContainsKey(key)));
        }

        [AvaloniaFact]
        public void Open_TheSlotMenu_HasTheNameAsTitleAndListsDuplicateRenameMovesAndRemove()
        {
            var (manager, list) = ShowSlotList(RowMenuKind.Slot, 2);

            var rows = OpenMenu(RowAt(list, 0));

            Assert.Equal(NameAt(manager, 0), PopupTitle.GetText(RowAt(list, 0).ContextMenu!));
            Assert.Equal(
                new object[] { "Duplicate", "Rename", "-", "Move Up", "Move Down", "Move To Top", "Move To Bottom", "-", "Remove" },
                HeadersOf(rows));
        }

        [AvaloniaFact]
        public void Open_TheSlotMenu_DisablesTheMovesThatCannotMoveTheItem()
        {
            var (_, list) = ShowSlotList(RowMenuKind.Slot, 3);

            var first = OpenMenu(RowAt(list, 0));
            var middle = OpenMenu(RowAt(list, 1));
            var last = OpenMenu(RowAt(list, 2));

            static bool IsEnabled(List<MenuItem> rows, string header) => rows.Single(row => Equals(row.Header, header)).IsEnabled;

            Assert.False(IsEnabled(first, "Move Up"));
            Assert.False(IsEnabled(first, "Move To Top"));
            Assert.True(IsEnabled(first, "Move Down"));
            Assert.True(IsEnabled(first, "Move To Bottom"));

            Assert.True(IsEnabled(middle, "Move Up"));
            Assert.True(IsEnabled(middle, "Move Down"));

            Assert.True(IsEnabled(last, "Move Up"));
            Assert.False(IsEnabled(last, "Move Down"));
            Assert.False(IsEnabled(last, "Move To Bottom"));
        }

        [AvaloniaFact]
        public void SlotMenu_MoveDown_MovesTheItemOfTheRowAndNotTheSelectedItem()
        {
            var (manager, list) = ShowSlotList(RowMenuKind.Slot, 3);
            var item = manager.ManagerData.Items[0];
            manager.SelectAt(2);

            OpenMenu(RowAt(list, 0)).Single(row => Equals(row.Header, "Move Down"))
                .RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, manager.ManagerData.Items.IndexOf(item));
        }

        [AvaloniaFact]
        public void Open_TheRepositoryMenu_HasTheNameAsTitleAndListsDuplicateRenameAndRemoveEverywhere()
        {
            var (manager, list) = ShowRepositoryList(RowMenuKind.Repository, 2);

            var rows = OpenMenu(RowAt(list, 0));

            Assert.Equal(NameAt(manager, 0), PopupTitle.GetText(RowAt(list, 0).ContextMenu!));
            Assert.Equal(
                new object[] { "Duplicate", "Rename", "-", "Delete Everywhere" },
                HeadersOf(rows));
        }

        [AvaloniaFact]
        public void Show_RowMenuNone_GivesTheRowsNoMenu()
        {
            var (_, slotList) = ShowSlotList(RowMenuKind.None, 1);
            var (_, repositoryList) = ShowRepositoryList(RowMenuKind.None, 1);

            Assert.Null(RowAt(slotList, 0).ContextMenu);
            Assert.Null(RowAt(repositoryList, 0).ContextMenu);
        }

        [AvaloniaFact]
        public void CardMenu_Duplicate_DuplicatesTheLayerOfTheCard()
        {
            var compositions = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var layers = ((Composition)compositions.SelectedItem).LayerManager;
            layers.AddItem(typeof(Layer));
            layers.AddItem(typeof(Layer));
            var view = new CMiX.Studio.Avalonia.Views.Controls.Composable.ListCardComposable { ItemType = typeof(Layer), AddCaption = "Add Layer", DataContext = layers };
            windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
            Dispatcher.UIThread.RunJobs();
            var item = layers.ManagerData.Items[0];
            var card = view.GetVisualDescendants().OfType<CMiX.UI.Controls.Collection.Card>().First();

            OpenMenu(card).Single(menuRow => Equals(menuRow.Header, "Duplicate"))
                .RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(3, layers.ManagerData.Items.Count);
            Assert.Equal(0, layers.ManagerData.Items.IndexOf(item));
            Assert.NotSame(item, layers.ManagerData.Items[1]);
        }

        [AvaloniaFact]
        public void SlotMenu_OfAList_ShowsNoShortcutAndMarksTheTitleOnly()
        {
            var (_, list) = ShowSlotList(RowMenuKind.Slot, 2);

            var rows = OpenMenu(RowAt(list, 0));

            Assert.All(rows, row => Assert.Null(row.InputGesture));
            Assert.False(string.IsNullOrEmpty(PopupTitle.GetText(RowAt(list, 0).ContextMenu!)));
            Assert.DoesNotContain("danger", rows.Single(row => Equals(row.Header, "Remove")).Classes);
            Assert.DoesNotContain("danger", rows.Single(row => Equals(row.Header, "Duplicate")).Classes);
        }
    }
}
