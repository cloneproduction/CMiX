// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Rendering;

public class OutputRulesTests
{
    private readonly OutputRules rules;
    private readonly Project project;
    private readonly Composition root;
    private readonly Composition nested;

    // A root group on output 3 holds a nested group.
    public OutputRulesTests()
    {
        var provider = TestServiceProviderFactory.Create();
        rules = provider.GetRequiredService<OutputRules>();
        project = provider.GetRequiredService<Project>();

        project.CompositionManager.Edits.AddItem(typeof(Composition));
        root = (Composition)project.CompositionManager.SelectedItem;
        root.SelectedOutput.Value = 3;

        root.LayerManager.Edits.AddItem(typeof(Composition));
        nested = (Composition)root.LayerManager.SelectedItem;
    }

    [Fact]
    public void OutputOf_ANestedStack_GivesTheOutputOfItsRootItem()
    {
        Assert.Equal(3, rules.OutputOf(root.LayerManager));
        Assert.Equal(3, rules.OutputOf(nested.LayerManager));
    }

    [Fact]
    public void OutputOf_TheRootStack_GivesZero()
    {
        Assert.Equal(0, rules.OutputOf(project.CompositionManager));
    }

    [Fact]
    public void OutputOf_AUseInAGroup_IgnoresTheOutputOfTheItem()
    {
        var shared = AddSharedItem();

        Assert.Equal(3, rules.OutputOf(shared, root.LayerManager));
    }

    [Fact]
    public void OutputOf_AUseAtTheRoot_GivesTheOutputOfTheItem()
    {
        var shared = AddSharedItem();

        Assert.Equal(5, rules.OutputOf(shared, project.CompositionManager));
    }

    [Fact]
    public void RootItemsAbove_ANestedStack_GivesTheRootGroupOnly()
    {
        Assert.Equal([root], rules.RootItemsAbove(nested.LayerManager));
        Assert.Equal([root], rules.RootItemsAbove(root.LayerManager));
    }

    [Fact]
    public void RootItemsAbove_TheRootStack_GivesNoItem()
    {
        Assert.Empty(rules.RootItemsAbove(project.CompositionManager));
    }

    [Fact]
    public void UsedOutputs_RootItemsOnTwoOneAndZero_GivesOneAndTwo()
    {
        root.SelectedOutput.Value = 2;
        AddRootGroup(1);
        AddRootGroup(0);
        AddRootGroup(2);

        Assert.Equal([1, 2], rules.UsedOutputs(project.CompositionManager));
    }

    [Fact]
    public void FollowsItsGroup_TheRootStack_IsFalse()
    {
        Assert.False(rules.FollowsItsGroup(project.CompositionManager));
        Assert.True(rules.FollowsItsGroup(root.LayerManager));
        Assert.True(rules.FollowsItsGroup(nested.LayerManager));
    }

    [Fact]
    public void OutputAfterMove_ToTheRoot_KeepsTheShownOutput()
    {
        Assert.Equal(3, rules.OutputAfterMove(nested, root.LayerManager, project.CompositionManager));
        Assert.Equal(3, rules.OutputAfterMove(nested, root.LayerManager, project.CompositionManager));
    }

    [Fact]
    public void OutputAfterMove_InsideTheRoot_KeepsTheSelectedOutput()
    {
        Assert.Equal(3, rules.OutputAfterMove(root, project.CompositionManager, project.CompositionManager));
        Assert.Equal(3, rules.OutputAfterMove(root, project.CompositionManager, project.CompositionManager));
    }

    [Fact]
    public void OutputAfterMove_ToTheRootFromOutputZero_GivesOne()
    {
        root.SelectedOutput.Value = 0;

        Assert.Equal(1, rules.OutputAfterMove(nested, root.LayerManager, project.CompositionManager));
        Assert.Equal(1, rules.OutputAfterMoveToTheRoot(root.LayerManager));
    }

    [Fact]
    public void OutputAfterMove_InsideTheRootOnOutputZero_KeepsZero()
    {
        root.SelectedOutput.Value = 0;

        Assert.Equal(0, rules.OutputAfterMove(root, project.CompositionManager, project.CompositionManager));
    }

    [Fact]
    public void OutputAfterMove_IntoAGroup_GivesZero()
    {
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var other = (Composition)project.CompositionManager.SelectedItem;
        other.SelectedOutput.Value = 5;

        Assert.Equal(0, rules.OutputAfterMove(other, project.CompositionManager, root.LayerManager));
        Assert.Equal(0, rules.OutputAfterMove(nested, root.LayerManager, root.LayerManager));

        MoveItem(other, project.CompositionManager, root.LayerManager);

        Assert.Equal(0, rules.OutputAfterMove(other, project.CompositionManager, root.LayerManager));
    }

    [Fact]
    public void OutputAfterMove_IntoAGroupWithAnotherUseAtTheRoot_KeepsTheOutput()
    {
        var shared = AddSharedItem();

        Assert.Equal(5, rules.OutputAfterMove(shared, root.LayerManager, nested.LayerManager));

        MoveItem(shared, root.LayerManager, nested.LayerManager);

        Assert.Equal(5, rules.OutputAfterMove(shared, root.LayerManager, nested.LayerManager));
    }

    private void AddRootGroup(int output)
    {
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        ((Composition)project.CompositionManager.SelectedItem).SelectedOutput.Value = output;
    }

    // A second root group on output 5 that also has a use in the root group.
    private Composition AddSharedItem()
    {
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var shared = (Composition)project.CompositionManager.SelectedItem;
        shared.SelectedOutput.Value = 5;
        root.LayerManager.Collection.InsertItem(shared, 0);
        return shared;
    }

    private static void MoveItem(Composition item, PrefabManager source, PrefabManager target)
    {
        source.Collection.RemoveItem(item);
        target.Collection.InsertItem(item, 0);
    }
}
