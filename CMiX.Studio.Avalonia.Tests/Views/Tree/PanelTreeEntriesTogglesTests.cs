// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree;

// The toggles of an area (ViewSettings) hide kinds of rows. The cursor, the Shift range and the levels move over the shown rows only.
public class PanelTreeEntriesTogglesTests
{
    // The first layer of A holds two entities, a Blur and three modifiers: its rows are the Blur, the entities, then the modifiers.
    private static Scene WithKinds() => CreateScene([2, 1], s => AddKinds(s.Layer));

    private static TreeNode Blur(Scene scene) => scene.LayerNodeOfA(0).Children.Single(node => node.Item is ITextureFilter);

    private static IReadOnlyList<TreeNode> Shown(PanelProjectTree view) => view.Entries.ShownNodes();

    private static Point BlankOf(TreeTestScreen screen, TreeNode node)
    {
        var entry = screen.View.Entries.EntryOf(node)!;
        return entry.TranslatePoint(new Point(entry.Bounds.Width - 100, entry.Bounds.Height / 2), screen.Window)!.Value;
    }

    [AvaloniaFact]
    public void ViewSettings_TwoViewsWithOtherToggles_ShowOtherRowsOfOneTree()
    {
        var scene = WithKinds();
        var (window, first, second) = TreeTestScreen.ShowTwoViews(scene.Tree);

        first.ViewSettings = new TreeViewSettings { ShowsFilters = false };
        second.ViewSettings = new TreeViewSettings { ShowsModifiers = true };
        window.Settle();

        Assert.DoesNotContain(Shown(first), node => node.Item is ITextureFilter or IModifier);
        Assert.Contains(Shown(second), node => node.Item is ITextureFilter);
        Assert.Contains(Shown(second), node => node.Item is IModifier);
        window.Close();
    }

    [AvaloniaFact]
    public void ViewSettings_AToggleChanges_ShowsTheRowsAgain()
    {
        var scene = WithKinds();
        var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
        var settings = new TreeViewSettings();
        screen.View.ViewSettings = settings;
        screen.Settle();
        Assert.DoesNotContain(Shown(screen.View), node => node.Item is IModifier);

        settings.ShowsModifiers = true;
        screen.Settle();

        Assert.Equal(3, Shown(screen.View).Count(node => node.Item is IModifier));
        screen.Window.Close();
    }

    [AvaloniaFact]
    public void ViewSettings_VisibleOnlyAndALayerHides_TakesTheLayerOut()
    {
        var scene = WithKinds();
        var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
        screen.View.ViewSettings = new TreeViewSettings { ShowsVisibleOnly = true };
        screen.Settle();
        Assert.Contains(scene.LayerNodeOfA(1), Shown(screen.View));

        scene.LayerOfA(1).Hidden.Value = true;
        screen.Settle();

        Assert.DoesNotContain(scene.LayerNodeOfA(1), Shown(screen.View));
        screen.Window.Close();
    }

    [AvaloniaFact]
    public void Attach_AgainAfterADetach_RebuildsOneTimeForOneChange()
    {
        var scene = WithKinds();
        var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
        var before = new TreeViewSettings();
        var after = new TreeViewSettings();
        screen.View.ViewSettings = before;
        screen.Settle();

        screen.Window.Content = null;
        screen.Settle();
        screen.View.ViewSettings = after;
        screen.Window.Content = screen.View;
        screen.Settle();
        var rebuilds = 0;
        screen.View.Entries.Rebuilt += (_, _) => rebuilds++;

        scene.LayerNodeOfA(0).IsExpanded = false;
        screen.Settle();
        Assert.Equal(1, rebuilds);

        after.ShowsModifiers = true;
        screen.Settle();
        Assert.Equal(2, rebuilds);

        before.ShowsModifiers = true;
        screen.Settle();
        Assert.Equal(2, rebuilds);
        screen.Window.Close();
    }

    [AvaloniaFact]
    public void ArrowDown_OnALayerWithHiddenRows_MovesTheCursorToTheNextShownRow()
    {
        var scene = WithKinds();
        var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
        screen.View.ViewSettings = new TreeViewSettings { ShowsFilters = false };
        screen.Settle();
        var layer = scene.LayerNodeOfA(0);
        scene.Tree.Selection.CursorNode = layer;
        screen.View.Entries.EntryOf(layer)!.Focus();
        screen.Settle();

        screen.Window.Press(PhysicalKey.ArrowDown);

        Assert.Same(scene.Rows<EntitiesGroup>(0)[0], scene.Tree.Selection.CursorNode);
        screen.Window.Close();
    }

    [AvaloniaFact]
    public void Click_ShiftOverHiddenRows_SelectsOnlyTheShownRows()
    {
        var scene = WithKinds();
        var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
        screen.View.ViewSettings = new TreeViewSettings { ShowsFilters = false };
        screen.Settle();

        screen.Window.Click(BlankOf(screen, scene.LayerNodeOfA(0)));
        screen.Window.Click(BlankOf(screen, scene.LayerNodeOfA(1)), modifiers: RawInputModifiers.Shift);

        Assert.Contains(scene.LayerNodeOfA(1), scene.Tree.Selection.SelectedNodes);
        Assert.Contains(scene.Rows<EntitiesGroup>(0)[0], scene.Tree.Selection.SelectedNodes);
        Assert.DoesNotContain(Blur(scene), scene.Tree.Selection.SelectedNodes);
        Assert.DoesNotContain(scene.Tree.Selection.SelectedNodes, node => node.Item is IModifier);
        screen.Window.Close();
    }

    // With no filter, no modifier and no entity shown, the first layer shows nothing under it.
    // So the deepest open level of the shown rows is the group, and the first layer keeps its open state.
    [AvaloniaFact]
    public void CloseLevel_WithHiddenRows_ClosesTheDeepestShownLevel()
    {
        var scene = WithKinds();
        var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
        screen.View.ViewSettings = new TreeViewSettings { ShowsFilters = false, ShowsEntities = false };
        screen.Settle();
        var layer = scene.LayerNodeOfA(0);
        Assert.True(layer.IsExpanded);

        scene.Tree.OpenCommands.CloseLevel();
        screen.Settle();

        Assert.False(scene.NodeA.IsExpanded);
        Assert.True(layer.IsExpanded);
        screen.Window.Close();
    }

    [AvaloniaFact]
    public void OpenLevel_AClosedRowWithOnlyHiddenRowsUnderIt_KeepsItClosed()
    {
        var scene = WithKinds();
        var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
        screen.View.ViewSettings = new TreeViewSettings { ShowsFilters = false, ShowsEntities = false };
        var row = scene.LayerNodeOfA(0);
        row.IsExpanded = false;
        screen.Settle();

        scene.Tree.OpenCommands.OpenLevel();
        screen.Settle();

        Assert.False(row.IsExpanded);
        screen.Window.Close();
    }
}
