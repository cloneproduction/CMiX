// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection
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

            // Presses the handle and moves the pointer three entries down.
            public void ResizeThreeEntriesDown() => Resize(Tokens.EntryPitch * 3);

            // Presses the handle and moves the pointer by dy.
            public void Resize(double dy)
            {
                TestWindow.Render();
                HeightAtPress = Bd.Height;
                Window.MouseMove(HandleAt(0));
                Window.MouseDown(HandleAt(0), MouseButton.Left);
                Window.MouseMove(HandleAt(dy), RawInputModifiers.LeftMouseButton);
                Dispatcher.UIThread.RunJobs();
            }
        }

        [AvaloniaFact]
        public void Resize_ThreeEntriesDown_SnapsToWholeEntries()
        {
            var scene = new Scene();

            scene.ResizeThreeEntriesDown();

            Assert.Equal(Tokens.ListHeight(Tokens.ListVisibleItems + 3), scene.Bd.Height);
        }

        [AvaloniaFact]
        public void Resize_FarUp_StopsAtTheMinimum()
        {
            var scene = new Scene();

            scene.Resize(-scene.Bd.Height * 2);

            Assert.Equal(Tokens.ListHeight(Tokens.ListVisibleItems), scene.Bd.Height);
        }

        [AvaloniaFact]
        public void RightPress_DuringAResize_GivesBackTheHeight()
        {
            var scene = new Scene();

            scene.ResizeThreeEntriesDown();
            Assert.NotEqual(scene.HeightAtPress, scene.Bd.Height);
            scene.Window.MouseDown(scene.List.TranslatePoint(new Point(20, 20), scene.Window)!.Value, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(scene.HeightAtPress, scene.Bd.Height);
        }

        [AvaloniaFact]
        public void Escape_DuringAResize_GivesBackTheHeight()
        {
            var scene = new Scene();

            scene.ResizeThreeEntriesDown();
            Assert.NotEqual(scene.HeightAtPress, scene.Bd.Height);
            scene.Window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(scene.HeightAtPress, scene.Bd.Height);
        }

        [AvaloniaFact]
        public void Show_AtRestAndUnderThePointer_HasTheOutlineOfAnInputField()
        {
            var scene = new Scene();
            var frame = Support.Parts.Find<BorderPositioned>(scene.List, "outerBorder");

            Assert.Same(Tokens.Theme("BorderOutlined"), frame.Theme);
            Assert.Equal(Tokens.Color("OutlineInputBrush"), ((ISolidColorBrush)frame.BorderBrush!).Color);
            Assert.Equal(Tokens.Color("SurfaceSubBandBrush"), ((ISolidColorBrush)frame.Background!).Color);

            PseudoClassInput.Force(frame, ":pointerover");

            Assert.Equal(Tokens.Color("OutlineInputHoverBrush"), ((ISolidColorBrush)frame.BorderBrush!).Color);
        }
    }
}
