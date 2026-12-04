// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The resize of a list is a temporary mode: Escape and a right press give back the height of the press.
    public class ListBoxCMiXTests
    {
        private sealed class Scene
        {
            public ListBoxCMiX List { get; }
            public Window Window { get; }
            public Border Bd { get; }
            public double HeightAtPress { get; private set; }

            public Scene()
            {
                List = new ListBoxCMiX
                {
                    MinItemCount = Tokens.ListVisibleItems,
                    ItemsSource = Enumerable.Range(1, 30).Select(i => "Item " + i).ToList(),
                    ItemTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = text }),
                };
                Window = TestWindow.Show(List, 400, 800);
                Bd = List.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Bd");
            }

            private Point HandleAt(double dy)
            {
                var handle = List.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "resizeBorder");
                var center = new Point(handle.Bounds.Width / 2, handle.Bounds.Height / 2 + dy);
                return handle.TranslatePoint(center, Window)!.Value;
            }

            // Presses the handle and moves the pointer three rows down.
            public void ResizeThreeRowsDown()
            {
                TestWindow.Render();
                HeightAtPress = Bd.Height;
                Window.MouseMove(HandleAt(0));
                Window.MouseDown(HandleAt(0), MouseButton.Left);
                Window.MouseMove(HandleAt(Tokens.RowPitch * 3), RawInputModifiers.LeftMouseButton);
                Dispatcher.UIThread.RunJobs();
            }
        }

        [AvaloniaFact]
        public void RightPress_DuringAResize_GivesBackTheHeight()
        {
            var scene = new Scene();

            scene.ResizeThreeRowsDown();
            Assert.NotEqual(scene.HeightAtPress, scene.Bd.Height);
            scene.Window.MouseDown(scene.List.TranslatePoint(new Point(20, 20), scene.Window)!.Value, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(scene.HeightAtPress, scene.Bd.Height);
        }

        [AvaloniaFact]
        public void Escape_DuringAResize_GivesBackTheHeight()
        {
            var scene = new Scene();

            scene.ResizeThreeRowsDown();
            Assert.NotEqual(scene.HeightAtPress, scene.Bd.Height);
            scene.Window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(scene.HeightAtPress, scene.Bd.Height);
        }
    }
}
