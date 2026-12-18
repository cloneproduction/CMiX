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
using CMiX.UI.KeyHints;
using CMiX.UI.Modes;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.KeyHints
{
    using Parts = CMiX.UI.Tests.Support.Parts;

    // The tests of KeyHintPointer, and the probes of the facts of Avalonia that it uses: what a TopLevel gets from the pointer and the keys.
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

        [AvaloniaFact]
        public void KeyDown_Shift_SetsTheHeldModifiersOfTheWindowAndKeyUpClearsThem()
        {
            KeyHintPointer.Start();
            var box = new TextBox { Width = 200 };
            var window = TestWindow.Show(box, 400, 200);
            box.Focus();
            Dispatcher.UIThread.RunJobs();

            window.KeyPress(Key.LeftShift, RawInputModifiers.None, PhysicalKey.ShiftLeft, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(KeyModifiers.Shift, KeyHintPointer.GetHeldModifiers(window));

            window.KeyRelease(Key.LeftShift, RawInputModifiers.Shift, PhysicalKey.ShiftLeft, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(KeyModifiers.None, KeyHintPointer.GetHeldModifiers(window));
        }

        private static readonly IReadOnlyList<KeyHint> GrabHints = new[] { new KeyHint("G", "grab") };
        private static readonly IReadOnlyList<KeyHint> TreeHints = new[] { new KeyHint("Ctrl+F", "search") };

        private static Border Part(IReadOnlyList<KeyHint>? hints, Control? child = null)
        {
            var part = new Border { Width = 200, Height = 40, Background = Brushes.Gray, Child = child };
            KeyHintSource.SetHints(part, hints);
            return part;
        }

        private static Window ShowAll(params Control[] parts)
        {
            var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
            foreach (var part in parts)
                panel.Children.Add(part);

            var window = TestWindow.ShowWithoutClips(panel, 400, 300);
            Render();
            return window;
        }

        private static void MoveOver(Window window, Control part)
        {
            window.MouseMove(PointerInput.CenterOf(window, part));
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Move_OverAControlWithHints_GivesItsContentToTheWindow()
        {
            var part = Part(GrabHints);
            ControlTitle.SetText(part, "Layer");
            var window = ShowAll(part);

            MoveOver(window, part);

            var content = KeyHintPointer.GetContent(window);
            Assert.NotNull(content);
            Assert.Equal("Layer", content!.Title);
            Assert.Same(GrabHints, content.Hints);
        }

        [AvaloniaFact]
        public void Move_OverAChildOfTwoSources_GivesTheNearest()
        {
            var child = new Border { Width = 100, Height = 20, Background = Brushes.DarkGray };
            var inner = new Border { Width = 150, Height = 30, Background = Brushes.Gray, Child = child };
            KeyHintSource.SetHints(inner, GrabHints);
            var outer = Part(TreeHints, inner);
            var window = ShowAll(outer);

            MoveOver(window, child);

            Assert.Same(GrabHints, KeyHintPointer.GetContent(window)?.Hints);
            Assert.Same(inner, KeyHintSource.Nearest(child));
        }

        [AvaloniaFact]
        public void Move_OverAControlWithNoHints_GivesNoContent()
        {
            var hinted = Part(GrabHints);
            var plain = Part(null);
            var window = ShowAll(hinted, plain);

            MoveOver(window, hinted);
            Assert.NotNull(KeyHintPointer.GetContent(window));
            MoveOver(window, plain);

            Assert.Null(KeyHintPointer.GetContent(window));
        }

        [AvaloniaFact]
        public void Move_OverAnOpenMenu_ShowsNoHints()
        {
            // A context menu. The headless platform does not give the moves over a context menu to the window, so the test points at it.
            var owner = Part(GrabHints);
            var entry = new MenuItem { Header = "Reset" };
            owner.ContextMenu = new ContextMenu { ItemsSource = new[] { entry } };

            // A ToggleButtonPopup. The window gets the moves over its popup.
            var popupContent = new Border { Height = 40, Background = Brushes.Gray };
            var toggle = new ToggleButtonPopup { Content = "Add", PopupContent = popupContent, Width = 200 };
            KeyHintSource.SetHints(toggle, TreeHints);
            var window = ShowAll(owner, toggle);

            owner.ContextMenu.Open(owner);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(KeyHintSource.Nearest(entry));
            KeyHintPointer.Of(window)!.Point(entry);
            Assert.Null(KeyHintPointer.GetContent(window));
            owner.ContextMenu.Close();
            Dispatcher.UIThread.RunJobs();

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            MoveOverPart(window, popupContent);
            Assert.Null(KeyHintPointer.GetContent(window));
            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Move_OverATitledChildOfASource_GivesTheTitleOfTheChildAndTheHintsOfTheSource()
        {
            var child = new Border { Width = 100, Height = 20, Background = Brushes.DarkGray };
            ControlTitle.SetText(child, "Layer 1");
            var tree = Part(TreeHints, child);
            ControlTitle.SetText(tree, "Tree");
            var window = ShowAll(tree);

            MoveOver(window, child);

            var content = KeyHintPointer.GetContent(window);
            Assert.Equal("Layer 1", content?.Title);
            Assert.Same(TreeHints, content?.Hints);
        }

        [AvaloniaFact]
        public void Leave_TheWindow_GivesNoContent()
        {
            var part = Part(GrabHints);
            var window = ShowAll(part);
            MoveOver(window, part);
            Assert.NotNull(KeyHintPointer.GetContent(window));

            Leave(window);

            Assert.Null(KeyHintPointer.GetContent(window));
        }

        [AvaloniaFact]
        public void Leave_APopupIntoTheWindow_KeepsTheContentOfTheWindow()
        {
            var part = Part(GrabHints);
            var window = ShowAll(part);
            // The headless platform cannot make a popup root. A second window stands for it, and the test tells the pointer class of the
            // exit, as the exit handler does on the popup root.
            var popupContent = Part(TreeHints);
            var popup = TestWindow.Show(popupContent, 300, 100);
            var pointer = KeyHintPointer.Of(window)!;

            pointer.Point(popupContent);
            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
            MoveOver(window, part);
            pointer.Leave(popup);
            Assert.Same(GrabHints, KeyHintPointer.GetContent(window)?.Hints);
            pointer.Point(popupContent);
            pointer.Leave(popup);

            Assert.Null(KeyHintPointer.GetContent(window));
        }

        [AvaloniaFact]
        public void Drag_AValueOutOfItsControl_KeepsItsContent()
        {
            var drag = new DragValue { Width = 200, Height = 30, Value = 0 };
            var plain = Part(null);
            var window = ShowAll(drag, plain);
            var border = Parts.Find<Border>(drag, "borderValueDisplay");
            var start = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;
            var away = PointerInput.CenterOf(window, plain);

            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(new Point(start.X + 20, start.Y), RawInputModifiers.LeftMouseButton);
            window.MouseMove(away, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            var during = KeyHintPointer.GetContent(window);
            window.MouseUp(away, MouseButton.Left);
            window.MouseMove(new Point(away.X + 1, away.Y));
            Dispatcher.UIThread.RunJobs();

            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Dragging), during?.Hints);
            Assert.Null(KeyHintPointer.GetContent(window));
        }

        [AvaloniaFact]
        public void Drag_ADragValue_ShowsTheDragHints()
        {
            var drag = new DragValue { Width = 200, Height = 30, Value = 0 };
            var window = ShowAll(drag);
            var border = Parts.Find<Border>(drag, "borderValueDisplay");
            var start = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;

            window.MouseMove(start);
            Dispatcher.UIThread.RunJobs();
            var idle = KeyHintPointer.GetContent(window);
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(new Point(start.X + 20, start.Y), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            var during = KeyHintPointer.GetContent(window);
            window.MouseUp(new Point(start.X + 20, start.Y), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Idle), idle?.Hints);
            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Dragging), during?.Hints);
            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Idle), KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void SetHints_OnTheShownControl_ChangesTheContentOfTheWindow()
        {
            var part = Part(GrabHints);
            var window = ShowAll(part);
            MoveOver(window, part);

            KeyHintSource.SetHints(part, TreeHints);
            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
            KeyHintSource.SetHints(part, null);

            Assert.Null(KeyHintPointer.GetContent(window));
        }

        private sealed class FakeMode : IModeTemporary
        {
            public bool IsInMode => true;

            public void CommitMode()
            {
            }

            public void CancelMode()
            {
            }
        }

        [AvaloniaFact]
        public void Start_AMode_ShowsTheHintsOfItsOwnerWhileThePointerIsElsewhere()
        {
            var owner = Part(GrabHints);
            var pointed = Part(TreeHints);
            var window = ShowAll(owner, pointed);
            MoveOver(window, pointed);

            using var mode = PressEndsMode.Start(owner, new FakeMode());
            MoveOver(window, pointed);

            Assert.Same(GrabHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Move_InsideTheScopeOfAMode_ShowsTheHintsUnderThePointer()
        {
            var inner = Part(TreeHints);
            inner.Width = 100;
            inner.Height = 20;
            var owner = Part(GrabHints, inner);
            var window = ShowAll(owner);
            using var mode = PressEndsMode.Start(owner, new FakeMode());

            MoveOver(window, inner);

            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Move_OverAHintedPartInsideAModeThatTakesTheClick_ShowsTheHintsOfTheMode()
        {
            var inner = Part(TreeHints);
            inner.Width = 100;
            inner.Height = 20;
            var owner = Part(GrabHints, inner);
            var window = ShowAll(owner);
            using var mode = PressEndsMode.StartTakingClick(owner, new FakeMode());

            MoveOver(window, inner);

            Assert.Same(GrabHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Move_OutsideTheScopeOfAMode_ShowsTheHintsOfTheMode()
        {
            var inner = Part(TreeHints);
            inner.Width = 100;
            inner.Height = 20;
            var owner = Part(GrabHints, inner);
            var pointed = Part(TreeHints);
            var window = ShowAll(owner, pointed);
            using var mode = PressEndsMode.Start(owner, new FakeMode());
            MoveOver(window, inner);

            MoveOver(window, pointed);

            Assert.Same(GrabHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Dispose_TheMode_GivesTheHintsOfThePointerBack()
        {
            var owner = Part(GrabHints);
            var pointed = Part(TreeHints);
            var window = ShowAll(owner, pointed);
            MoveOver(window, pointed);
            var mode = PressEndsMode.Start(owner, new FakeMode())!;
            Assert.Same(GrabHints, KeyHintPointer.GetContent(window)?.Hints);

            mode.Dispose();

            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Start_AModeOnAnOwnerWithNoHints_KeepsTheHintsOfThePointer()
        {
            var owner = Part(null);
            var pointed = Part(TreeHints);
            var window = ShowAll(owner, pointed);
            MoveOver(window, pointed);

            using var mode = PressEndsMode.Start(owner, new FakeMode());

            Assert.NotNull(mode);
            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Start_AModeInAPopup_HoldsInTheWindowOfThePopup()
        {
            var owner = Part(GrabHints);
            var toggle = new ToggleButtonPopup { Content = "Add", PopupContent = owner, Width = 200 };
            var pointed = Part(TreeHints);
            var window = ShowAll(toggle, pointed);
            MoveOver(window, pointed);
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            var mode = PressEndsMode.Start(owner, new FakeMode())!;
            var held = KeyHintPointer.GetContent(window);
            var pointerOfOwner = KeyHintPointer.Of(TopLevel.GetTopLevel(owner));
            mode.Dispose();
            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            Assert.Same(KeyHintPointer.Of(window), pointerOfOwner);
            Assert.Same(GrabHints, held?.Hints);
            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Dispose_AfterTheOwnerLeftTheTree_ReleasesTheHold()
        {
            var owner = Part(GrabHints);
            var pointed = Part(TreeHints);
            var window = ShowAll(owner, pointed);
            MoveOver(window, pointed);
            var mode = PressEndsMode.Start(owner, new FakeMode())!;

            ((Panel)owner.Parent!).Children.Remove(owner);
            Dispatcher.UIThread.RunJobs();
            mode.Dispose();

            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        private static readonly IReadOnlyList<KeyHint> PickHints = new[] { new KeyHint("Click", "pick") };

        // A ToggleButtonPopup with the hints of the toggle. The window gets the moves over its popup. The popup opens under the toggle, so
        // a test puts the pointed part above the toggle.
        private static ToggleButtonPopup Toggle(Control popupContent)
        {
            var toggle = new ToggleButtonPopup { Content = "Add", PopupContent = popupContent, Width = 200 };
            KeyHintSource.SetHints(toggle, GrabHints);
            return toggle;
        }

        [AvaloniaFact]
        public void Open_APopup_ShowsNoHintsWhileThePointerIsElsewhere()
        {
            var toggle = Toggle(Part(null));
            var pointed = Part(TreeHints);
            var window = ShowAll(pointed, toggle);
            MoveOver(window, pointed);

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            MoveOver(window, pointed);
            var held = KeyHintPointer.GetContent(window);
            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            Assert.Null(held);
        }

        [AvaloniaFact]
        public void Close_ThePopup_GivesTheHintsOfThePointerBack()
        {
            var toggle = Toggle(Part(null));
            var pointed = Part(TreeHints);
            var window = ShowAll(pointed, toggle);
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            MoveOver(window, pointed);
            Assert.Null(KeyHintPointer.GetContent(window));

            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Open_APopupWithAHintedControl_ShowsTheHintsOfThatControlUnderThePointer()
        {
            var hinted = Part(PickHints);
            var toggle = Toggle(hinted);
            var pointed = Part(TreeHints);
            var window = ShowAll(pointed, toggle);
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            MoveOverPart(window, hinted);
            var inside = KeyHintPointer.GetContent(window);
            MoveOver(window, pointed);
            var outside = KeyHintPointer.GetContent(window);
            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            Assert.Same(PickHints, inside?.Hints);
            Assert.Null(outside);
        }

        [AvaloniaFact]
        public void Start_AModeWithNoHintsInAPopup_ShowsNoHintsWhileThePointerIsElsewhere()
        {
            var owner = Part(null);
            var toggle = Toggle(owner);
            var pointed = Part(TreeHints);
            var window = ShowAll(pointed, toggle);
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            var mode = PressEndsMode.Start(owner, new FakeMode())!;
            MoveOver(window, pointed);
            var held = KeyHintPointer.GetContent(window);
            mode.Dispose();
            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            Assert.Null(held);
            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Open_AMenu_ShowsNoHints()
        {
            var owner = Part(GrabHints);
            var menu = new ContextMenu { ItemsSource = new[] { new MenuItem { Header = "Reset" } } };
            owner.ContextMenu = menu;
            var pointed = Part(TreeHints);
            var window = ShowAll(owner, pointed);
            PopupAnchoring.Use(menu, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(100, 100), null));

            // The headless platform does not give the moves near a context menu to the window, so the test points at the part.
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();
            KeyHintPointer.Of(window)!.Point(pointed);
            var held = KeyHintPointer.GetContent(window);
            menu.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.Null(held);
            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Release_TheSecondOfTwoModes_ShowsTheFirstAgain()
        {
            var first = Part(GrabHints);
            var second = Part(TreeHints);
            var pointed = Part(null);
            var window = ShowAll(first, second, pointed);
            MoveOver(window, pointed);

            using var firstMode = PressEndsMode.Start(first, new FakeMode());
            var secondMode = PressEndsMode.Start(second, new FakeMode())!;
            Assert.Same(TreeHints, KeyHintPointer.GetContent(window)?.Hints);
            secondMode.Dispose();

            Assert.Same(GrabHints, KeyHintPointer.GetContent(window)?.Hints);
        }
    }
}
