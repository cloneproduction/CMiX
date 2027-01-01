using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Menus;

// The menu of an entry in the lists of prefabs. Each kind of list gets its own entries.
public class ContextMenuPrefabTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (PrefabManager Manager, ListBox List) Show(Control view, PrefabManager manager, int itemCount)
    {
        windows.Add(new Window { Content = view, Width = 500, Height = 800 }).Show();
        Dispatcher.UIThread.RunJobs();
        for (var i = 0; i < itemCount; i++)
            manager.Edits.AddItem(typeof(Entity));
        Dispatcher.UIThread.RunJobs();
        return (manager, view.GetVisualDescendants().OfType<ListBox>().First());
    }

    private (PrefabManager Manager, ListBox List) ShowSlotList(EntryMenuKind kind, int itemCount)
    {
        var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        return Show(new ListPrefabSlot { DataContext = manager, EntryMenu = kind }, manager, itemCount);
    }

    private (PrefabManager Manager, ListBox List) ShowRepositoryList(EntryMenuKind kind, int itemCount)
    {
        var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        return Show(new ListRepository { DataContext = manager, ItemsSource = manager.ManagerData.Items, EntryMenu = kind }, manager, itemCount);
    }

    private static Control EntryAt(ListBox list, int index) => list.ContainerFromIndex(index)!;

    // The right click of a user raises ContextRequested on the entry.
    private static List<MenuItem> OpenMenu(Control entry)
    {
        entry.RaiseEvent(new ContextRequestedEventArgs { Source = entry });
        Dispatcher.UIThread.RunJobs();
        return entry.ContextMenu!.Items.OfType<MenuItem>().ToList();
    }

    private static object?[] HeadersOf(IEnumerable<MenuItem> entries) => entries.Select(entry => entry.Header).ToArray();

    private static string NameAt(PrefabManager manager, int index) =>
        ((IPrefab)manager.ManagerData.Items[index]).Name.Value;

    [AvaloniaFact]
    public void SlotMenu_EachEntry_HasAnIconOfItsAction()
    {
        CMiX.Studio.Avalonia.Shell.Themes.StudioIcons.Register();
        var (_, list) = ShowSlotList(EntryMenuKind.Slot, 2);

        var entries = OpenMenu(EntryAt(list, 0)).Where(entry => entry.Header is string text && text.Length > 1 && entry.IsVisible).ToList();

        var icons = entries.ToDictionary(entry => (string)entry.Header!, entry => ((CMiX.UI.Controls.Parts.AppIcon)entry.Icon!).IconKey);
        Assert.Equal("Duplicate", icons["Duplicate"]);
        Assert.Equal("Rename", icons["Rename"]);
        Assert.Equal("ArrowUp", icons["Move Up"]);
        Assert.Equal("ArrowDown", icons["Move Down"]);
        Assert.Equal("MoveToTop", icons["Move to Top"]);
        Assert.Equal("MoveToBottom", icons["Move to Bottom"]);
        Assert.Equal("Remove", icons["Remove"]);
        Assert.All(icons.Values, key => Assert.True(CMiX.UI.Themes.Icons.Kinds.ContainsKey(key)));
    }

    [AvaloniaFact]
    public void Open_TheSlotMenu_HasTheNameAsTitleAndListsDuplicateRenameMovesAndRemove()
    {
        var (manager, list) = ShowSlotList(EntryMenuKind.Slot, 2);

        var entries = OpenMenu(EntryAt(list, 0));

        Assert.Equal(NameAt(manager, 0), PopupTitle.GetText(EntryAt(list, 0).ContextMenu!));
        Assert.Equal(
            ["Duplicate", "Rename", "-", "Move Up", "Move Down", "Move to Top", "Move to Bottom", "-", "Remove"],
            HeadersOf(entries));
    }

    [AvaloniaFact]
    public void Open_TheSlotMenuInChinese_HasTheShownNameAsTitle()
    {
        var (manager, list) = ShowSlotList(EntryMenuKind.Slot, 2);
        ((IPrefab)manager.ManagerData.Items[0]).Name.Value = "Entity.001";
        ((IPrefab)manager.ManagerData.Items[1]).Name.Value = "Light";

        LanguageScope.RunInChinese(() =>
        {
            OpenMenu(EntryAt(list, 0));
            Assert.Equal("实体.001", PopupTitle.GetText(EntryAt(list, 0).ContextMenu!));

            OpenMenu(EntryAt(list, 1));
            Assert.Equal("Light", PopupTitle.GetText(EntryAt(list, 1).ContextMenu!));
        });
    }

    [AvaloniaFact]
    public void Open_TheSlotMenu_DisablesTheMovesThatCannotMoveTheItem()
    {
        var (_, list) = ShowSlotList(EntryMenuKind.Slot, 3);

        var first = OpenMenu(EntryAt(list, 0));
        var middle = OpenMenu(EntryAt(list, 1));
        var last = OpenMenu(EntryAt(list, 2));

        static bool IsEnabled(List<MenuItem> entries, string header) => entries.Single(entry => Equals(entry.Header, header)).IsEffectivelyEnabled;

        Assert.False(IsEnabled(first, "Move Up"));
        Assert.False(IsEnabled(first, "Move to Top"));
        Assert.True(IsEnabled(first, "Move Down"));
        Assert.True(IsEnabled(first, "Move to Bottom"));

        Assert.True(IsEnabled(middle, "Move Up"));
        Assert.True(IsEnabled(middle, "Move Down"));

        Assert.True(IsEnabled(last, "Move Up"));
        Assert.False(IsEnabled(last, "Move Down"));
        Assert.False(IsEnabled(last, "Move to Bottom"));
    }

    [AvaloniaFact]
    public void Create_TargetIsNull_GreysDuplicate()
    {
        var (manager, list) = ShowSlotList(EntryMenuKind.None, 1);
        var entry = EntryAt(list, 0);
        var menu = ContextMenuPrefab.Create(entry, EntryMenuKind.Slot, () => null, () => "Owner", null, null, null);
        entry.ContextMenu = menu;
        menu.Open(entry);
        Dispatcher.UIThread.RunJobs();
        var duplicate = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Duplicate"));

        duplicate.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.False(duplicate.IsEffectivelyEnabled);
        Assert.Single(manager.ManagerData.Items);
        menu.Close();
    }

    [AvaloniaFact]
    public void SlotMenu_MoveDown_MovesTheItemOfTheEntryAndNotTheSelectedItem()
    {
        var (manager, list) = ShowSlotList(EntryMenuKind.Slot, 3);
        var item = manager.ManagerData.Items[0];
        manager.SelectAt(2);

        OpenMenu(EntryAt(list, 0)).Single(entry => Equals(entry.Header, "Move Down"))
            .RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, manager.ManagerData.Items.IndexOf(item));
    }

    [AvaloniaFact]
    public void Open_TheRepositoryMenu_HasTheNameAsTitleAndListsDuplicateRenameAndRemoveEverywhere()
    {
        var (manager, list) = ShowRepositoryList(EntryMenuKind.Repository, 2);

        var entries = OpenMenu(EntryAt(list, 0));

        Assert.Equal(NameAt(manager, 0), PopupTitle.GetText(EntryAt(list, 0).ContextMenu!));
        Assert.Equal(
            ["Duplicate", "Rename", "-", "Delete Everywhere"],
            HeadersOf(entries));
    }

    private static readonly Dictionary<string, string> Chinese = new()
    {
        ["Duplicate"] = "复制副本",
        ["Rename"] = "重命名",
        ["Move Up"] = "上移",
        ["Move Down"] = "下移",
        ["Move to Top"] = "移到顶部",
        ["Move to Bottom"] = "移到底部",
        ["Remove"] = "移除",
        ["Delete"] = "删除",
        ["Delete Everywhere"] = "从所有位置删除",
        ["Light"] = "灯光",
    };

    [AvaloniaTheory]
    [InlineData(EntryMenuKind.Slot, "移除")]
    [InlineData(EntryMenuKind.Composable, "删除")]
    public void Open_InChinese_ShowsTheChineseWords(EntryMenuKind kind, string remove)
    {
        var (_, list) = ShowSlotList(kind, 2);

        LanguageScope.Run(Chinese, () => Assert.Equal(
            ["复制副本", "重命名", "-", "上移", "下移", "移到顶部", "移到底部", "-", remove],
            HeadersOf(OpenMenu(EntryAt(list, 0)))));
    }

    [AvaloniaFact]
    public void Open_TheRepositoryMenuInChinese_ShowsTheChineseWords()
    {
        var (_, list) = ShowRepositoryList(EntryMenuKind.Repository, 2);

        LanguageScope.Run(Chinese, () => Assert.Equal(
            ["复制副本", "重命名", "-", "从所有位置删除"],
            HeadersOf(OpenMenu(EntryAt(list, 0)))));
    }

    [AvaloniaFact]
    public void Open_InChinese_KeepsTheIdsAndTheIconKeys()
    {
        var (_, list) = ShowSlotList(EntryMenuKind.Composable, 2);

        LanguageScope.Run(Chinese, () =>
        {
            var entries = OpenMenu(EntryAt(list, 0)).Where(entry => MenuAnchor.GetId(entry) is not null).ToList();
            Assert.Equal(
                [ShortcutCommands.ListDuplicate, ShortcutCommands.ListRename, ShortcutCommands.ListMoveUp, ShortcutCommands.ListMoveDown,
                    ShortcutCommands.ListMoveToTop, ShortcutCommands.ListMoveToBottom, ShortcutCommands.ListRemove],
                entries.Select(entry => MenuAnchor.GetId(entry)!));
            Assert.Equal(
                ["Duplicate", "Rename", "ArrowUp", "ArrowDown", "MoveToTop", "MoveToBottom", "Remove"],
                entries.Select(entry => ((CMiX.UI.Controls.Parts.AppIcon)entry.Icon!).IconKey!));
        });
    }

    [AvaloniaFact]
    public void Open_InChineseOnAnItemWithANameOfTheUser_KeepsTheName()
    {
        var (manager, list) = ShowSlotList(EntryMenuKind.Slot, 1);
        ((IPrefab)manager.ManagerData.Items[0]).Name.Value = "Light";

        LanguageScope.Run(Chinese, () =>
        {
            OpenMenu(EntryAt(list, 0));
            Assert.Equal("Light", PopupTitle.GetText(EntryAt(list, 0).ContextMenu!));
        });
    }

    [AvaloniaFact]
    public void Show_EntryMenuNone_GivesTheEntriesNoMenu()
    {
        var (_, slotList) = ShowSlotList(EntryMenuKind.None, 1);
        var (_, repositoryList) = ShowRepositoryList(EntryMenuKind.None, 1);

        Assert.Null(EntryAt(slotList, 0).ContextMenu);
        Assert.Null(EntryAt(repositoryList, 0).ContextMenu);
    }

    [AvaloniaFact]
    public void SlotMenu_OfAList_ShowsNoShortcutAndMarksTheTitleOnly()
    {
        var (_, list) = ShowSlotList(EntryMenuKind.Slot, 2);

        var entries = OpenMenu(EntryAt(list, 0));

        Assert.All(entries, entry => Assert.Null(entry.InputGesture));
        Assert.False(string.IsNullOrEmpty(PopupTitle.GetText(EntryAt(list, 0).ContextMenu!)));
        Assert.DoesNotContain("danger", entries.Single(entry => Equals(entry.Header, "Remove")).Classes);
        Assert.DoesNotContain("danger", entries.Single(entry => Equals(entry.Header, "Duplicate")).Classes);
    }
}
