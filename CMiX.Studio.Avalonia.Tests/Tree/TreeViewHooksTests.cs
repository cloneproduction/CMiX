using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// Two views can show the same tree (both side panels). Each view gives its own hooks. A view that goes takes back only its own.
public class TreeViewHooksTests
{
    // The order of the active view: the focus in the entries, then the focus in the panel, then the pointer, then the first view.
    [Fact]
    public void IsActiveView_FocusInEntriesPanelAndPointer_FollowsTheOrder()
    {
        var tree = CreateScene().Tree;
        var entries = false;
        var panel = false;
        var pointer = new TreeViewHooks { IsPointerOverTree = () => true };
        var focus = new TreeViewHooks { IsTreeFocused = () => entries, IsPanelFocused = () => panel };
        tree.AttachView(pointer);
        tree.AttachView(focus);

        Assert.True(tree.IsActiveView(pointer));

        panel = true;
        Assert.True(tree.IsActiveView(focus));

        panel = false;
        entries = true;
        Assert.True(tree.IsActiveView(focus));
    }

    [Fact]
    public void IsActiveView_EntriesFocusedInOneViewAndPanelFocusedInTheOther_TheEntriesWin()
    {
        var tree = CreateScene().Tree;
        var panel = new TreeViewHooks { IsPanelFocused = () => true };
        var entries = new TreeViewHooks { IsTreeFocused = () => true };
        tree.AttachView(panel);
        tree.AttachView(entries);

        Assert.True(tree.IsActiveView(entries));
        Assert.False(tree.IsActiveView(panel));
    }

    [Fact]
    public void DetachView_OneOfTwoViews_TheOtherViewStillAnswers()
    {
        var tree = CreateScene().Tree;
        var toggled = 0;
        var cancelled = 0;
        var first = new TreeViewHooks
        {
            IsPanelFocused = () => true,
            IsTextBoxFocused = () => true,
            ToggleDragEntry = () => toggled++,
            CancelDrag = () => cancelled++
        };
        var second = new TreeViewHooks();
        tree.AttachView(first);
        tree.AttachView(second);

        tree.DetachView(second);

        Assert.True(tree.IsActiveView(first));
        Assert.True(tree.Views.IsPanelFocused());
        Assert.True(tree.Views.IsTextBoxFocused());
        tree.Views.ToggleDragEntry();
        tree.Views.CancelDrag();
        Assert.Equal(1, toggled);
        Assert.Equal(1, cancelled);
    }

    [Fact]
    public void AttachView_SecondView_DoesNotHideTheFirstView()
    {
        var tree = CreateScene().Tree;
        tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true });

        tree.AttachView(new TreeViewHooks());

        Assert.True(tree.Views.IsPanelFocused());
    }

    [Fact]
    public void DetachView_LastView_TheHooksAnswerNo()
    {
        var tree = CreateScene().Tree;
        var view = new TreeViewHooks { IsPanelFocused = () => true, IsTextBoxFocused = () => true };
        tree.AttachView(view);

        tree.DetachView(view);

        Assert.False(tree.Views.IsPanelFocused());
        Assert.False(tree.Views.IsTextBoxFocused());
    }

    [Fact]
    public void CloseEntriesInView_TwoViews_GoesToTheFocusedViewOnce()
    {
        var tree = CreateScene().Tree;
        var asked = new List<string>();
        var closes = 0;
        tree.AttachView(new TreeViewHooks { CloseEntriesInView = (_, close) => { asked.Add("first"); close(); } });
        tree.AttachView(new TreeViewHooks { IsTreeFocused = () => true, CloseEntriesInView = (_, close) => { asked.Add("second"); close(); } });

        tree.Views.CloseEntriesInView(null, () => { closes++; return []; });

        Assert.Equal(new[] { "second" }, asked);
        Assert.Equal(1, closes);
    }

    // The pointer rests over the first view.
    [Fact]
    public void AddAtTarget_TwoViews_GoesToTheViewWithTheFocus()
    {
        var tree = CreateScene().Tree;
        var asked = new List<string>();
        var isInSecond = true;
        tree.AttachView(new TreeViewHooks { IsPointerOverTree = () => true, IsPanelFocused = () => !isInSecond, AddAtTarget = () => asked.Add("first") });
        tree.AttachView(new TreeViewHooks { IsPanelFocused = () => isInSecond, AddAtTarget = () => asked.Add("second") });

        tree.ViewCommands.AddAtTargetCommand.Execute(null);
        isInSecond = false;
        tree.ViewCommands.AddAtTargetCommand.Execute(null);

        Assert.Equal(["second", "first"], asked);
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    public void AllowsTreeKey_PointerOverTheTree_NeedsTheFocusInThePanelAndNoTextBox(bool isInPanel, bool isInTextBox, bool expected)
    {
        var tree = CreateScene().Tree;
        tree.AttachView(new TreeViewHooks
        {
            IsPointerOverTree = () => true,
            IsPanelFocused = () => isInPanel,
            IsTextBoxFocused = () => isInTextBox
        });

        Assert.Equal(expected, tree.Views.AllowsTreeKey());
        Assert.Equal(expected, tree.ViewCommands.AddAtTargetCommand.CanExecute(null));
        Assert.Equal(expected, tree.ViewCommands.OpenMenuAtTargetCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public void AddAtTargetCommand_DuringADrag_CannotRun()
    {
        var scene = CreateScene();
        var tree = scene.Tree;
        tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true });
        Assert.True(tree.ViewCommands.AddAtTargetCommand.CanExecute(null));

        tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        Assert.False(tree.ViewCommands.AddAtTargetCommand.CanExecute(null));
    }
}
