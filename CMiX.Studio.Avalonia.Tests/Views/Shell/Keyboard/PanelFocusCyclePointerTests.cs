// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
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
        screen.Tree.Selection.SelectedNode = screen.LayerNode(1);
        screen.Tree.Inspector.Inspect(screen.LayerNode(1));
        screen.Window.Settle();
        left = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Left);
        right = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Right);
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
        Assert.Same(screen.LayerNode(2), screen.Tree.Selection.CursorNode);
    }

    // Space on the first item of the inspector must not hide the inspected item in a show.
    [AvaloniaFact]
    public void PointerMove_IntoAnInspectorNeverUsed_FocusesTheFirstTitle()
    {
        Show(PanelChoice.Inspector, layers: 3);

        for (var i = 0; i < 2; i++)
        {
            screen.Window.Hover(PlaceIn(right));
            AssertKeysIn(right);
            var title = AssertTitle();

            var before = title.IsChecked;
            screen.Window.Press(PhysicalKey.Space);
            Assert.NotEqual(before, title.IsChecked);
            Assert.False(screen.LayerNode(1).Visibility.IsHidden);

            screen.Window.Hover(PlaceIn(left));
            AssertKeysIn(left);
        }
    }

    [AvaloniaFact]
    public void ArrowDown_InTheInspector_GoesFromTitleToTitleAndBack()
    {
        Show(PanelChoice.Inspector, layers: 3);
        screen.Window.Hover(PlaceIn(right));
        var titles = right.GetVisualDescendants().OfType<Control>().Where(control => PanelCurrentItem.IsTitle(control) && PanelCurrentItem.CanFocus(control)).ToList();
        Assert.True(titles.Count > 1);
        Assert.Same(titles[0], Focused);

        foreach (var title in titles.Skip(1).Append(titles[^1]))
        {
            screen.Window.Press(PhysicalKey.ArrowDown);
            Assert.Same(title, Focused);
        }

        foreach (var title in titles.SkipLast(1).Reverse().Append(titles[0]))
        {
            screen.Window.Press(PhysicalKey.ArrowUp);
            Assert.Same(title, Focused);
        }

        AssertFrameOn(titles[0]);
    }

    // The list of the panels had the focus last. An arrow after a return of the pointer must not change the panel.
    [AvaloniaFact]
    public void PointerMove_BackIntoAnInspectorWithAListLast_FocusesATitle()
    {
        Show(PanelChoice.Inspector, layers: 3);
        screen.Window.Hover(PlaceIn(right));
        right.FindControl<ComboBox>("picker")!.Focus();

        screen.Window.Hover(PlaceIn(left));
        screen.Window.Hover(PlaceIn(right));

        AssertTitle();
    }

    [AvaloniaTheory]
    [InlineData("Settings")]
    [InlineData("Assets")]
    [InlineData("Tabs")]
    public void PointerMove_IntoAPanelWithItems_FocusesOneOfThem(string key)
    {
        Show(PanelChoice.OfAreaKey(key), layers: 3);

        screen.Window.Hover(PlaceIn(right));

        AssertKeysIn(right);
        Assert.True(PanelCurrentItem.IsItem((Control)Focused!), $"The focus is on {Focused}.");
    }

    [AvaloniaFact]
    public void ArrowDown_InTheAssets_GoesFromATitleIntoItsAssetsAndToTheNextTitle()
    {
        Show(PanelChoice.Assets, layers: 3);
        var images = right.GetVisualDescendants().OfType<ListBox>().First(list => list.Name == "imagesListBox");
        images.ItemsSource = new[] { new Asset("a"), new Asset("b") };
        screen.Window.Settle();

        screen.Window.Hover(PlaceIn(right));
        Assert.Same(images.ContainerFromIndex(0), Focused);

        screen.Window.Press(PhysicalKey.ArrowUp);
        var title = AssertTitle();

        screen.Window.Press(PhysicalKey.ArrowDown);
        Assert.Same(images.ContainerFromIndex(0), Focused);
        screen.Window.Press(PhysicalKey.ArrowDown);
        Assert.Same(images.ContainerFromIndex(1), Focused);
        screen.Window.Press(PhysicalKey.ArrowDown);
        Assert.NotSame(title, AssertTitle());
    }

    private sealed record Asset(string Name)
    {
        public string FilePath => Name;
        public bool IsSelected { get; set; }
    }

    // These panels have the frame. With no item there is no focus, and no key acts in the tree.
    [AvaloniaTheory]
    [InlineData("Log")]
    [InlineData("Preview")]
    [InlineData("Network")]
    [InlineData("Tempo")]
    public void PointerMove_IntoAPanelThatShows_TakesTheKeysFromTheTree(string key)
    {
        Show(PanelChoice.OfAreaKey(key), layers: 3);
        var children = screen.Tree.CompositionNodes()[0].Children.Count;

        for (var i = 0; i < 2; i++)
        {
            screen.Window.Hover(PlaceIn(left));
            AssertKeysIn(left);

            screen.Window.Hover(PlaceIn(right));
            Assert.Contains("active", right.Classes);
            Assert.DoesNotContain("active", left.Classes);
            Assert.True(Focused is not Control item || PanelCurrentItem.IsItem(item), $"The focus is on {Focused}.");

            screen.Window.Press(PhysicalKey.Tab);
            screen.Window.Press(PhysicalKey.Delete);
            screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
            Assert.Equal(children, screen.Tree.CompositionNodes()[0].Children.Count);
            Assert.False(screen.View.MenuAddPanel.IsOpen);
            Assert.Contains("active", right.Classes);
        }
    }

    // The title bar is over no panel.
    [AvaloniaFact]
    public void PointerMove_OverNoPanel_TakesTheFrameAndTheKeysOff()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        var children = screen.Tree.CompositionNodes()[0].Children.Count;

        for (var i = 0; i < 2; i++)
        {
            screen.Window.Hover(PlaceIn(left));
            AssertKeysIn(left);

            screen.Window.Hover(OverNoPanel);
            AssertNoPanelIsActive();
            screen.Window.Press(PhysicalKey.Delete);
            screen.Window.Press(PhysicalKey.Tab);
            screen.Window.Settle();
            AssertNoPanelIsActive();
            Assert.Equal(children, screen.Tree.CompositionNodes()[0].Children.Count);
        }
    }

    // The operator looks at the output on another screen. The pointer goes over the title bar on its way out.
    [AvaloniaFact]
    public void PointerLeave_TheWindowOverNoPanel_GivesTheKeysToTheLastPanel()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);

        for (var i = 0; i < 2; i++)
        {
            screen.Window.Hover(PlaceIn(left));
            screen.Window.Hover(OverNoPanel);
            AssertNoPanelIsActive();

            LeaveTheWindow();

            AssertKeysIn(left);
            Assert.IsType<EntryTree>(Focused);
        }
    }

    [AvaloniaFact]
    public void PointerLeave_TheWindowFromAPanel_KeepsThePanel()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        screen.Window.Hover(PlaceIn(left));

        LeaveTheWindow();

        AssertKeysIn(left);
    }

    private Point OverNoPanel => screen.Window.CenterOf(screen.Window.FindControl<Control>("projectName")!);

    private void LeaveTheWindow()
    {
        screen.Window.MouseMove(new Point(-50, -50));
        screen.Window.Settle();
    }

    private void AssertNoPanelIsActive()
    {
        Assert.DoesNotContain("active", left.Classes);
        Assert.DoesNotContain("active", right.Classes);
        Assert.Null(Focused);
    }

    private ToggleButton AssertTitle()
    {
        var title = Assert.IsType<ToggleButton>(Focused);
        Assert.True(PanelCurrentItem.IsTitle(title));
        return title;
    }

    private static void AssertFrameOn(Control title) =>
        Assert.True(title.GetVisualDescendants().OfType<Border>().First(border => border.Name == "cursorFrame").IsVisible);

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

    // The search field had the last focus of the tree panel. The pointer never picks a text box.
    [AvaloniaFact]
    public void PointerMove_IntoAPanelWithATextBoxLast_FocusesTheCursorRow()
    {
        ShowWithTheKeysOnTheRight(PanelChoice.Inspector);
        var search = left.GetVisualDescendants().OfType<TextBoxSearchTree>().First().GetVisualDescendants().OfType<TextBox>().First();
        search.Focus();
        Assert.Same(search, Focused);
        screen.Window.PanelFocus!.FocusPanel(right);
        AssertKeysIn(right);

        screen.Window.Hover(PlaceIn(left));

        Assert.IsType<EntryTree>(Focused);
    }
}
