// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.KeyHints
{
    using Parts = CMiX.UI.Tests.Support.Parts;

    // The probes of the facts of Avalonia that the key hints in the footer use: what a TopLevel gets from the pointer and the keys.
    public class KeyHintPointerTests
    {
        private static void Render()
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }

        private static IInputElement? PointerOverOf(TopLevel root) => ((IInputRoot)root).PointerOverElement;

        private static bool IsIn(Visual part, Visual control) => part == control || control.IsVisualAncestorOf(part);

        // The opener of the popup that holds the part, as ToolTipDefaults.ControlOf finds it.
        private static Control? OpenerOf(StyledElement part) => part.FindLogicalAncestorOfType<Popup>()?.PlacementTarget;

        // The opener from the top of the popup: the host of the popup is a logical child of the popup. A popup with no placement target
        // is placed at its logical parent.
        private static Control? OpenerOfHost(Visual part)
        {
            var popup = (Popup)part.GetVisualAncestors().OfType<OverlayPopupHost>().First().Parent!;
            return popup.PlacementTarget ?? popup.Parent as Control;
        }

        // The platform tells the TopLevel that the pointer left it. The headless platform has no call for it, and the raw input of
        // Avalonia is internal, so reflection sends the raw event with the mouse device of the headless window.
        private static void Leave(TopLevel root)
        {
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var impl = root.PlatformImpl!;
            var input = (Action<RawInputEventArgs>)typeof(ITopLevelImpl).GetProperty("Input", any)!.GetValue(impl)!;
            var device = impl.GetType().GetFields(any).Select(field => field.GetValue(impl)).OfType<IMouseDevice>().First();
            var leave = (RawInputEventArgs)typeof(RawPointerEventArgs).GetConstructors(any)
                .Single(constructor => constructor.GetParameters().Length == 6 && constructor.GetParameters()[4].ParameterType == typeof(Point))
                .Invoke(new object[] { device, 0UL, root, RawPointerEventType.LeaveWindow, new Point(-1, -1), RawInputModifiers.None });
            input(leave);
            Dispatcher.UIThread.RunJobs();
        }

        // The first element of the route of a pointer move, and the source of the move.
        private sealed record Moved(Interactive? Top, Interactive? Source);

        // Moves the headless mouse of the window to the center of a part of an open popup. The headless platform hosts the popup in the
        // overlay layer of the window, not in a PopupRoot of its own.
        private static Moved MoveOverPart(Window window, Control part)
        {
            Interactive? top = null;
            Interactive? source = null;
            using var handler = InputElement.PointerMovedEvent.AddClassHandler<Interactive>((sender, e) =>
            {
                top ??= sender;
                source = e.Source as Interactive;
            }, RoutingStrategies.Tunnel, handledEventsToo: true);
            Render();

            window.MouseMove(PointerInput.CenterOf(window, part));
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(part.GetVisualAncestors(), ancestor => ancestor is OverlayPopupHost);
            Assert.True(source is Visual visual && IsIn(visual, part));
            return new Moved(top, source);
        }

        [AvaloniaFact]
        public void Move_DuringADragValueDrag_ReachesTheTopLevelWithTheCapturedPart()
        {
            var drag = new DragValue { Width = 300, Height = 30, Value = 0 };
            var window = TestWindow.ShowWithoutClips(drag, 400, 200);
            var border = Parts.Find<Border>(drag, "borderValueDisplay");
            var center = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;
            var captured = new List<IInputElement?>();
            using var handler = InputElement.PointerMovedEvent.AddClassHandler<TopLevel>((sender, e) =>
            {
                if (sender == window)
                    captured.Add(e.Pointer.Captured);
            }, RoutingStrategies.Tunnel, handledEventsToo: true);

            window.MouseMove(center);
            window.MouseDown(center, MouseButton.Left);
            window.MouseMove(new Point(center.X + 20, center.Y), RawInputModifiers.LeftMouseButton);
            window.MouseMove(new Point(center.X + 40, center.Y), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            var moves = captured.Count;
            window.MouseUp(new Point(center.X + 40, center.Y), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.NotEqual(0, drag.Value);
            Assert.Equal(3, moves);
            Assert.All(captured.Skip(1).Take(2), part => Assert.True(part is Visual visual && IsIn(visual, drag)));
        }

        [AvaloniaFact]
        public void Move_OverAnOpenMenu_FindsItsOpener()
        {
            // A context menu.
            var owner = new Border { Width = 200, Height = 30, Background = Brushes.Gray };
            var entry = new MenuItem { Header = "Reset" };
            owner.ContextMenu = new ContextMenu { ItemsSource = new[] { entry } };
            var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
            panel.Children.Add(owner);

            // A flyout.
            var button = new Button { Content = "Flyout", Width = 200 };
            var flyoutContent = new Border { Width = 120, Height = 40, Background = Brushes.Gray };
            button.Flyout = new Flyout { Content = flyoutContent };
            panel.Children.Add(button);

            // A ToggleButtonPopup.
            var popupContent = new Border { Height = 40, Background = Brushes.Gray };
            var toggle = new ToggleButtonPopup { Content = "Add", PopupContent = popupContent, Width = 200 };
            panel.Children.Add(toggle);

            var window = TestWindow.Show(panel, 1200, 800);

            owner.ContextMenu.Open(owner);
            Dispatcher.UIThread.RunJobs();
            var inMenu = MoveOverPart(window, entry);
            Assert.Same(owner, OpenerOfHost((Visual)inMenu.Source!));
            Assert.Same(owner, OpenerOf(inMenu.Source!));
            // The popup of a context menu or a flyout has no parent: the route of the move ends at the popup, and the window never gets it.
            Assert.IsType<Popup>(inMenu.Top);
            owner.ContextMenu.Close();
            Dispatcher.UIThread.RunJobs();

            button.Flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            var inFlyout = MoveOverPart(window, flyoutContent);
            Assert.Same(button, OpenerOfHost((Visual)inFlyout.Source!));
            Assert.Same(button, OpenerOf(inFlyout.Source!));
            Assert.IsType<Popup>(inFlyout.Top);
            button.Flyout.Hide();
            Dispatcher.UIThread.RunJobs();

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            var inPopup = MoveOverPart(window, popupContent);
            Assert.Same(toggle, OpenerOfHost((Visual)inPopup.Source!));
            // The popup content of a ToggleButtonPopup is a logical child of the toggle, not of the popup: the walk finds no popup,
            // and the logical ancestors reach the toggle.
            Assert.Null(OpenerOf(inPopup.Source!));
            Assert.Same(toggle, inPopup.Source!.FindLogicalAncestorOfType<ToggleButtonPopup>());
            Assert.Same(window, inPopup.Top);
            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Scroll_UnderAStillPointer_ChangesThePointerOverElement()
        {
            var first = new Border { Height = 300, Background = Brushes.Gray };
            var second = new Border { Height = 300, Background = Brushes.DarkGray };
            var content = new StackPanel();
            content.Children.Add(first);
            content.Children.Add(second);
            var scroll = new ScrollViewer { Content = content, Height = 200, VerticalAlignment = VerticalAlignment.Top };
            var window = TestWindow.Show(scroll, 400, 300);
            Render();
            window.MouseMove(new Point(50, 100));
            Dispatcher.UIThread.RunJobs();
            Assert.True(PointerOverOf(window) is Visual before && IsIn(before, first));

            scroll.Offset = new Vector(0, 250);
            Render();
            Render();

            Assert.True(PointerOverOf(window) is Visual after && IsIn(after, second));
            Assert.True(second.IsPointerOver);
            Assert.False(first.IsPointerOver);
        }

        [AvaloniaFact]
        public void Leave_TheWindow_RaisesPointerExitedOnTheTopLevel()
        {
            var part = new Border { Width = 200, Height = 40, Background = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Left };
            var window = TestWindow.Show(part, 400, 200);
            var exits = new List<object?>();
            using var handler = InputElement.PointerExitedEvent.AddClassHandler<TopLevel>((sender, _) => exits.Add(sender), handledEventsToo: true);
            Render();

            // The window.
            window.MouseMove(PointerInput.CenterOf(window, part));
            Dispatcher.UIThread.RunJobs();
            Assert.True(part.IsPointerOver);
            Leave(window);

            Assert.Equal(new object?[] { window }, exits);
            Assert.Null(PointerOverOf(window));
            Assert.False(part.IsPointerOver);
        }

        [AvaloniaTheory]
        [InlineData(Key.LeftCtrl, PhysicalKey.ControlLeft, RawInputModifiers.Control)]
        [InlineData(Key.LeftShift, PhysicalKey.ShiftLeft, RawInputModifiers.Shift)]
        public void KeyDown_AModifierAlone_ReachesTheTopLevel(Key key, PhysicalKey physical, RawInputModifiers modifiers)
        {
            var box = new TextBox { Width = 200 };
            var window = TestWindow.Show(box, 400, 200);
            box.Focus();
            Dispatcher.UIThread.RunJobs();
            var keys = new List<Key>();
            using var handler = InputElement.KeyDownEvent.AddClassHandler<TopLevel>((sender, e) =>
            {
                if (sender == window)
                    keys.Add(e.Key);
            }, RoutingStrategies.Tunnel, handledEventsToo: true);

            window.KeyPress(key, modifiers, physical, null);
            Dispatcher.UIThread.RunJobs();
            window.KeyRelease(key, RawInputModifiers.None, physical, null);
            Dispatcher.UIThread.RunJobs();

            Assert.True(box.IsFocused);
            Assert.Equal(new[] { key }, keys);
        }
    }
}
