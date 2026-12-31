// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree.Input.Focus;

// The focus of the tree stays in its entries after a click and an entry button. The cursor has a frame of its own.
public class TreeFocusTests : IDisposable
{
    private readonly Scene scene = CreateScene([2], s => AddKinds(s.Layer));
    private readonly Window window;
    private readonly PanelProjectTree view;
    private readonly Button outside = new() { Content = "Outside" };

    public TreeFocusTests()
    {
        (window, view) = TreeTestScreen.Show(scene.Tree, 400, 900, outside);
        scene.Tree.Selection.SelectedNode = Layer;
        window.Settle();
    }

    public void Dispose() => window.Close();

    private ProjectTree Tree => scene.Tree;

    private TreeNode Layer => scene.LayerNodeOfA(0);

    private TreeNode[] Entities => scene.Rows<EntitiesGroup>(0);

    private TreeNode Entity => Entities[0];

    private EntryTree EntryOf(TreeNode node) => Assert.IsType<EntryTree>(view.Entries.EntryOf(node));

    private IInputElement? Focused() => window.FocusManager!.GetFocusedElement();

    private static ToggleButton VisibilityToggleOf(EntryTree entry) =>
        entry.Toggles.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Name == "visibilityToggle" && toggle.IsEffectivelyVisible);

    private void FocusEntry(TreeNode node)
    {
        EntryOf(node).Focus();
        window.Settle();
        Assert.Same(EntryOf(node), Focused());
    }

    [AvaloniaFact]
    public void Click_AnEntry_SelectsItAndGivesItTheFocus()
    {
        window.Click(Named(EntryOf(Entity), "band"));

        Assert.Same(Entity, Tree.Selection.SelectedNode);
        Assert.Same(EntryOf(Entity), Focused());
    }

    [AvaloniaFact]
    public void Click_TheToggleOfTheFocusedEntry_TogglesAndKeepsTheFocusOnTheEntry()
    {
        FocusEntry(Entity);
        var toggle = VisibilityToggleOf(EntryOf(Entity));
        var before = toggle.IsChecked;

        window.Click(toggle);

        Assert.NotEqual(before, toggle.IsChecked);
        Assert.Same(EntryOf(Entity), Focused());
    }

    [AvaloniaFact]
    public void Click_TheToggleOfAnotherEntry_GivesTheFocusBackToTheFocusedEntry()
    {
        FocusEntry(Entity);
        var other = EntryOf(Entities[1]);

        window.Click(VisibilityToggleOf(other));

        Assert.Same(EntryOf(Entity), Focused());
    }

    [AvaloniaFact]
    public void Click_BesideTheEntries_GivesTheFocusToTheCursorEntry()
    {
        outside.Focus();
        window.Settle();
        var bottom = view.Entries.TranslatePoint(new Point(view.Entries.Bounds.Width / 2, view.Entries.Bounds.Height - 1), window)!.Value;
        var gap = new Point(bottom.X, bottom.Y + 2);

        window.Click(gap);

        Assert.Same(EntryOf(Tree.Selection.CursorNode!), Focused());
    }

    [AvaloniaFact]
    public void Toggles_OfAnEntry_AreNoTabStops()
    {
        var toggles = EntryOf(Entity).Toggles.GetVisualDescendants().OfType<ToggleButton>().ToArray();

        Assert.NotEmpty(toggles);
        Assert.All(toggles, toggle => Assert.False(toggle.Focusable && toggle.IsTabStop));
    }

    [AvaloniaFact]
    public void Tab_FromAnEntry_LeavesTheTreeInOneStep()
    {
        FocusEntry(Entity);

        window.Press(PhysicalKey.Tab);

        Assert.Same(outside, Focused());
    }

    [AvaloniaFact]
    public void MiddleClick_OnAnEntry_SelectsAndInspectsIt()
    {
        window.Click(Named(EntryOf(Entity), "band"), MouseButton.Middle);

        Assert.Same(Entity, Tree.Selection.SelectedNode);
        Assert.Same(Entity, Tree.Inspector.InspectedNode);
        Assert.Same(Entity, Tree.Selection.CursorNode);
    }

    [AvaloniaFact]
    public void TreeFocusRequested_TheNewViewIsActive_FocusesTheTargetEntry()
    {
        outside.Focus();
        window.Settle();
        Tree.Selection.CursorNode = Entity;

        Tree.SearchCommands.FocusTree();
        window.Settle();

        Assert.Same(EntryOf(Entity), Focused());
    }

    [AvaloniaFact]
    public void TargetNodeChanged_FocusOnAnEntry_FocusesTheNewTarget()
    {
        FocusEntry(Entity);

        for (var i = 1; i >= 0; i--)
        {
            Tree.Selection.SelectedNode = Entities[i];
            window.Settle();

            Assert.Same(EntryOf(Entities[i]), Focused());
        }
    }

    [AvaloniaFact]
    public void TargetNodeChanged_FocusOutsideTheTree_KeepsTheFocus()
    {
        outside.Focus();
        window.Settle();

        Tree.Selection.SelectedNode = Entity;
        window.Settle();

        Assert.Same(outside, Focused());
    }

    [AvaloniaFact]
    public void TargetNodeChanged_DuringARename_KeepsTheTextBox()
    {
        FocusEntry(Entity);
        EntryOf(Entity).StartRename();
        window.Settle();
        var box = Assert.IsType<TextBox>(Focused());

        Tree.Selection.SelectedNode = Entities[1];
        window.Settle();

        Assert.Same(box, Focused());
    }

    [AvaloniaFact]
    public void CursorFrame_TheCursorEntry_IsAThinFrameAtFullWidth()
    {
        Tree.Selection.CursorNode = Entity;
        window.Settle();

        var frame = Named(EntryOf(Entity), "cursorFrame");

        Assert.True(frame.IsEffectivelyVisible);
        Assert.Equal((Thickness)view.FindResource("TreeSelectionThickness")!, frame.BorderThickness);
        Assert.Equal(0, frame.Bounds.X);
        Assert.Equal(EntryOf(Entity).Bounds.Width, frame.Bounds.Width);
    }

    [AvaloniaFact]
    public void CursorFrame_TheBrush_IsTheCursorFrameToken()
    {
        Tree.Selection.CursorNode = Entity;
        window.Settle();

        Assert.Equal(Token("OutlineActiveBrush"), ColorOf(Named(EntryOf(Entity), "cursorFrame").BorderBrush));
    }

    [AvaloniaFact]
    public void CursorFrame_ASelectedCursorEntry_ShowsTheFrame()
    {
        Tree.Selection.SelectByClick(Entity);
        Tree.Selection.CursorNode = Entity;
        window.Settle();

        var frame = Named(EntryOf(Entity), "cursorFrame");

        Assert.True(EntryOf(Entity).IsSelected);
        Assert.True(frame.IsEffectivelyVisible);
        Assert.Equal(1, frame.Opacity);
    }

    [AvaloniaFact]
    public void CursorFrame_AnEntryThatIsNotTheCursor_IsHidden()
    {
        Tree.Selection.CursorNode = Entity;
        window.Settle();

        Assert.False(Named(EntryOf(Entities[1]), "cursorFrame").IsEffectivelyVisible);
    }

    // The view leaves the window with the focus in an entry and comes back: the focus does not jump back into the entries.
    [AvaloniaFact]
    public void Attach_AgainAfterADetachWithTheFocusInAnEntry_TakesNoFocus()
    {
        var panel = (DockPanel)window.Content!;
        EntryOf(Entity).Focus();
        window.Settle();

        panel.Children.Remove(view);
        window.Settle();
        panel.Children.Add(view);
        window.Settle();

        Assert.False(Focused() is EntryTree, $"focused: {Focused()?.GetType().Name ?? "nothing"}");
    }
}
