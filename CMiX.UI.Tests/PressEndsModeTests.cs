// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Interaction;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    public class PressEndsModeTests
    {
        private sealed class FakeMode : IModeTemporary
        {
            public bool IsInMode { get; set; } = true;
            public int Commits { get; private set; }
            public int Cancels { get; private set; }

            public void CommitMode() => Commits++;

            public void CancelMode() => Cancels++;
        }

        private sealed class Scene
        {
            public Border Owner { get; } = new() { Width = 100, Height = 30, Background = Brushes.Gray, Child = new TextBlock { Text = "Owner" } };
            public Button Button { get; } = new() { Width = 100, Height = 30, Content = "Button" };
            public Border Menu { get; } = new()
            {
                Width = 100,
                Height = 30,
                Background = Brushes.Gray,
                ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Reset" } } },
            };
            public Window Window { get; }

            public Scene()
            {
                Window = TestWindow.ShowWithoutClips(new StackPanel { Children = { Owner, Button, Menu } }, 300, 200);
            }
        }

        // A press and its release by one pointer. The jobs of the press run before the release, as with a real mouse.
        private static void Click(Window window, Control target, MouseButton button)
        {
            var pointer = PointerInput.NewPointer();
            var position = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
            var right = button == MouseButton.Right;

            window.MouseMove(position);
            Dispatcher.UIThread.RunJobs();
            target.RaiseEvent(new PointerPressedEventArgs(target, pointer, window, position, 1,
                new PointerPointProperties(right ? RawInputModifiers.RightMouseButton : RawInputModifiers.LeftMouseButton,
                    right ? PointerUpdateKind.RightButtonPressed : PointerUpdateKind.LeftButtonPressed), KeyModifiers.None));
            Dispatcher.UIThread.RunJobs();
            target.RaiseEvent(new PointerReleasedEventArgs(target, pointer, window, position, 2,
                new PointerPointProperties(RawInputModifiers.None,
                    right ? PointerUpdateKind.RightButtonReleased : PointerUpdateKind.LeftButtonReleased), KeyModifiers.None, button));
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Start_LeftPressOutside_CommitsAndTheButtonGetsThePress()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            var reached = 0;
            scene.Button.AddHandler(InputElement.PointerPressedEvent, (_, _) => reached++, RoutingStrategies.Tunnel);
            using var ends = PressEndsMode.Start(scene.Owner, mode);

            Click(scene.Window, scene.Button, MouseButton.Left);

            Assert.Equal(1, mode.Commits);
            Assert.Equal(0, mode.Cancels);
            Assert.Equal(1, reached);
        }

        [AvaloniaFact]
        public void Start_LeftPressInside_DoesNothing()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            using var ends = PressEndsMode.Start(scene.Owner, mode);

            Click(scene.Window, (Control)scene.Owner.Child!, MouseButton.Left);

            Assert.Equal(0, mode.Commits);
            Assert.Equal(0, mode.Cancels);
        }

        [AvaloniaFact]
        public void Start_RightPressOutside_CancelsAndOpensNoMenu()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            using var ends = PressEndsMode.Start(scene.Owner, mode);

            Click(scene.Window, scene.Menu, MouseButton.Right);

            Assert.Equal(1, mode.Cancels);
            Assert.Equal(0, mode.Commits);
            Assert.False(scene.Menu.ContextMenu!.IsOpen);
        }

        [AvaloniaFact]
        public void Start_RightPressInside_Cancels()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            using var ends = PressEndsMode.Start(scene.Owner, mode);

            Click(scene.Window, scene.Owner, MouseButton.Right);

            Assert.Equal(1, mode.Cancels);
            Assert.Equal(0, mode.Commits);
        }

        [AvaloniaFact]
        public void Start_PressHandledBefore_StillEndsTheMode()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            scene.Window.AddHandler(InputElement.PointerPressedEvent, (_, e) => e.Handled = true, RoutingStrategies.Tunnel);
            using var ends = PressEndsMode.Start(scene.Owner, mode);

            Click(scene.Window, scene.Button, MouseButton.Left);
            Click(scene.Window, scene.Button, MouseButton.Right);

            Assert.Equal(1, mode.Commits);
            Assert.Equal(1, mode.Cancels);
        }

        [AvaloniaFact]
        public void Dispose_Press_DoesNothing()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            var ends = PressEndsMode.Start(scene.Owner, mode)!;
            ends.Dispose();
            ends.Dispose();

            Click(scene.Window, scene.Button, MouseButton.Left);
            Click(scene.Window, scene.Owner, MouseButton.Right);

            Assert.Equal(0, mode.Commits);
            Assert.Equal(0, mode.Cancels);
        }

        [AvaloniaFact]
        public void StartTakingClick_LeftPressInsideAndOutside_CommitsAndTheButtonGetsNoPress()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            var reached = 0;
            scene.Button.AddHandler(InputElement.PointerPressedEvent, (_, _) => reached++, RoutingStrategies.Tunnel);
            using var ends = PressEndsMode.StartTakingClick(scene.Owner, mode);

            Click(scene.Window, (Control)scene.Owner.Child!, MouseButton.Left);
            Click(scene.Window, scene.Button, MouseButton.Left);

            Assert.Equal(2, mode.Commits);
            Assert.Equal(0, mode.Cancels);
            Assert.Equal(0, reached);
        }

        [AvaloniaFact]
        public void StartTakingClick_RightPress_CancelsAndOpensNoMenu()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            using var ends = PressEndsMode.StartTakingClick(scene.Owner, mode);

            Click(scene.Window, scene.Menu, MouseButton.Right);

            Assert.Equal(1, mode.Cancels);
            Assert.Equal(0, mode.Commits);
            Assert.False(scene.Menu.ContextMenu!.IsOpen);
        }

        [AvaloniaFact]
        public void RightPress_WhileTheLeftButtonIsHeld_CancelsTheMode()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            var at = scene.Menu.TranslatePoint(new Point(scene.Menu.Bounds.Width / 2, scene.Menu.Bounds.Height / 2), scene.Window)!.Value;
            scene.Window.MouseMove(at);
            scene.Window.MouseDown(at, MouseButton.Left);
            using var ends = PressEndsMode.Start(scene.Owner, mode);

            scene.Window.MouseDown(at, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            scene.Window.MouseUp(at, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            scene.Window.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, mode.Cancels);
            Assert.Equal(0, mode.Commits);
            Assert.False(scene.Menu.ContextMenu!.IsOpen);
        }

        private static bool PressEscape(Window window)
        {
            var handled = false;
            void Watch(object? sender, KeyEventArgs e) => handled = e.Handled;
            window.AddHandler(InputElement.KeyDownEvent, Watch, RoutingStrategies.Bubble, handledEventsToo: true);
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();
            window.RemoveHandler(InputElement.KeyDownEvent, Watch);
            return handled;
        }

        [AvaloniaFact]
        public void Escape_DuringAMode_CancelsIt()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            using var ends = PressEndsMode.StartTakingClick(scene.Owner, mode);

            var handled = PressEscape(scene.Window);

            Assert.Equal(1, mode.Cancels);
            Assert.Equal(0, mode.Commits);
            Assert.True(handled);
        }

        [AvaloniaFact]
        public void Escape_DuringATypingMode_LeavesItToTheBox()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            using var ends = PressEndsMode.Start(scene.Owner, mode);

            var handled = PressEscape(scene.Window);

            Assert.Equal(0, mode.Cancels);
            Assert.False(handled);
        }

        [AvaloniaFact]
        public void Dispose_Escape_DoesNothing()
        {
            var scene = new Scene();
            var mode = new FakeMode();
            var ends = PressEndsMode.StartTakingClick(scene.Owner, mode)!;
            ends.Dispose();

            var handled = PressEscape(scene.Window);

            Assert.Equal(0, mode.Cancels);
            Assert.False(handled);
        }

        [AvaloniaFact]
        public void Start_NotInMode_PressDoesNothing()
        {
            var scene = new Scene();
            var mode = new FakeMode { IsInMode = false };
            using var ends = PressEndsMode.Start(scene.Owner, mode);

            Click(scene.Window, scene.Button, MouseButton.Left);
            Click(scene.Window, scene.Menu, MouseButton.Right);

            Assert.Equal(0, mode.Commits);
            Assert.Equal(0, mode.Cancels);
            Assert.True(scene.Menu.ContextMenu!.IsOpen);
        }
    }
}
