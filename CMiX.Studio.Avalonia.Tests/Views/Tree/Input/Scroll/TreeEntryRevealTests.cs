// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree.Input.Scroll;

// The scroll of the tree to an entry that a program selects.
public class TreeEntryRevealTests : IDisposable
{
    private const int SelectedLayers = 20;

    private readonly Scene scene;
    private readonly Window window;
    private readonly PanelProjectTree view;
    private int reveals;

    // The window shows only a part of the layers.
    public TreeEntryRevealTests()
    {
        scene = CreateScene([2 * SelectedLayers + 1, 1]);
        scene.NodeA.IsExpanded = true;
        var screen = TreeTestScreen.Show(scene.Tree, 400, 200);
        view = screen.View;
        window = screen.Window;
        view.AddHandler(Control.RequestBringIntoViewEvent, (_, _) => reveals++, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    public void Dispose() => window.Close();

    private ScrollViewer Scroller => view.GetVisualDescendants().OfType<ScrollViewer>().First(scroller => scroller.Name == "scroller");

    [AvaloniaFact]
    public void Select_TwentyEntriesByTheProgram_BringsOnlyTheLastOneIntoView()
    {
        var layers = Scene.LayersOf(scene.NodeA);

        AssertOneRevealOfTheLast(layers[1..(SelectedLayers + 1)]);
        AssertOneRevealOfTheLast(layers[(SelectedLayers + 1)..]);
    }

    [AvaloniaFact]
    public void Select_OneEntryByTheProgram_BringsItIntoView()
    {
        AssertOneRevealOfTheLast([scene.LayerNodeOfA(SelectedLayers)]);
    }

    private void AssertOneRevealOfTheLast(TreeNode[] nodes)
    {
        Assert.False(IsInView(nodes[^1]));
        reveals = 0;

        foreach (var node in nodes)
            scene.Tree.Selection.Select(node, SelectionOrigin.Program);
        TreeTestScreen.Settle(window);

        Assert.Equal(1, reveals);
        Assert.True(IsInView(nodes[^1]));
    }

    private bool IsInView(TreeNode node)
    {
        var entry = view.Entries.EntryOf(node)!;
        TreeTestScreen.Settle(window);
        var top = entry.TranslatePoint(new Point(), Scroller)!.Value.Y;
        return top >= 0 && top + entry.Bounds.Height <= Scroller.Bounds.Height;
    }
}
