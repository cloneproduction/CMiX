// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Prefabs;

public class ListCommandsTests
{
    private readonly IServiceProvider provider = TestServiceProviderFactory.Create();
    private readonly PrefabManager list;
    private readonly ListCommands commands;

    public ListCommandsTests()
    {
        list = provider.GetRequiredService<PrefabManager>();
        commands = new ListCommands(list);
    }

    private UndoManager Undo => provider.GetRequiredService<UndoManager>();

    private static IControl[] AddEntities(PrefabManager target, int count)
    {
        for (var i = 0; i < count; i++)
            target.Edits.AddItem(typeof(Entity));

        return target.ManagerData.Items.ToArray();
    }

    private IControl ItemOfAnotherList() => AddEntities(provider.GetRequiredService<PrefabManager>(), 1)[0];

    [Fact]
    public void RemoveItem_AnItemOfTheList_RemovesIt()
    {
        var items = AddEntities(list, 2);

        Assert.True(commands.RemoveItemCommand.CanExecute(items[0]));
        commands.RemoveItemCommand.Execute(items[0]);

        Assert.Equal([items[1]], list.ManagerData.Items);
    }

    [Fact]
    public void RemoveItem_AnItemOfAnotherListOrNoItem_CannotRun()
    {
        AddEntities(list, 1);

        Assert.False(commands.RemoveItemCommand.CanExecute(ItemOfAnotherList()));
        Assert.False(commands.RemoveItemCommand.CanExecute(null));
    }

    [Fact]
    public void MoveItemUp_EachItem_CannotRunOnTheFirstOne()
    {
        var items = AddEntities(list, 3);

        Assert.Equal([false, true, true], items.Select(item => commands.MoveItemUpCommand.CanExecute(item)));
        Assert.False(commands.MoveItemUpCommand.CanExecute(null));
    }

    [Fact]
    public void MoveItemUp_TheLastItem_PutsItBeforeTheOther()
    {
        var items = AddEntities(list, 2);

        commands.MoveItemUpCommand.Execute(items[1]);

        Assert.Equal([items[1], items[0]], list.ManagerData.Items);
    }

    [Fact]
    public void MoveItemDown_EachItem_CannotRunOnTheLastOne()
    {
        var items = AddEntities(list, 3);

        Assert.Equal([true, true, false], items.Select(item => commands.MoveItemDownCommand.CanExecute(item)));
        Assert.False(commands.MoveItemDownCommand.CanExecute(null));
    }

    [Fact]
    public void MoveItemDown_TheFirstItem_PutsItAfterTheOther()
    {
        var items = AddEntities(list, 2);

        commands.MoveItemDownCommand.Execute(items[0]);

        Assert.Equal([items[1], items[0]], list.ManagerData.Items);
    }

    [Fact]
    public void DuplicateItem_AnItem_PutsTheCopyAfterIt()
    {
        var items = AddEntities(list, 2);

        Assert.True(commands.DuplicateItemCommand.CanExecute(items[0]));
        commands.DuplicateItemCommand.Execute(items[0]);

        Assert.Equal(3, list.ManagerData.Items.Count);
        Assert.Same(items[0], list.ManagerData.Items[0]);
        Assert.Same(items[1], list.ManagerData.Items[2]);
    }

    [Fact]
    public void DuplicateItem_NoItem_CannotRun()
    {
        Assert.False(commands.DuplicateItemCommand.CanExecute(null));
    }

    [Fact]
    public void RemoveEverywhere_NoItem_RemovesTheSelectedItemFromEveryList()
    {
        var items = AddEntities(list, 2);
        var other = provider.GetRequiredService<PrefabManager>();
        other.Edits.AddExistingItem(items[1]);

        commands.RemoveEverywhereCommand.Execute(null);

        Assert.Equal([items[0]], list.ManagerData.Items);
        Assert.Empty(other.ManagerData.Items);
    }

    [Fact]
    public void AddExistingItem_AnItemOfAnotherList_AddsAndSelectsIt()
    {
        AddEntities(list, 1);
        var item = ItemOfAnotherList();

        commands.AddExistingItemCommand.Execute(item);

        Assert.Contains(item, list.ManagerData.Items);
        Assert.Same(item, list.SelectedItem);
    }

    [Fact]
    public void AddItem_AType_AddsOneItemAsOneUndoStep()
    {
        Undo.Clear();

        commands.AddItemCommand.Execute(typeof(Entity));

        Assert.IsType<Entity>(Assert.Single(list.ManagerData.Items));
        Undo.Undo();
        Assert.Empty(list.ManagerData.Items);
        Assert.False(Undo.CanUndo);
    }

    [Fact]
    public void ClearSelection_ASelectedItem_SelectsNothing()
    {
        AddEntities(list, 1);

        commands.ClearSelectionCommand.Execute(null);

        Assert.Null(list.SelectedItem);
    }

    [Theory]
    [InlineData(ListAction.RemoveItem)]
    [InlineData(ListAction.DuplicateItem)]
    [InlineData(ListAction.MoveItemUp)]
    [InlineData(ListAction.MoveItemDown)]
    public void CanExecuteChanged_AChangeOfTheList_AsksAgain(ListAction action)
    {
        var items = AddEntities(list, 3);
        var raised = 0;
        commands.Of(action).CanExecuteChanged += (_, _) => raised++;

        AssertAsksAgain(() => list.SelectAt(0));
        AssertAsksAgain(() => list.Edits.AddItem(typeof(Entity)));
        AssertAsksAgain(() => list.Edits.RemoveItem(items[1]));
        AssertAsksAgain(() => list.Edits.MoveItemDown(items[0]));

        void AssertAsksAgain(Action change)
        {
            raised = 0;
            change();
            Assert.True(raised > 0);
        }
    }

    [Fact]
    public void CanExecuteChanged_ANewSelection_ComesAfterTheListTellsItsSelectedItem()
    {
        AddEntities(list, 2);
        var order = new List<string>();
        list.PropertyChanged += (_, e) => order.Add(e.PropertyName!);
        commands.RemoveItemCommand.CanExecuteChanged += (_, _) => order.Add("Asks again");

        list.SelectAt(0);

        Assert.Equal([nameof(PrefabManager.SelectedItem), "Asks again"], order);
    }

    [Fact]
    public void Of_EachAction_GivesTheCommandOfThatName()
    {
        foreach (var action in Enum.GetValues<ListAction>())
            Assert.Same(typeof(ListCommands).GetProperty($"{action}Command")!.GetValue(commands), commands.Of(action));
    }
}
