// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Composition = CMiX.Core.Compositing.Composition;
using Echo = CMiX.Core.Texturing.Filters.Echo;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree;

// The keys of the tree move the cursor and the focus, open the add panel and run the Tree keys of the main window.
// The arrow keys move the cursor only. The key bindings come from the shortcut map.
public class TreeKeysTests : IDisposable
{
    public enum Start
    {
        OpenLayer,
        ClosedLayer,
        FirstChild
    }

    private readonly Scene scene = CreateScene([2], s => AddKinds(s.Layer));
    private Window? window;
    private PanelProjectTree? newView;
    private readonly TestWindows windows = new();

    public void Dispose()
    {
        foreach (var view in window?.GetVisualDescendants().OfType<PanelProjectTree>() ?? [])
            view.MenuAddPanel.Close();
        window?.Close();
        windows.Dispose();
    }

    private ProjectTree Tree => scene.Tree;

    private TreeNode Composition => scene.NodeA;

    private TreeNode Layer => scene.LayerNodeOfA(0);

    // The filter of the first layer, its first row.
    private TreeNode FirstChild => Layer.Children[0];

    private EntryTree EntryOf(TreeNode node) => Assert.IsType<EntryTree>(newView!.Entries.EntryOf(node));

    private IInputElement? Focused() => window!.FocusManager!.GetFocusedElement();

    // Every card is closed but the path to the rows of the first layer. The composition is selected, the cursor is on the start entry.
    private void Begin(Start start)
    {
        (window, newView) = TreeTestScreen.Show(Tree, 900, 900);
        foreach (var node in TreeTestScreen.All(Tree.Roots))
            node.IsExpanded = false;
        foreach (var parent in TreeWalk.ParentsOf(FirstChild))
            parent.IsExpanded = true;
        Layer.IsExpanded = start != Start.ClosedLayer;
        Tree.Selection.SelectedNode = Composition;
        Tree.Inspector.Inspect(null);
        Tree.Selection.CursorNode = start == Start.FirstChild ? FirstChild : Layer;
        window.Settle();
    }

    public enum Entry
    {
        Composition,
        Layer,
        FirstChild,
        SecondChild,
        None
    }

    private TreeNode? NodeOf(Entry entry) => entry switch
    {
        Entry.Composition => Composition,
        Entry.Layer => Layer,
        Entry.FirstChild => FirstChild,
        Entry.SecondChild => Layer.Children[1],
        _ => null
    };

    // The state after a key: the cursor, the selection, the inspected entry and whether the layer is open. The rest stays open.
    [AvaloniaTheory]
    [InlineData(Start.OpenLayer, PhysicalKey.ArrowUp, Entry.Composition, Entry.Composition, Entry.None, true)]
    [InlineData(Start.OpenLayer, PhysicalKey.ArrowDown, Entry.FirstChild, Entry.Composition, Entry.None, true)]
    [InlineData(Start.OpenLayer, PhysicalKey.ArrowLeft, Entry.Layer, Entry.Composition, Entry.None, false)]
    [InlineData(Start.OpenLayer, PhysicalKey.ArrowRight, Entry.FirstChild, Entry.Composition, Entry.None, true)]
    [InlineData(Start.OpenLayer, PhysicalKey.Home, Entry.Composition, Entry.Composition, Entry.None, true)]
    [InlineData(Start.OpenLayer, PhysicalKey.Enter, Entry.Layer, Entry.Layer, Entry.None, true)]
    [InlineData(Start.OpenLayer, PhysicalKey.Space, Entry.Layer, Entry.Composition, Entry.Layer, true)]
    [InlineData(Start.ClosedLayer, PhysicalKey.ArrowLeft, Entry.Composition, Entry.Composition, Entry.None, false)]
    [InlineData(Start.ClosedLayer, PhysicalKey.ArrowRight, Entry.Layer, Entry.Composition, Entry.None, true)]
    [InlineData(Start.FirstChild, PhysicalKey.ArrowUp, Entry.Layer, Entry.Composition, Entry.None, true)]
    [InlineData(Start.FirstChild, PhysicalKey.ArrowDown, Entry.SecondChild, Entry.Composition, Entry.None, true)]
    [InlineData(Start.FirstChild, PhysicalKey.ArrowLeft, Entry.Layer, Entry.Composition, Entry.None, true)]
    [InlineData(Start.FirstChild, PhysicalKey.Enter, Entry.FirstChild, Entry.FirstChild, Entry.None, true)]
    public void Press_AKey_GivesTheCursorTheSelectionAndTheOpenEntries(Start start, PhysicalKey key, Entry cursor, Entry selected, Entry inspected, bool layerOpen)
    {
        Begin(start);
        EntryOf(Tree.Selection.CursorNode!).Focus();
        window!.Settle();

        window!.Press(key);

        Assert.Same(NodeOf(cursor), Tree.Selection.CursorNode);
        Assert.Same(NodeOf(selected), Tree.Selection.SelectedNode);
        Assert.Same(NodeOf(inspected), Tree.Inspector.InspectedNode);
        Assert.Equal(layerOpen, Layer.IsExpanded);
        Assert.All(TreeWalk.ParentsOf(Layer), parent => Assert.True(parent.IsExpanded));
    }

    [AvaloniaFact]
    public void Press_AKey_LeavesTheFocusOnTheCursorEntry()
    {
        Begin(Start.OpenLayer);
        EntryOf(Layer).Focus();
        window!.Settle();

        window!.Press(PhysicalKey.ArrowDown);

        Assert.Same(FirstChild, Tree.Selection.CursorNode);
        Assert.Same(EntryOf(FirstChild), Focused());
    }

    [AvaloniaFact]
    public void Press_End_PutsTheCursorOnTheLastShownEntry()
    {
        Begin(Start.OpenLayer);
        EntryOf(Layer).Focus();
        window!.Settle();

        window!.Press(PhysicalKey.End);

        var last = TreeSnapshot.Of(Tree.Roots).VisibleEntries()[^1].Node;
        Assert.Same(last, Tree.Selection.CursorNode);
        Assert.NotNull(newView!.Entries.EntryOf(last!));
    }

    // The cursor never goes to an entry that the tree does not show.
    [AvaloniaFact]
    public void Press_Down_PutsTheCursorOnlyOnShownEntries()
    {
        Begin(Start.OpenLayer);
        var shown = TreeSnapshot.Of(Tree.Roots).VisibleEntries().Select(entry => entry.Node).ToArray();
        EntryOf(Layer).Focus();
        window!.Settle();

        for (var i = 0; i < shown.Length; i++)
        {
            window!.Press(PhysicalKey.ArrowDown);
            Assert.Contains(Tree.Selection.CursorNode, shown);
        }
    }

    [AvaloniaFact]
    public void Press_RightOnAnEntryWithNoShownEntry_OpensNothing()
    {
        Begin(Start.FirstChild);
        EntryOf(FirstChild).Focus();
        window!.Settle();

        window!.Press(PhysicalKey.ArrowRight);

        Assert.False(newView!.MenuAddPanel.IsOpen);
        Assert.Same(FirstChild, Tree.Selection.CursorNode);
    }

    [AvaloniaFact]
    public void Press_EscapeDuringASearch_ClearsTheSearch()
    {
        Begin(Start.OpenLayer);
        Tree.Search.SearchText = "Entity";
        EntryOf(Layer).Focus();
        window!.Settle();
        Assert.True(Tree.Search.IsSearchActive);

        window!.Press(PhysicalKey.Escape);

        Assert.False(Tree.Search.IsSearchActive);
    }

    private sealed record LayersScreen(PanelProjectTree View, ProjectTree Tree, UndoManager Undo, Composition Composition);

    // One composition with three closed layers. The first layer is selected and its entry has the focus, the undo history is empty.
    private LayersScreen ShowLayers(params Control[] below)
    {
        var layers = CreateScene([3]);
        var (tree, undo, composition) = (layers.Tree, layers.Undo, layers.A);
        (window, var view) = TreeTestScreen.Show(tree, 500, 700, below);
        tree.CompositionNodes()[0].IsExpanded = true;
        foreach (var layer in tree.CompositionNodes()[0].Children)
            layer.IsExpanded = false;
        window.Settle();

        tree.Selection.SelectedNode = tree.CompositionNodes()[0].Children[0];
        window.Settle();
        view.Entries.EntryOf(tree.CompositionNodes()[0].Children[0])!.Focus();
        window.Settle();
        undo.Clear();
        return new LayersScreen(view, tree, undo, composition);
    }

    [AvaloniaFact]
    public void ArrowDown_MovesTheCursor_WithNoUndoStep()
    {
        var layers = ShowLayers();
        var first = layers.Tree.CompositionNodes()[0].Children[0];
        var second = layers.Tree.CompositionNodes()[0].Children[1];
        var selectedLayer = layers.Composition.LayerManager.SelectedItem;

        window!.Press(PhysicalKey.ArrowDown);

        Assert.Same(second, layers.Tree.Selection.CursorNode);
        Assert.Same(first, layers.Tree.Selection.SelectedNode);
        Assert.Same(selectedLayer, layers.Composition.LayerManager.SelectedItem);
        Assert.False(layers.Undo.CanUndo);
    }

    [AvaloniaFact]
    public void Press_Enter_SelectsTheChain()
    {
        var layers = ShowLayers();
        var second = layers.Tree.CompositionNodes()[0].Children[1];
        window!.Press(PhysicalKey.ArrowDown);

        window!.Press(PhysicalKey.Enter);

        Assert.Same(second, layers.Tree.Selection.SelectedNode);
        Assert.Equal(SelectionOrigin.Keyboard, layers.Tree.Selection.Origin);
        Assert.Same(second.Item, layers.Composition.LayerManager.SelectedItem);
    }

    [AvaloniaFact]
    public void KeyBindings_WhileANameBoxIsEdited_ArePaused()
    {
        var layers = ShowLayers();

        // The key of the rename is a binding of the main window (see the window key tests below), so the test starts the rename itself.
        Assert.True(layers.Tree.ItemCommands.RenameSelectedByKeyCommand.CanExecute(null));
        layers.Tree.ItemCommands.RenameSelectedByKeyCommand.Execute(null);
        window!.Settle();
        Assert.Empty(layers.View.KeyBindings);

        window!.Press(PhysicalKey.Escape);
        layers.View.Entries.EntryOf(layers.Tree.CompositionNodes()[0].Children[0])!.Focus();
        window!.Settle();
        Assert.Single(layers.View.KeyBindings);
    }

    private static bool InTree(IInputElement? element, PanelProjectTree view) => element is Visual visual && view.Entries.GetVisualDescendants().Contains(visual);

    [AvaloniaFact]
    public void ShiftTab_FromOutsideTheTree_ComesBackToTheTreeInOneStep()
    {
        var outside = new Button { Content = "Outside" };
        var layers = ShowLayers(outside);
        window!.Press(PhysicalKey.Tab);
        Assert.False(InTree(window!.FocusManager!.GetFocusedElement(), layers.View));

        window!.Press(PhysicalKey.Tab, RawInputModifiers.Shift);

        Assert.IsType<EntryTree>(window.FocusManager!.GetFocusedElement());
    }

    // The main window with one composition with three layers. The first layer is selected, and its entry has the focus.
    // The Tree keys of the window run through CanRunTreeKey: with the focus in the tree, its hooks let them run.
    private WindowScreen ShowMainWindow()
    {
        var screen = new WindowScreen(TreeMainScreen.Show(windows, panel: PanelChoice.Tree));
        window = screen.Window;
        screen.Tree.Selection.SelectedNode = screen.LayerNode(0);
        screen.Window.Settle();
        screen.View.Entries.EntryOf(screen.LayerNode(0))!.Focus();
        screen.Window.Settle();
        Assert.True(screen.View.IsKeyboardFocusWithin);
        Assert.True(screen.View.IsActiveView);
        return screen;
    }

    private sealed record WindowScreen : TreeMainScreen
    {
        public WindowScreen(TreeMainScreen shown) : base(shown) { }

        public IList<IControl> Layers => Composition.LayerManager.ManagerData.Items;
    }

    [AvaloniaFact]
    public void Press_ShiftDWithTheFocusInTheNewView_DuplicatesTheSelectedEntry()
    {
        var screen = ShowMainWindow();

        screen.Window.Press(PhysicalKey.D, RawInputModifiers.Shift);

        Assert.Equal(4, screen.Layers.Count);
    }

    [AvaloniaFact]
    public void Press_DeleteWithTheFocusInTheNewView_RemovesTheSelectedEntry()
    {
        var screen = ShowMainWindow();
        var first = screen.Layers[0];

        screen.Window.Press(PhysicalKey.Delete);

        Assert.Equal(2, screen.Layers.Count);
        Assert.DoesNotContain(first, screen.Layers);
    }

    [AvaloniaFact]
    public void Press_AltDownWithTheFocusInTheNewView_MovesTheEntryAndKeepsTheFocusOnIt()
    {
        var screen = ShowMainWindow();
        var first = screen.Layers[0];

        screen.Window.Press(PhysicalKey.ArrowDown, RawInputModifiers.Alt);

        Assert.Same(first, screen.Layers[1]);
        Assert.Same(screen.View.Entries.EntryOf(screen.Tree.Selection.SelectedNode!), screen.Window.FocusManager!.GetFocusedElement());
    }

    [AvaloniaFact]
    public void Press_EWithTheFocusInTheNewView_ClosesTheTargetEntry()
    {
        var screen = ShowMainWindow();
        var composition = screen.Tree.CompositionNodes()[0];
        screen.Tree.Selection.CursorNode = composition;

        screen.Window.Press(PhysicalKey.E);

        Assert.False(composition.IsExpanded);
    }

    [AvaloniaFact]
    public void Press_AltEWithTheFocusInTheNewView_ClosesTheOtherEntries()
    {
        var screen = ShowMainWindow();
        var target = screen.LayerNode(0);
        var other = screen.LayerNode(1);
        ((Layer)other.Item!).TextureModifierManager.Edits.AddItem(typeof(Echo));
        screen.Tree.Selection.SelectedNode = target;
        screen.Window.Settle();
        screen.View.Entries.EntryOf(target)!.Focus();
        screen.Window.Settle();
        Assert.True(other.IsExpanded);

        screen.Window.Press(PhysicalKey.E, RawInputModifiers.Alt);

        Assert.False(other.IsExpanded);
        Assert.True(target.IsExpanded);
    }
}
