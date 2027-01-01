// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Menus;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// Ctrl+G and the entry Group of the menu put the selected rows into a new group at the place of the active row.
// A selection that cannot go into one group greys the entry, and the key writes one line to the Log.
public class ProjectTreeGroupItemsTests
{
    // The active row is the row that joins the selection last.
    private static void SelectRows(ProjectTree tree, params TreeNode[] rows)
    {
        tree.Selection.SelectedNode = rows[0];
        foreach (var row in rows.Skip(1))
            tree.Selection.AddToSelection(row);
    }

    private static TreeFixtures.Scene ThreeGroups()
    {
        var scene = TreeFixtures.CreateScene([1, 1, 1]);
        scene.Tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true });
        return scene;
    }

    private static MenuAction GroupEntryOf(ProjectTree tree) =>
        EntryMenuActions.Of(EntryMenuKind.Composable, new EntryMenuContext(null, null, null) { GroupItems = tree.ItemCommands.GroupItemsCommand })
            .OfType<MenuAction>()
            .Single(action => action.Id == ShortcutCommands.TreeGroup);

    [AvaloniaFact]
    public void GroupItemsByKey_TwoGroupsAtTheRoot_PutsThemIntoANewGroupAtTheActiveRow()
    {
        var scene = ThreeGroups();
        var root = scene.Project.CompositionManager.ManagerData.Items;
        var (a, b, c) = (root[0], root[1], root[2]);

        for (var i = 0; i < 2; i++)
        {
            SelectRows(scene.Tree, scene.Tree.CompositionNodes()[0], scene.Tree.CompositionNodes()[2]);
            Assert.True(GroupEntryOf(scene.Tree).CanRun);
            scene.ClearUndo();

            scene.Tree.ItemCommands.GroupItemsByKeyCommand.Execute(null);

            var group = Assert.IsType<Composition>(root[1]);
            Assert.Equal(new IControl[] { b, group }, root);
            Assert.Equal(new IControl[] { a, c }, group.LayerManager.ManagerData.Items);
            Assert.Same(group, scene.Tree.Selection.SelectedNode!.Item);
            Assert.Equal(1, scene.Undo.StepCount);

            scene.Undo.Undo();
            Assert.Equal(new IControl[] { a, b, c }, root);
        }
    }

    [AvaloniaFact]
    public void GroupItemsByKey_RowsOfTwoStacks_GreysTheEntryAndWritesOneLine()
    {
        var scene = ThreeGroups();
        SelectRows(scene.Tree, scene.Tree.CompositionNodes()[1], scene.LayerNodeOfA(0));

        AssertRefused(scene, GroupItemsRules.TwoStacksText);
    }

    [AvaloniaFact]
    public void GroupItemsByKey_AnEntityWithAScene_GreysTheEntryAndWritesOneLine()
    {
        var scene = ThreeGroups();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = scene.LayerNode.Children.Single(row => row.Item is Entity);
        SelectRows(scene.Tree, scene.LayerNode, entity);

        AssertRefused(scene, GroupItemsRules.NotInAStackText);
    }

    [AvaloniaFact]
    public void CannotLeaveText_InChinese_KeepsTheNameOfTheItem()
    {
        LanguageScope.RunInChinese(() =>
            Assert.Equal("无法编组：\"Light\"与其堆栈中的其他场景共用条目，因此不能离开该堆栈。", GroupItemsRules.CannotLeaveText("Light")));
    }

    [AvaloniaFact]
    public void GroupItemsByKey_ASceneThatSharesAnEntity_GreysTheEntryAndWritesOneLine()
    {
        var scene = TreeFixtures.CreateScene([2]);
        scene.Tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true });
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem((IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0]);
        SelectRows(scene.Tree, scene.LayerNodeOfA(0));

        AssertRefused(scene, GroupItemsRules.CannotLeaveText(scene.LayerOfA(0).Name.Value));
    }

    [AvaloniaFact]
    public void RefusalOf_ASceneWithItsDefaultNameInChinese_NamesTheSceneInChinese()
    {
        var scene = TreeFixtures.CreateScene([2]);
        scene.LayerOfA(0).Name.Value = "Scene.001";
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem((IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0]);
        var row = scene.LayerNodeOfA(0);

        LanguageScope.RunInChinese(() =>
            Assert.Equal(GroupItemsRules.CannotLeaveText("场景.001"), GroupItemsRules.RefusalOf([row], row)));
        Assert.Equal(GroupItemsRules.CannotLeaveText("Scene.001"), GroupItemsRules.RefusalOf([row], row));
    }

    // Each press of the key leaves the tree as it was and writes the same line, so the Log counts it.
    private static void AssertRefused(TreeFixtures.Scene scene, string text)
    {
        var log = scene.Provider.GetRequiredService<Log>();
        var before = Snapshot(scene.Project.CompositionManager.ManagerData.Items);
        scene.ClearUndo();
        Assert.False(GroupEntryOf(scene.Tree).CanRun);
        Assert.False(scene.Tree.ItemCommands.GroupItemsCommand.CanExecute(null));

        for (var press = 1; press <= 2; press++)
        {
            scene.Tree.ItemCommands.GroupItemsByKeyCommand.Execute(null);

            var entry = Assert.Single(log.All);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(text, entry.Text);
            Assert.Equal(press, entry.Count);
        }

        Assert.Equal(before, Snapshot(scene.Project.CompositionManager.ManagerData.Items));
        Assert.Equal(0, scene.Undo.StepCount);
    }

    // The items of the root stack and of each stack under it.
    private static IControl[] Snapshot(IEnumerable<IControl> stack) =>
        stack.SelectMany(item => item is Composition group ? [item, .. Snapshot(group.LayerManager.ManagerData.Items)] : new[] { item }).ToArray();
}
