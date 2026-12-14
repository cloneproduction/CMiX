// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The colour swatch: the opaque half and the alpha half meet with no line between them.
    public class ToggleButtonColorPixelTests
    {
        private const int Inset = 10;
        private const int Width = 48;
        private const int Height = 24;
        // The outline and its anti-aliasing take the first two and the last two pixels of a row.
        private const int Edge = 2;
        private const int Tolerance = 3;
        private static readonly Color Swatch = Color.FromRgb(0, 128, 0);

        [AvaloniaFact]
        public void Render_AnOpaqueColor_FillsTheMiddleRowWithNoLine()
        {
            var swatch = new ToggleButton
            {
                Theme = (ControlTheme)Application.Current!.FindResource("ToggleButtonColor")!,
                Width = Width,
                Height = Height,
                Background = new SolidColorBrush(Swatch),
            };
            Canvas.SetLeft(swatch, Inset);
            Canvas.SetTop(swatch, Inset);
            var window = new Window { Width = 120, Height = 60, Background = new SolidColorBrush(Color.FromRgb(255, 0, 255)), Content = new Canvas { Children = { swatch } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var frame = InkFrame.Capture(window);
            window.Close();

            var y = Inset + Height / 2;
            for (var x = Inset + Edge; x < Inset + Width - Edge; x++)
            {
                var red = frame.Channel(x, y, 0);
                var green = frame.Channel(x, y, 1);
                var blue = frame.Channel(x, y, 2);
                Assert.True(red <= Tolerance && blue <= Tolerance && Math.Abs(green - Swatch.G) <= Tolerance, $"Pixel {x - Inset} of the middle row is {red},{green},{blue}.");
            }
        }
    }
}
