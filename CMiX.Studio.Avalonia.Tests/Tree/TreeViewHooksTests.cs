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
            IsPointerOverTree = () => true,
            IsTreeFocused = () => true,
            IsTextBoxFocused = () => true,
            ToggleDragEntry = () => toggled++,
            CancelDrag = () => cancelled++
        };
        var second = new TreeViewHooks();
        tree.AttachView(first);
        tree.AttachView(second);

        tree.DetachView(second);

        Assert.True(tree.Views.IsPointerOverTree());
        Assert.True(tree.Views.IsTreeFocused());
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
        tree.AttachView(new TreeViewHooks { IsPointerOverTree = () => true });

        tree.AttachView(new TreeViewHooks());

        Assert.True(tree.Views.IsPointerOverTree());
    }

    // The focus in the panel of one view is not in another panel, so every view must say that the focus is elsewhere.
    [Fact]
    public void IsFocusInOtherPanel_TwoViews_IsTrueOnlyWhenEveryViewSaysSo()
    {
        var tree = CreateScene().Tree;
        var focusInSecond = true;
        Assert.False(tree.Views.IsFocusInOtherPanel());
        tree.AttachView(new TreeViewHooks { IsFocusInOtherPanel = () => true });
        tree.AttachView(new TreeViewHooks { IsFocusInOtherPanel = () => !focusInSecond });

        Assert.False(tree.Views.IsFocusInOtherPanel());

        focusInSecond = false;
        Assert.True(tree.Views.IsFocusInOtherPanel());
    }

    [Fact]
    public void DetachView_LastView_TheHooksAnswerNo()
    {
        var tree = CreateScene().Tree;
        var view = new TreeViewHooks { IsPointerOverTree = () => true, IsTreeFocused = () => true };
        tree.AttachView(view);

        tree.DetachView(view);

        Assert.False(tree.Views.IsPointerOverTree());
        Assert.False(tree.Views.IsTreeFocused());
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

    // The first view has the focus. The pointer is over the second view.
    [Fact]
    public void AddAtTarget_TwoViews_GoesToTheViewUnderThePointer()
    {
        var tree = CreateScene().Tree;
        var asked = new List<string>();
        var isOverSecond = true;
        tree.AttachView(new TreeViewHooks { IsTreeFocused = () => true, AddAtTarget = () => asked.Add("first") });
        tree.AttachView(new TreeViewHooks { IsPointerOverTree = () => isOverSecond, AddAtTarget = () => asked.Add("second") });

        tree.AddAtTargetCommand.Execute(null);
        isOverSecond = false;
        tree.AddAtTargetCommand.Execute(null);

        Assert.Equal(["second", "first"], asked);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public void AllowsAddKey_PointerOverTheTreeAndFocusInAnotherPanel_NeedsNoTextBoxAndNoPopup(bool isInTextBox, bool isInPopup, bool expected)
    {
        var tree = CreateScene().Tree;
        tree.AttachView(new TreeViewHooks
        {
            IsPointerOverTree = () => true,
            IsFocusInOtherPanel = () => true,
            IsTextBoxFocused = () => isInTextBox,
            IsInModeOrPopup = () => isInPopup
        });

        Assert.Equal(expected, tree.Views.AllowsAddKey());
        Assert.Equal(expected, tree.AddAtTargetCommand.CanExecute(null));
        Assert.False(tree.Views.AllowsTreeKey());
    }

    [Fact]
    public void AddAtTargetCommand_DuringADrag_CannotRun()
    {
        var scene = CreateScene();
        var tree = scene.Tree;
        tree.AttachView(new TreeViewHooks { IsPointerOverTree = () => true, IsFocusInOtherPanel = () => true });
        Assert.True(tree.AddAtTargetCommand.CanExecute(null));

        tree.BeginDrag(scene.LayerNodeOfA(0));

        Assert.False(tree.AddAtTargetCommand.CanExecute(null));
    }
}
