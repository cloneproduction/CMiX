using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Prefabs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Prefabs;

// The duplicate, move up, move down and remove buttons of the slot are enabled only when they can act on the selected item.
public class ListPrefabSlotItemButtonsTests : IDisposable
{
    private const string Duplicate = "duplicateButton";
    private const string MoveUp = "moveUpButton";
    private const string MoveDown = "moveDownButton";
    private const string Remove = "removeButton";

    private static readonly string[] ButtonNames = [Duplicate, MoveUp, MoveDown, Remove];

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (ListPrefabSlot View, PrefabManager Manager) Show()
    {
        var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        var view = new ListPrefabSlot { DataContext = manager };
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();
        return (view, manager);
    }

    private (ListPrefabSlot View, PrefabManager Manager) ShowThreeItemsWithTheSelectionOn(int index)
    {
        var (view, manager) = Show();
        for (var i = 0; i < 3; i++)
            manager.Edits.AddItem(typeof(Entity));
        manager.SelectAt(index);
        Dispatcher.UIThread.RunJobs();
        return (view, manager);
    }

    private static List<string> EnabledButtons(ListPrefabSlot view) =>
        ButtonNames.Where(name => view.FindControl<Button>(name)!.IsEffectivelyEnabled).ToList();

    private static void Press(ListPrefabSlot view, string name)
    {
        var button = view.FindControl<Button>(name)!;
        button.Command!.Execute(button.CommandParameter);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Show_AnEmptySlot_DisablesTheFourButtons()
    {
        var (view, _) = Show();

        Assert.Empty(EnabledButtons(view));
    }

    [AvaloniaFact]
    public void AddItem_ToAnEmptySlot_EnablesOnlyDuplicateAndRemove()
    {
        var (view, manager) = Show();

        manager.Edits.AddItem(typeof(Entity));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([Duplicate, Remove], EnabledButtons(view));
    }

    [AvaloniaFact]
    public void RemoveItem_TheLastItemOfASlot_DisablesTheButtonsAgain()
    {
        var (view, manager) = Show();
        manager.Edits.AddItem(typeof(Entity));
        Dispatcher.UIThread.RunJobs();

        manager.Edits.RemoveItem(manager.ManagerData.Items[0]);
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(EnabledButtons(view));
    }

    [AvaloniaFact]
    public void SelectAt_TheFirstOfThreeItems_DisablesOnlyMoveUp()
    {
        var (view, _) = ShowThreeItemsWithTheSelectionOn(0);

        Assert.Equal([Duplicate, MoveDown, Remove], EnabledButtons(view));
    }

    [AvaloniaFact]
    public void SelectAt_TheMiddleOfThreeItems_EnablesTheFourButtons()
    {
        var (view, _) = ShowThreeItemsWithTheSelectionOn(1);

        Assert.Equal(ButtonNames, EnabledButtons(view));
    }

    [AvaloniaFact]
    public void SelectAt_TheLastOfThreeItems_DisablesOnlyMoveDown()
    {
        var (view, _) = ShowThreeItemsWithTheSelectionOn(2);

        Assert.Equal([Duplicate, MoveUp, Remove], EnabledButtons(view));
    }

    [AvaloniaFact]
    public void ClearSelection_OfThreeItems_DisablesTheFourButtons()
    {
        var (view, manager) = ShowThreeItemsWithTheSelectionOn(1);

        manager.ClearSelection();
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(EnabledButtons(view));
    }

    [AvaloniaFact]
    public void MoveItemDownCommand_OnTheFirstItemTwice_FollowsTheItemToTheEnd()
    {
        var (view, manager) = ShowThreeItemsWithTheSelectionOn(0);
        var item = manager.SelectedItem;

        Press(view, MoveDown);
        var inTheMiddle = EnabledButtons(view);
        Press(view, MoveDown);

        Assert.Equal(ButtonNames, inTheMiddle);
        Assert.Equal([Duplicate, MoveUp, Remove], EnabledButtons(view));
        Assert.Same(item, manager.SelectedItem);
        Assert.Same(item, manager.ManagerData.Items[2]);
    }

    [AvaloniaFact]
    public void MoveItemUpCommand_OnTheLastItemTwice_FollowsTheItemToTheStart()
    {
        var (view, manager) = ShowThreeItemsWithTheSelectionOn(2);
        var item = manager.SelectedItem;

        Press(view, MoveUp);
        var inTheMiddle = EnabledButtons(view);
        Press(view, MoveUp);

        Assert.Equal(ButtonNames, inTheMiddle);
        Assert.Equal([Duplicate, MoveDown, Remove], EnabledButtons(view));
        Assert.Same(item, manager.SelectedItem);
        Assert.Same(item, manager.ManagerData.Items[0]);
    }

    [AvaloniaFact]
    public void MoveItemDownCommand_ThenUndo_PutsTheStateOfTheButtonsBack()
    {
        var (view, manager) = ShowThreeItemsWithTheSelectionOn(1);

        Press(view, MoveDown);
        var atTheEnd = EnabledButtons(view);
        manager.Transactions.Undo();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([Duplicate, MoveUp, Remove], atTheEnd);
        Assert.Equal(ButtonNames, EnabledButtons(view));
    }
}
