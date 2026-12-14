// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Number;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The - and + of a value fill the end of the field inside its outline: SurfaceRaisedBrush under the pointer,
    // SurfaceRaisedHoverBrush while pressed. The outline of the field stays.
    public class DragValueButtonPixelTests
    {
        private const int Inset = 10;
        private const int Width = 120;
        private const int Height = 24;
        private const int Middle = Height / 2;
        private const int Tolerance = 3;

        private sealed record Shown(Window Window, DragValue Value);

        private static Shown Show()
        {
            var value = new DragValue { Width = Width, Theme = (ControlTheme)Application.Current!.FindResource("DragValuePlain")! };
            Canvas.SetLeft(value, Inset);
            Canvas.SetTop(value, Inset);
            var window = new Window { Width = 200, Height = 60, Background = new SolidColorBrush(Color.Parse("#FF111113")), Content = new Canvas { Children = { value } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return new Shown(window, value);
        }

        private static Point CentreOf(Shown shown, string name)
        {
            var part = shown.Value.GetVisualDescendants().OfType<Control>().First(child => child.Name == name);
            return part.TranslatePoint(new Point(part.Bounds.Width / 2, part.Bounds.Height / 2), shown.Window)!.Value;
        }

        private static void MoveTo(Shown shown, Point at)
        {
            shown.Window.MouseMove(at);
            Dispatcher.UIThread.RunJobs();
        }

        private static Color Token(string key) => ((ISolidColorBrush)Application.Current!.FindResource(key)!).Color;

        private static Color PixelAt(InkFrame frame, int x, int y) =>
            Color.FromRgb((byte)frame.Channel(Inset + x, Inset + y, 0), (byte)frame.Channel(Inset + x, Inset + y, 1), (byte)frame.Channel(Inset + x, Inset + y, 2));

        private static void AssertColor(Color expected, Color measured, string where) =>
            Assert.True(Math.Abs(expected.R - measured.R) <= Tolerance && Math.Abs(expected.G - measured.G) <= Tolerance && Math.Abs(expected.B - measured.B) <= Tolerance,
                $"{where}: expected {expected}, measured {measured}.");

        [AvaloniaTheory]
        [InlineData("SubButton", 2)]
        [InlineData("AddButton", Width - 3)]
        public void Hover_AButton_FillsTheEndOfTheFieldInsideTheOutline(string name, int fillX)
        {
            var shown = Show();
            MoveTo(shown, CentreOf(shown, "PART_Display"));
            var field = InkFrame.Capture(shown.Window);

            MoveTo(shown, CentreOf(shown, name));
            var hovered = InkFrame.Capture(shown.Window);
            shown.Window.Close();

            AssertColor(Token("SurfaceRaisedBrush"), PixelAt(hovered, fillX, Middle), "The fill");
            AssertColor(PixelAt(field, 0, Middle), PixelAt(hovered, 0, Middle), "The left outline");
            AssertColor(PixelAt(field, Width - 1, Middle), PixelAt(hovered, Width - 1, Middle), "The right outline");
            AssertColor(PixelAt(field, fillX, 0), PixelAt(hovered, fillX, 0), "The top outline");
        }

        [AvaloniaTheory]
        [InlineData("SubButton", 2)]
        [InlineData("AddButton", Width - 3)]
        public void Press_AButton_FillsTheEndOfTheFieldWithThePressedFill(string name, int fillX)
        {
            var shown = Show();
            var centre = CentreOf(shown, name);
            MoveTo(shown, centre);
            shown.Window.MouseDown(centre, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            var pressed = InkFrame.Capture(shown.Window);
            shown.Window.MouseUp(centre, MouseButton.Left);
            shown.Window.Close();

            AssertColor(Token("SurfaceRaisedHoverBrush"), PixelAt(pressed, fillX, Middle), "The fill");
        }
    }
}
