// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Number;
using CMiX.UI.Interaction;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The drag of a DragValue through DragGesture: a click, a drag and a cancel.
    public class DragGestureTests
    {
        private sealed class Scene : IDisposable
        {
            private readonly Func<object?, IValueDrag?>? _saved = InteractionHost.BeginDragHandler;
            private readonly CursorSpy _cursor = new();

            public DragValue Drag { get; } = new() { Width = 300, Height = 30, Minimum = -10, Maximum = 10, Value = 0, LargeChange = 0.01 };
            public Window Window { get; }
            public Point Press { get; }

            public Scene()
            {
                InteractionHost.BeginDragHandler = null;
                Window = TestWindow.ShowWithoutClips(Drag, 400, 200);
                var border = Parts.Find<Border>(Drag, "borderValueDisplay");
                Press = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), Window)!.Value;
            }

            public void Down()
            {
                Window.MouseMove(Press);
                Window.MouseDown(Press, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
            }

            public void MoveTo(double x)
            {
                Window.MouseMove(new Point(Press.X + x, Press.Y));
                Dispatcher.UIThread.RunJobs();
            }

            public void Up(double x)
            {
                Window.MouseUp(new Point(Press.X + x, Press.Y), MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
            }

            public void Dispose()
            {
                InteractionHost.BeginDragHandler = _saved;
                _cursor.Dispose();
            }
        }

        [AvaloniaFact]
        public void Release_WithoutAMove_StartsTheEdit()
        {
            using var scene = new Scene();

            scene.Down();
            scene.Up(0);

            Assert.True(scene.Drag.IsEditing);
            Assert.Equal(0, scene.Drag.Value);
            Assert.DoesNotContain(":pressed", scene.Drag.Classes);
        }

        [AvaloniaFact]
        public void Drag_PastTheThreshold_ChangesTheValueByTheWholeMove()
        {
            using var scene = new Scene();
            var scaling = TopLevel.GetTopLevel(scene.Drag)?.RenderScaling ?? 1;

            scene.Down();
            scene.MoveTo(10);
            scene.MoveTo(30);
            scene.Up(30);

            Assert.Equal(30 * scaling * 0.01, scene.Drag.Value, 9);
            Assert.False(scene.Drag.IsEditing);
        }

        [AvaloniaFact]
        public void RightPress_DuringADrag_PutsBackTheStartValueWithoutAnUndoHost()
        {
            using var scene = new Scene();

            scene.Down();
            scene.MoveTo(20);
            scene.MoveTo(40);
            Assert.NotEqual(0, scene.Drag.Value);

            scene.Window.MouseDown(new Point(scene.Press.X + 40, scene.Press.Y), MouseButton.Right);
            scene.Window.MouseUp(new Point(scene.Press.X + 40, scene.Press.Y), MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
            scene.MoveTo(60);
            scene.Up(60);

            Assert.Equal(0, scene.Drag.Value);
            Assert.DoesNotContain(":pressed", scene.Drag.Classes);
            Assert.False(scene.Drag.IsEditing);
        }
    }
}
