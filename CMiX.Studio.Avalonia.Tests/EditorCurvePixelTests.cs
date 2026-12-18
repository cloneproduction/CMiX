// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Graphs;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The pixels that each axis of EditorCurve draws: the bands of the Time axis, and the line of the Time curve or of the tone curve.
    // This needs the real renderer, which TestAppBuilder starts.
    public class EditorCurvePixelTests
    {
        private const double EditorWidth = 300;
        private const int Reach = 2;
        private const int RedChannel = 0;
        private const int GreenChannel = 1;
        private const int BlueChannel = 2;

        private sealed record Shown(Window Window, EditorCurve Editor);

        private static Shown Show(CurveEdit curve, CurveAxis axis)
        {
            var editor = new EditorCurve { Curve = curve, Axis = axis, Width = EditorWidth, CurveBrush = Brushes.Red, Grid = TimeGrid.Seconds(2) };
            var window = new Window { Content = new Border { Padding = new Thickness(20), Child = editor }, Width = 340, Height = 400 };
            window.Show();
            return new Shown(window, editor);
        }

        // The pixel of a point of unit space in the window, with Y up.
        private static PixelPoint At(Shown shown, double x, double y)
        {
            var size = shown.Editor.Bounds.Size;
            var place = shown.Editor.TranslatePoint(new Point(x * size.Width, size.Height - y * size.Height), shown.Window)!.Value;
            return new PixelPoint((int)place.X, (int)place.Y);
        }

        private static int Shade(InkFrame frame, PixelPoint at) =>
            frame.Channel(at.X, at.Y, RedChannel) + frame.Channel(at.X, at.Y, GreenChannel) + frame.Channel(at.X, at.Y, BlueChannel);

        // True when a pixel near the place has the red of the curve.
        private static bool IsRedNear(InkFrame frame, PixelPoint at)
        {
            for (var y = at.Y - Reach; y <= at.Y + Reach; y++)
            {
                for (var x = at.X - Reach; x <= at.X + Reach; x++)
                {
                    var red = frame.Channel(x, y, RedChannel);
                    if (red > 150 && frame.Channel(x, y, GreenChannel) < 100 && frame.Channel(x, y, BlueChannel) < 100)
                        return true;
                }
            }
            return false;
        }

        // Two Corner points from (0, 0) to (1, 0.5). The bend makes the Time curve low; the tone curve is a straight line.
        private static CurveEdit BentLine()
        {
            var curve = CurveEdit.Identity();
            curve.Load(new[]
            {
                new CurvePoint(0f, 0f, CurvePointShape.Corner, 1f),
                new CurvePoint(1f, 0.5f, CurvePointShape.Corner, 0f),
            });
            return curve;
        }

        [AvaloniaFact]
        public void Render_TimeAxis_FillsTheSecondBand()
        {
            var shown = Show(CurveEdit.Identity(), CurveAxis.Time);

            var frame = InkFrame.Capture(shown.Window);

            Assert.NotEqual(Shade(frame, At(shown, 0.3125, 0.1875)), Shade(frame, At(shown, 0.8125, 0.1875)));
            shown.Window.Close();
        }

        [AvaloniaFact]
        public void Render_ValueAxis_FillsNoBand()
        {
            var shown = Show(CurveEdit.Identity(), CurveAxis.Value);

            var frame = InkFrame.Capture(shown.Window);

            Assert.Equal(Shade(frame, At(shown, 0.3125, 0.1875)), Shade(frame, At(shown, 0.8125, 0.1875)));
            shown.Window.Close();
        }

        [AvaloniaFact]
        public void Render_ABentLineInTheTimeAxis_DrawsTheBend()
        {
            var shown = Show(BentLine(), CurveAxis.Time);

            var frame = InkFrame.Capture(shown.Window);

            Assert.True(IsRedNear(frame, At(shown, 0.9, CurveEditMath.TimeAt(shown.Editor.Curve!.Points, 0.9f))));
            Assert.False(IsRedNear(frame, At(shown, 0.9, 0.45)));
            shown.Window.Close();
        }

        [AvaloniaFact]
        public void Render_ABentLineInTheValueAxis_DrawsTheToneCurve()
        {
            var shown = Show(BentLine(), CurveAxis.Value);

            var frame = InkFrame.Capture(shown.Window);

            Assert.True(IsRedNear(frame, At(shown, 0.9, 0.45)));
            Assert.False(IsRedNear(frame, At(shown, 0.9, CurveEditMath.TimeAt(shown.Editor.Curve!.Points, 0.9f))));
            shown.Window.Close();
        }
    }
}
