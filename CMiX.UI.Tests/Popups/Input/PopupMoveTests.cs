// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Drag;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Popups.Input;

// A menu UnderCursor or a popup CenterOfWindow with a title moves when the user drags its title. The pointer events go to the title or the entry,
// in the coordinates of its own top level, from a point on the screen.
public class PopupMoveTests
{
    private static readonly Vector Distance = new(30, 20);

    private sealed class Shown
    {
        public Window Window { get; init; } = null!;
        public Border Owner { get; init; } = null!;
        public ContextMenu Menu { get; init; } = null!;
        public PopupAnchoring Anchoring { get; init; } = null!;
        public MenuItem One { get; init; } = null!;
        public MenuItem More { get; init; } = null!;
    }

    // A titled menu with an entry One and an entry More. More opens a submenu.
    private static Shown OpenTitledMenu()
    {
        var one = new MenuItem { Header = "One" };
        var more = new MenuItem { Header = "More", Items = { new MenuItem { Header = "Inner" } } };
        var menu = new ContextMenu { ItemsSource = new object[] { one, more } };
        PopupTitle.SetText(menu, "Title");
        var owner = new Border { Background = Brushes.Transparent, ContextMenu = menu };
        var window = TestWindow.Show(owner, 1200, 600);
        var anchoring = PopupAnchoring.Use(menu, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(400, 200), null));
        menu.Open(owner);
        Dispatcher.UIThread.RunJobs();
        return new Shown { Window = window, Owner = owner, Menu = menu, Anchoring = anchoring, One = one, More = more };
    }

    private static Control TitleOf(Visual host) =>
        host.GetVisualDescendants().OfType<Control>().Single(part => part.Name == "PART_Title" && part.IsEffectivelyVisible);

    // A press, the moves and a release of one pointer on a control, at points on the screen.
    private sealed class Gesture
    {
        private readonly Control target;
        private readonly IPointer pointer = PointerInput.NewPointer();
        private PixelPoint at;

        public Gesture(Control target)
        {
            this.target = target;
        }

        private Visual Root => (Visual)target.GetVisualRoot()!;

        private Point InRoot => Root.PointToClient(at);

        public IPointer Pointer => pointer;

        public void Press()
        {
            at = target.PointToScreen(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2));
            target.RaiseEvent(new PointerPressedEventArgs(target, pointer, Root, InRoot, 0,
                new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed), KeyModifiers.None));
            Dispatcher.UIThread.RunJobs();
        }

        // A distance in device independent pixels.
        public void MoveBy(Vector distance)
        {
            var scaling = TopLevel.GetTopLevel(target)!.RenderScaling;
            at += new PixelVector((int)(distance.X * scaling), (int)(distance.Y * scaling));
            target.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, target, pointer, Root, InRoot, 0,
                new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.Other), KeyModifiers.None));
            Dispatcher.UIThread.RunJobs();
        }

        public void Release()
        {
            target.RaiseEvent(new PointerReleasedEventArgs(target, pointer, Root, InRoot, 0,
                new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased), KeyModifiers.None, MouseButton.Left));
            Dispatcher.UIThread.RunJobs();
        }
    }

    // A drag that starts with a move shorter than the drag distance, then goes on to the distance.
    private static Gesture Drag(Control target, Vector distance)
    {
        var gesture = new Gesture(target);
        gesture.Press();
        var start = new Vector(DragStartRules.Distance / 2, 0);
        gesture.MoveBy(start);
        gesture.MoveBy(distance - start);
        return gesture;
    }

    private static Point Placed(PopupAnchoring anchoring) => anchoring.Last!.Value.Position;

    private static void Close(ContextMenu menu)
    {
        menu.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Drag_TheTitleOfAMenuUnderTheCursor_MovesTheMenuWithThePointer()
    {
        var shown = OpenTitledMenu();
        var placed = Placed(shown.Anchoring);
        var title = TitleOf(shown.Menu);
        var before = title.PointToScreen(default);

        var gesture = Drag(title, Distance);

        Assert.Equal(placed + Distance, Placed(shown.Anchoring));
        Assert.Equal(before + new PixelVector((int)Distance.X, (int)Distance.Y), title.PointToScreen(default));
        gesture.Release();
        Close(shown.Menu);
    }

    [AvaloniaFact]
    public void Drag_TheTitle_KeepsTheMenuOpen()
    {
        var shown = OpenTitledMenu();
        var title = TitleOf(shown.Menu);

        var gesture = Drag(title, Distance);
        Assert.Same(title, gesture.Pointer.Captured);
        gesture.Release();

        Assert.True(shown.Menu.IsOpen);
        Assert.Null(gesture.Pointer.Captured);
        Close(shown.Menu);
    }

    [AvaloniaFact]
    public void Drag_TheTitleOfAMenuWithAnOpenSubmenu_ClosesTheSubmenu()
    {
        var shown = OpenTitledMenu();
        shown.More.IsSubMenuOpen = true;
        Dispatcher.UIThread.RunJobs();

        var gesture = Drag(TitleOf(shown.Menu), Distance);
        gesture.Release();

        Assert.False(shown.More.IsSubMenuOpen);
        Assert.True(shown.Menu.IsOpen);
        Close(shown.Menu);
    }

    [AvaloniaFact]
    public void Click_OnTheTitle_DoesNotMoveOrCloseTheMenu()
    {
        var shown = OpenTitledMenu();
        var placed = Placed(shown.Anchoring);
        var gesture = new Gesture(TitleOf(shown.Menu));

        gesture.Press();
        gesture.Release();

        Assert.True(shown.Menu.IsOpen);
        Assert.Equal(placed, Placed(shown.Anchoring));
        Close(shown.Menu);
    }

    private sealed class ShownPopup
    {
        public Popup Popup { get; init; } = null!;
        public PopupFrame Frame { get; init; } = null!;
        public PopupAnchoring Anchoring { get; init; } = null!;
    }

    // A titled popup at a place, anchored on a button at the top left of the window.
    private static ShownPopup OpenTitledPopup(PopupPlace place)
    {
        var button = new Button
        {
            Content = "Open", Width = 80, Height = 24,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var frame = new PopupFrame { Content = new Border { Width = 100, Height = 40 } };
        PopupTitle.SetText(frame, "Title");
        var popup = new Popup { Child = frame, PlacementTarget = button, IsLightDismissEnabled = false };
        TestWindow.Show(new Panel { Children = { button, popup } }, 600, 400);
        var anchoring = PopupAnchoring.Use(popup, place, PopupAnchor.Button(button));
        popup.Open();
        Dispatcher.UIThread.RunJobs();
        return new ShownPopup { Popup = popup, Frame = frame, Anchoring = anchoring };
    }

    private static void Close(Popup popup)
    {
        popup.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Drag_TheTitleOfAPopupUnderAButton_DoesNotMoveIt()
    {
        var shown = OpenTitledPopup(PopupPlace.UnderButton);
        var placed = Placed(shown.Anchoring);

        var gesture = Drag(TitleOf(shown.Frame), Distance);
        gesture.Release();

        Assert.Equal(placed, Placed(shown.Anchoring));
        Assert.True(shown.Popup.IsOpen);
        Close(shown.Popup);
    }

    [AvaloniaFact]
    public void Drag_TheTitleOfAPopupAtTheCenterOfTheWindow_MovesIt()
    {
        var shown = OpenTitledPopup(PopupPlace.CenterOfWindow);
        var placed = Placed(shown.Anchoring);

        var gesture = Drag(TitleOf(shown.Frame), Distance);
        gesture.Release();

        Assert.Equal(placed + Distance, Placed(shown.Anchoring));
        Assert.True(shown.Popup.IsOpen);
        Close(shown.Popup);
    }

    [AvaloniaFact]
    public void Open_APopupAtTheCenterAfterAMove_OpensInTheMiddleAgain()
    {
        var shown = OpenTitledPopup(PopupPlace.CenterOfWindow);
        var placed = Placed(shown.Anchoring);
        Drag(TitleOf(shown.Frame), Distance).Release();
        Close(shown.Popup);

        shown.Popup.Open();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(placed, Placed(shown.Anchoring));
        Close(shown.Popup);
    }

    [AvaloniaFact]
    public void Drag_AnEntry_DoesNotMoveTheMenu()
    {
        var shown = OpenTitledMenu();
        var placed = Placed(shown.Anchoring);

        var gesture = Drag(shown.One, Distance);

        Assert.Equal(placed, Placed(shown.Anchoring));
        gesture.Release();
        Close(shown.Menu);
    }

    [AvaloniaFact]
    public void Open_AfterAMove_OpensAtTheCursor()
    {
        var shown = OpenTitledMenu();
        var placed = Placed(shown.Anchoring);
        Drag(TitleOf(shown.Menu), Distance).Release();
        Close(shown.Menu);

        shown.Menu.Open(shown.Owner);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(placed, Placed(shown.Anchoring));
        Close(shown.Menu);
    }
}
