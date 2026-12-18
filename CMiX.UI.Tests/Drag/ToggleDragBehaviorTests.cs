using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.UI.Drag;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Drag
{
    // A drag over toggle buttons paints them with the state of the first button.
    public class ToggleDragBehaviorTests
    {
        private sealed class Entries
        {
            public Window Window { get; init; } = null!;
            public ToggleDragBehavior Behavior { get; init; } = null!;
            public List<ToggleButton> Visibility { get; } = new();
            public List<ToggleButton> Mask { get; } = new();
            public List<ToggleButton> Plain { get; } = new();

            public Point CenterOf(ToggleButton button)
            {
                Window.UpdateLayout();
                return PointerInput.CenterOf(Window, button);
            }

            public void Down(ToggleButton button) => Window.MouseDown(CenterOf(button), MouseButton.Left);

            public void MoveTo(ToggleButton button, RawInputModifiers modifiers = RawInputModifiers.LeftMouseButton) =>
                Window.MouseMove(CenterOf(button), modifiers);

            public void Up(ToggleButton button) => Window.MouseUp(CenterOf(button), MouseButton.Left);
        }

        // Five entries. Each entry has a visibility button, a mask button and a button without a group.
        private static Entries Show(int count = 5)
        {
            var behavior = new ToggleDragBehavior();
            var panel = new StackPanel();
            var window = new Window { Content = panel, Width = 200, Height = 400 };
            Avalonia.Xaml.Interactivity.Interaction.GetBehaviors(window).Add(behavior);
            var entries = new Entries { Window = window, Behavior = behavior };

            for (var i = 0; i < count; i++)
            {
                var visibility = Button("v", "visibility");
                var mask = Button("m", "mask");
                var plain = Button("p", null);
                entries.Visibility.Add(visibility);
                entries.Mask.Add(mask);
                entries.Plain.Add(plain);
                panel.Children.Add(new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Children = { visibility, mask, plain } });
            }

            window.Show();
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            return entries;
        }

        private static ToggleButton Button(string text, string? group)
        {
            var button = new ToggleButton { Content = text, Width = 40, Height = 24 };
            if (group is not null)
                ToggleDrag.SetGroup(button, group);
            return button;
        }

        [AvaloniaFact]
        public void Press_AButton_TogglesItOnceAtOnce()
        {
            var entries = Show();

            entries.Down(entries.Visibility[0]);
            Assert.True(entries.Visibility[0].IsChecked);

            entries.Up(entries.Visibility[0]);
            Assert.True(entries.Visibility[0].IsChecked);
        }

        [AvaloniaFact]
        public void Drag_Down_PaintsEveryButtonWithTheNewStateOfTheFirst()
        {
            var entries = Show();

            entries.Down(entries.Visibility[0]);
            for (var i = 1; i < 4; i++)
                entries.MoveTo(entries.Visibility[i]);
            entries.Up(entries.Visibility[3]);

            Assert.All(entries.Visibility.Take(4), button => Assert.True(button.IsChecked));
            Assert.False(entries.Visibility[4].IsChecked);
        }

        [AvaloniaFact]
        public void Drag_FromAnOnButton_SwitchesTheOthersOff()
        {
            var entries = Show();
            foreach (var index in new[] { 0, 1, 3 })
                entries.Visibility[index].IsChecked = true;

            entries.Down(entries.Visibility[0]);
            for (var i = 1; i < 5; i++)
                entries.MoveTo(entries.Visibility[i]);
            entries.Up(entries.Visibility[4]);

            Assert.All(entries.Visibility, button => Assert.False(button.IsChecked));
        }

        [AvaloniaFact]
        public void Drag_Fast_SkipsNoButton()
        {
            var entries = Show();

            entries.Down(entries.Visibility[0]);
            entries.MoveTo(entries.Visibility[4]);
            entries.Up(entries.Visibility[4]);

            Assert.All(entries.Visibility, button => Assert.True(button.IsChecked));
        }

        [AvaloniaFact]
        public void Drag_Up_PaintsTheButtons()
        {
            var entries = Show();

            entries.Down(entries.Visibility[4]);
            entries.MoveTo(entries.Visibility[0]);
            entries.Up(entries.Visibility[0]);

            Assert.All(entries.Visibility, button => Assert.True(button.IsChecked));
        }

        [AvaloniaFact]
        public void Drag_OnTheVisibilityColumn_KeepsTheMaskButtons()
        {
            var entries = Show();

            entries.Down(entries.Visibility[0]);
            entries.MoveTo(entries.Mask[2]);
            entries.MoveTo(entries.Mask[4]);
            entries.Up(entries.Mask[4]);

            Assert.All(entries.Mask, button => Assert.False(button.IsChecked));
            Assert.True(entries.Visibility[0].IsChecked);
        }

        [AvaloniaFact]
        public void Drag_OnTheMaskColumn_PaintsTheMaskButtonsOnly()
        {
            var entries = Show();

            entries.Down(entries.Mask[0]);
            entries.MoveTo(entries.Mask[3]);
            entries.Up(entries.Mask[3]);

            Assert.All(entries.Mask.Take(4), button => Assert.True(button.IsChecked));
            Assert.All(entries.Visibility, button => Assert.False(button.IsChecked));
        }

        [AvaloniaFact]
        public void Press_AButtonWithoutAGroup_TogglesOnReleaseWithNoStroke()
        {
            var entries = Show();

            entries.Down(entries.Plain[0]);
            Assert.False(entries.Plain[0].IsChecked);
            Assert.False(entries.Behavior.IsStroking);
            entries.MoveTo(entries.Plain[2]);
            entries.Up(entries.Plain[2]);

            Assert.All(entries.Plain, button => Assert.False(button.IsChecked));

            entries.Down(entries.Plain[1]);
            entries.Up(entries.Plain[1]);
            Assert.True(entries.Plain[1].IsChecked);
        }

        [AvaloniaFact]
        public void Move_AfterTheRelease_PaintsNothing()
        {
            var entries = Show();

            entries.Down(entries.Visibility[0]);
            entries.Up(entries.Visibility[0]);
            entries.MoveTo(entries.Visibility[3], RawInputModifiers.None);
            entries.MoveTo(entries.Visibility[4]);

            Assert.True(entries.Visibility[0].IsChecked);
            Assert.All(entries.Visibility.Skip(1), button => Assert.False(button.IsChecked));
        }

        [AvaloniaFact]
        public void Move_WithoutThePressedMouseButton_EndsTheStroke()
        {
            var entries = Show();

            entries.Down(entries.Visibility[0]);
            entries.MoveTo(entries.Visibility[1], RawInputModifiers.None);
            entries.MoveTo(entries.Visibility[3]);

            Assert.False(entries.Behavior.IsStroking);
            Assert.False(entries.Visibility[2].IsChecked);
            Assert.False(entries.Visibility[3].IsChecked);
        }

        [AvaloniaFact]
        public void Drag_OverADisabledButton_LeavesItAndStartsNoStroke()
        {
            var entries = Show();
            entries.Visibility[2].IsEnabled = false;

            entries.Down(entries.Visibility[0]);
            entries.MoveTo(entries.Visibility[4]);
            entries.Up(entries.Visibility[4]);

            Assert.False(entries.Visibility[2].IsChecked);
            Assert.True(entries.Visibility[3].IsChecked);

            var other = Show();
            other.Visibility[0].IsEnabled = false;
            other.Down(other.Visibility[0]);
            Assert.False(other.Behavior.IsStroking);
        }

        [AvaloniaFact]
        public void Press_OutsideTheButtons_StartsNoStroke()
        {
            var entries = Show();

            entries.Window.MouseDown(new Point(190, 390), MouseButton.Left);

            Assert.False(entries.Behavior.IsStroking);
        }

        [AvaloniaFact]
        public void Drag_AStroke_OpensTheScopeFirstAndDisposesItLast()
        {
            var entries = Show();
            var log = new List<string>();
            entries.Behavior.BeginStroke = () =>
            {
                log.Add("started:" + entries.Visibility[0].IsChecked);
                return new LoggedScope(() => log.Add("ended:" + entries.Visibility[2].IsChecked));
            };

            entries.Down(entries.Visibility[0]);
            entries.MoveTo(entries.Visibility[2]);
            entries.Up(entries.Visibility[2]);

            Assert.Equal(new[] { "started:False", "ended:True" }, log);
        }

        [AvaloniaFact]
        public void Drag_AnyStrokeOrClick_OpensAndDisposesOneScope()
        {
            var entries = Show();
            var started = 0;
            var ended = 0;
            entries.Behavior.BeginStroke = () =>
            {
                started++;
                return new LoggedScope(() => ended++);
            };

            entries.Down(entries.Visibility[0]);
            entries.Up(entries.Visibility[0]);
            entries.Down(entries.Visibility[1]);
            entries.MoveTo(entries.Visibility[2]);
            entries.Up(entries.Visibility[2]);

            Assert.Equal(2, started);
            Assert.Equal(2, ended);
        }

        [AvaloniaFact]
        public void Group_SetAndCleared_SwitchesThePressModeOnAndOff()
        {
            var button = new ToggleButton();
            Assert.Equal(ClickMode.Release, button.ClickMode);

            ToggleDrag.SetGroup(button, "visibility");
            Assert.Equal(ClickMode.Press, button.ClickMode);

            ToggleDrag.SetGroup(button, null);
            Assert.Equal(ClickMode.Release, button.ClickMode);
        }

        [AvaloniaFact]
        public void Detach_DuringAStroke_EndsItAndStopsTheInput()
        {
            var entries = Show();
            var ended = 0;
            entries.Behavior.BeginStroke = () => new LoggedScope(() => ended++);

            entries.Down(entries.Visibility[0]);
            Avalonia.Xaml.Interactivity.Interaction.GetBehaviors(entries.Window).Remove(entries.Behavior);
            entries.MoveTo(entries.Visibility[3]);

            Assert.Equal(1, ended);
            Assert.False(entries.Visibility[3].IsChecked);
        }

        [AvaloniaFact]
        public void RightPress_DuringAStroke_GivesBackTheToggles()
        {
            var entries = Show();
            entries.Visibility[2].IsChecked = true;
            var log = new List<string>();
            entries.Behavior.BeginStroke = () => new LoggedScope(() => log.Add("disposed"), () => log.Add("reverted"));

            entries.Down(entries.Visibility[0]);
            entries.MoveTo(entries.Visibility[3]);
            entries.Window.MouseDown(entries.CenterOf(entries.Visibility[3]), MouseButton.Right, RawInputModifiers.LeftMouseButton);

            Assert.False(entries.Behavior.IsStroking);
            Assert.Equal(new bool?[] { false, false, true, false, false }, entries.Visibility.Select(button => button.IsChecked));
            Assert.Equal(new[] { "reverted" }, log);

            entries.Window.MouseUp(entries.CenterOf(entries.Visibility[3]), MouseButton.Right, RawInputModifiers.LeftMouseButton);
            entries.MoveTo(entries.Visibility[4]);
            entries.Up(entries.Visibility[4]);
            Assert.False(entries.Visibility[4].IsChecked);
            Assert.Equal(new[] { "reverted" }, log);
        }

        [AvaloniaFact]
        public void Escape_DuringAStroke_GivesBackTheToggles()
        {
            var entries = Show();
            var log = new List<string>();
            entries.Behavior.BeginStroke = () => new LoggedScope(() => log.Add("disposed"), () => log.Add("reverted"));

            entries.Down(entries.Visibility[0]);
            entries.MoveTo(entries.Visibility[2]);
            entries.Window.KeyPress(Key.Escape, RawInputModifiers.LeftMouseButton, PhysicalKey.Escape, null);

            Assert.False(entries.Behavior.IsStroking);
            Assert.All(entries.Visibility, button => Assert.False(button.IsChecked));
            Assert.Equal(new[] { "reverted" }, log);
        }

        private sealed class LoggedScope : IStrokeScope
        {
            private readonly Action onDispose;
            private readonly Action onRevert;

            public LoggedScope(Action onDispose) : this(onDispose, () => { })
            {
            }

            public LoggedScope(Action onDispose, Action onRevert)
            {
                this.onDispose = onDispose;
                this.onRevert = onRevert;
            }

            public void Dispose() => onDispose();

            public void Revert() => onRevert();
        }
    }
}
