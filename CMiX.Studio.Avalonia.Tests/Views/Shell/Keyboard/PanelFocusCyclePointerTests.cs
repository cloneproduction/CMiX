// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Keyboard;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Texts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Keyboard;

// The panel under the pointer gets the white frame and the keys, with no click.
public class PanelFocusCyclePointerTests : IDisposable
{
    private readonly TestWindows windows = new();
    private TreeMainScreen screen = null!;
    private PanelSide left = null!;
    private PanelSide right = null!;

    public void Dispose()
    {
        foreach (var view in Trees())
        {
            view.Menu?.Close();
            view.MenuAddPanel.Close();
        }

        windows.Dispose();
        Dispatcher.UIThread.RunJobs();
    }

    // The tree is on the left and the choice on the right. The middle scene of three is selected and shown in the inspector.
    // The pointer is over the right panel, and that panel has the keys.
    private void ShowWithTheKeysOnTheRight(PanelChoice choice, int layers = 3)
    {
        Show(choice, layers);
        screen.Window.Hover(PlaceIn(right));
        screen.Window.PanelFocus!.FocusPanel(right);
        screen.Window.Settle();
        AssertKeysIn(right);
    }

    private void Show(PanelChoice choice, int layers)
    {
        screen = TreeMainScreen.Show(windows, layers, panel: PanelChoice.Tree);
        TestServiceProviderFactory.ShowChoice(screen.Window, choice, PanelSidePosition.Right);
        screen.Tree.SelectedNode = screen.LayerNode(1);
        screen.Tree.Inspect(screen.LayerNode(1));
        screen.Window.Settle();
        var sides = TestServiceProviderFactory.SidePanelsFromLeftToRight(screen.Window);
        (left, right) = (sides[0], sides[1]);
    }

    private PanelProjectTree[] Trees() => screen.Window.GetVisualDescendants().OfType<PanelProjectTree>().ToArray();

    private Visual? Focused => screen.Window.FocusManager!.GetFocusedElement() as Visual;

    private Point PlaceIn(PanelSide panel) => screen.Window.CenterOf(panel);

    private void AssertKeysIn(PanelSide panel)
    {
        Assert.Contains("active", panel.Classes);
        Assert.True(Focused is not null && panel.IsVisualAncestorOf(Focused), $"The focus is on {Focused}.");
    }

    [AvaloniaFact]
    public void PointerMove_IntoTheTree_GivesItTheKeys()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);

        screen.Window.Hover(PlaceIn(left));

        AssertKeysIn(left);
        Assert.DoesNotContain("active", right.Classes);
        Assert.Same(screen.View.Entries.EntryOf(screen.LayerNode(1)), Focused);
        screen.Window.Press(PhysicalKey.ArrowDown);
        Assert.Same(screen.LayerNode(2), screen.Tree.CursorNode);
    }

    // The first control of the inspector is a button of the title bar. Space must not press it: the item could go dark in a show.
    [AvaloniaFact]
    public void PointerMove_IntoAPanelNeverUsed_PicksNoControl()
    {
        Show(PanelChoice.Inspector, layers: 3);
        screen.Window.PanelFocus!.FocusPanel(left);
        screen.Window.Settle();

        for (var i = 0; i < 2; i++)
        {
            screen.Window.Hover(PlaceIn(right));
            Assert.Contains("active", right.Classes);
            Assert.Null(Focused);

            screen.Window.Press(PhysicalKey.Space);
            Assert.False(screen.LayerNode(1).IsHidden);

            screen.Window.Hover(PlaceIn(left));
            AssertKeysIn(left);
        }
    }

    [AvaloniaTheory]
    [InlineData("Log")]
    [InlineData("Preview")]
    [InlineData("Network")]
    [InlineData("Tempo")]
    public void PointerMove_OutOverAPanelThatTakesNoKeys_KeepsTheTree(string key)
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.OfAreaKey(key), PanelSidePosition.Right);
        screen.Window.Settle();
        screen.Window.Hover(PlaceIn(left));
        AssertKeysIn(left);

        screen.Window.Hover(PlaceIn(right));
        screen.Window.Hover(PlaceIn(right) + new Vector(40, 0));

        AssertKeysIn(left);
    }

    [AvaloniaFact]
    public void PointerMove_ThreePixelsAfterControlTab_TakesNothing()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        screen.Window.Hover(PlaceIn(left));
        screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);
        AssertKeysIn(right);

        screen.Window.Hover(PlaceIn(left) + new Vector(3, 0));

        AssertKeysIn(right);
    }

    [AvaloniaFact]
    public void PointerMove_AfterControlTab_TakesTheKeysBack()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        screen.Window.Hover(PlaceIn(left));

        for (var i = 1; i <= 2; i++)
        {
            screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);
            AssertKeysIn(right);

            screen.Window.Hover(PlaceIn(left) + new Vector(0, i * (PanelFocusCycle.MoveDistance + 1)));
            AssertKeysIn(left);
        }
    }

    // The pointer rests over the inspector. Escape gives the keys to the tree.
    [AvaloniaFact]
    public void PointerMove_ThreePixelsAfterEscapeToTheTree_TakesNothing()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        screen.Window.Press(PhysicalKey.Escape);
        AssertKeysIn(left);

        screen.Window.Hover(PlaceIn(right) + new Vector(3, 0));
        AssertKeysIn(left);

        screen.Window.Hover(PlaceIn(right) + new Vector(PanelFocusCycle.MoveDistance + 1, 0));
        AssertKeysIn(right);
    }

    [AvaloniaFact]
    public void PointerMove_WithATextBoxInEdit_KeepsTheTextBox()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        var name = right.GetVisualDescendants().OfType<TextBoxEditable>().First();
        name.IsEditing = true;
        screen.Window.Settle();
        var box = Assert.IsType<TextBox>(Focused);

        screen.Window.Hover(PlaceIn(left));

        Assert.Same(box, Focused);
        AssertKeysIn(right);

        screen.Window.Press(PhysicalKey.Enter);
        Assert.Contains("active", right.Classes);

        screen.Window.Hover(PlaceIn(left) + new Vector(3, 0));
        AssertKeysIn(left);
    }

    [AvaloniaFact]
    public void PointerMove_WithAMenuOpen_KeepsTheMenu()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        screen.Window.Hover(PlaceIn(left));
        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        Assert.True(screen.View.MenuAddPanel.IsOpen);
        var search = Assert.IsType<TextBox>(Focused);

        screen.Window.Hover(right.TranslatePoint(new Point(right.Bounds.Width - 5, right.Bounds.Height - 5), screen.Window)!.Value);

        Assert.Same(search, Focused);
        Assert.Contains("active", left.Classes);
    }

    // The left button is down on the bar of the tree panel.
    [AvaloniaFact]
    public void PointerMove_WithTheButtonDown_TakesNothing()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        var start = screen.Window.CenterOf(left.FindControl<Border>("bar")!);
        screen.Window.Hover(start);
        screen.Window.MouseDown(start, MouseButton.Left);

        screen.Window.Hover(PlaceIn(right));
        AssertKeysIn(left);

        screen.Window.MouseUp(PlaceIn(right), MouseButton.Left);
        screen.Window.Hover(PlaceIn(right) + new Vector(3, 0));
        AssertKeysIn(right);
    }

    [AvaloniaFact]
    public void PointerMove_WithPreferencesInFront_TakesNothing()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        screen.Window.Hover(PlaceIn(left));
        screen.ViewModel.MainMenu.Preferences.OpenPageCommand.Execute(PreferencesPage.Keymap);
        screen.Window.Settle();
        TestWindows.PreferencesOf(screen.Window)!.Activate();
        screen.Window.Settle();
        var focused = Focused;

        screen.Window.Hover(PlaceIn(right));

        Assert.Same(focused, Focused);
        Assert.Contains("active", left.Classes);
    }

    [AvaloniaFact]
    public void PointerMove_BetweenTwoTrees_GivesTheKeysToTheTreeUnderThePointer()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Tree);

        foreach (var panel in new[] { left, right, left })
        {
            screen.Window.Hover(PlaceIn(panel));

            AssertKeysIn(panel);
            Assert.IsType<EntryTree>(Focused);
        }
    }

    // The cursor row is above the view.
    [AvaloniaFact]
    public void PointerMove_IntoTheTree_KeepsTheScroll()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector, layers: 60);
        screen.View.Scroller.Offset = new Vector(0, 600);
        screen.Window.Settle();
        Assert.Equal(600, screen.View.Scroller.Offset.Y);

        screen.Window.Hover(PlaceIn(left));

        AssertKeysIn(left);
        Assert.Equal(600, screen.View.Scroller.Offset.Y);
    }

    // The view of the tree goes away while the tree has the keys, and comes back.
    [AvaloniaFact]
    public void PointerMove_OverATreeThatCameBack_GivesItTheKeysEachTime()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        var view = screen.View;
        var holder = (ContentPresenter)view.GetVisualParent()!;

        for (var i = 1; i <= 2; i++)
        {
            screen.Window.Hover(PlaceIn(left));
            AssertKeysIn(left);
            holder.Content = null;
            screen.Window.Settle();
            holder.Content = view;
            screen.Window.Settle();

            screen.Window.Hover(PlaceIn(left) + new Vector(i, 0));

            Assert.IsType<EntryTree>(Focused);
        }
    }

    // The search field had the last focus of the tree panel. The pointer never picks a text box, Ctrl+Tab does.
    [AvaloniaFact]
    public void PointerMove_IntoAPanelWithATextBoxLast_FocusesTheCursorRow()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        var search = left.GetVisualDescendants().OfType<TextBoxSearchTree>().First().GetVisualDescendants().OfType<TextBox>().First();
        search.Focus();
        screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);
        screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);
        Assert.Same(search, Focused);
        screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);
        AssertKeysIn(right);

        screen.Window.Hover(PlaceIn(left));

        Assert.IsType<EntryTree>(Focused);
    }
}
