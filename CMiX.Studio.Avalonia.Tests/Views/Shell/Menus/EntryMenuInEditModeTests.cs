using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Controls.Texts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Menus;

// The menu of an entry never opens while the name of the entry is in the edit mode. This holds for every kind of list.
public class EntryMenuInEditModeTests : IDisposable
{
    public enum EntryKind { SlotList, RepositoryList }

    public static TheoryData<EntryKind> Kinds => [EntryKind.SlotList, EntryKind.RepositoryList];

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private Control FirstEntry(EntryKind kind)
    {
        var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        Control view = kind == EntryKind.SlotList
            ? new ListPrefabSlot { DataContext = manager, EntryMenu = EntryMenuKind.Slot }
            : new ListRepository { DataContext = manager, ItemsSource = manager.ManagerData.Items, EntryMenu = EntryMenuKind.Repository };
        windows.Add(new Window { Content = view, Width = 500, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();
        manager.Edits.AddItem(typeof(Entity));
        Dispatcher.UIThread.RunJobs();
        return view.GetVisualDescendants().OfType<ListBoxItem>().First();
    }

    private static void RequestMenuFrom(Control entry)
    {
        var input = entry.GetVisualDescendants().OfType<TextBox>().First();
        input.RaiseEvent(new ContextRequestedEventArgs { Source = input });
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void ContextRequest_OnTheName_OpensTheMenuOfTheEntry(EntryKind kind)
    {
        var entry = FirstEntry(kind);

        RequestMenuFrom(entry);

        Assert.True(entry.ContextMenu!.IsOpen);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void ContextRequest_WhileTheNameIsEdited_OpensNoMenu(EntryKind kind)
    {
        var entry = FirstEntry(kind);
        entry.GetVisualDescendants().OfType<TextBoxEditable>().First().IsEditing = true;
        Dispatcher.UIThread.RunJobs();

        RequestMenuFrom(entry);

        Assert.Null(entry.ContextMenu);
    }
}
