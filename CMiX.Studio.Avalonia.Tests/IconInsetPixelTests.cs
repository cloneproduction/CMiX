// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The glyph table: an icon of IconSize keeps a little free space inside its box, so the layout of a box sets the space
    // between two parts and no icon needs a margin. The chevron fits a tight box. This is the one ink test of the content panel.
    public class IconInsetPixelTests
    {
        private const double Inset = 10;
        // The free pixels at the left and the right of the ink of an icon, inside its box.
        private const int LeastFree = 1;
        private const int MostFree = 2;
        // The width of the tight box of the chevron.
        private const double ChevronBoxWidth = 8;

        private static double Token(string key) => (double)Application.Current!.FindResource(key)!;

        private static Window Open(Control target)
        {
            Canvas.SetLeft(target, Inset);
            Canvas.SetTop(target, Inset);
            var window = new Window { Width = 120, Height = 60, Background = new SolidColorBrush(Color.Parse("#FF111113")), Content = new Canvas { Children = { target } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        private static PixelRect Box(Window window, Control control)
        {
            var origin = control.TranslatePoint(new Point(0, 0), window)!.Value;
            return new PixelRect((int)Math.Round(origin.X), (int)Math.Round(origin.Y), (int)Math.Round(control.Bounds.Width), (int)Math.Round(control.Bounds.Height));
        }

        // The ink of a part in the whole window: the part shown, then transparent.
        private static PixelRect Ink(Window window, Control part)
        {
            part.Opacity = 1;
            var shown = InkFrame.Capture(window);
            part.Opacity = 0;
            var hidden = InkFrame.Capture(window);
            part.Opacity = 1;
            var ink = shown.InkIn(hidden, new PixelRect(0, 0, (int)window.Width, (int)window.Height));
            Assert.True(ink.HasValue, "The part draws no ink.");
            return ink.Value;
        }

        [AvaloniaTheory]
        [InlineData("Settings")]
        [InlineData("Folder")]
        [InlineData("Search")]
        [InlineData("Composition")]
        public void Render_AnIconOfIconSize_Leaves1To2FreeAtTheSides(string iconKey)
        {
            var icon = new AppIcon { IconKey = iconKey, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var window = Open(icon);

            var box = Box(window, icon);
            var ink = Ink(window, icon);
            window.Close();

            var size = Token("IconSize");
            Assert.Equal(size, box.Width);
            var left = ink.X - box.X;
            var right = box.Right - ink.Right;
            Assert.True(left >= LeastFree && left <= MostFree && right >= LeastFree && right <= MostFree, $"{iconKey}: {left} free at the left, {right} at the right.");
        }

        [AvaloniaTheory]
        [InlineData(false)]
        [InlineData(true)]
        public void Render_TheChevronInATightBox_DrawsInTheBoxWithNoClip(bool open)
        {
            var wide = InkOfAChevronIn(Token("ChevronSize"), open, out _);
            var tight = InkOfAChevronIn(ChevronBoxWidth, open, out var cell);

            Assert.Equal(wide.Size, tight.Size);
            Assert.True(tight.X >= cell.X && tight.Right <= cell.Right, $"Ink {tight} out of the box {cell}.");
        }

        private static PixelRect InkOfAChevronIn(double width, bool open, out PixelRect cell)
        {
            var chevron = new Chevron { IsOpen = open };
            var box = new Border { Width = width, Height = Token("ChevronSize"), Child = chevron };
            var window = Open(box);

            cell = Box(window, box);
            var ink = Ink(window, chevron);
            window.Close();
            return ink;
        }
    }
}
