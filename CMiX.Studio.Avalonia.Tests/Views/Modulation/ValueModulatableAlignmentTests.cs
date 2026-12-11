// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Positioning;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation
{
    // A slider and a drag value in one stack end their value at the same x.
    public class ValueModulatableAlignmentTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static double RightOfValue(Control view, Control root)
        {
            var border = view.GetVisualDescendants().OfType<Border>().First(b => b.Name == "mainBorder");
            return border.TranslatePoint(new Point(border.Bounds.Width, 0), root)!.Value.X;
        }

        [AvaloniaFact]
        public void Show_SliderAndDragValueInOneStack_EndTheirValueAtTheSameX()
        {
            var slider = new SliderModulatable();
            var dragValue = new DragValueModulatable();
            var stack = new StackPanelPositioned { Children = { slider, dragValue } };
            var window = windows.Add(new Window { Content = stack, Width = 400, Height = 200 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(RightOfValue(slider, stack), RightOfValue(dragValue, stack), 0.5);
        }
    }
}
