// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Interaction;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    public class ScreenOfTests
    {
        private static readonly Point Offset = new(30, 20);

        private static (Window Window, Border Child) ShowChildAtOffset()
        {
            var child = new Border
            {
                Width = 100,
                Height = 50,
                Margin = new Thickness(Offset.X, Offset.Y, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
            };
            var window = TestWindow.Show(child, 400, 300);
            return (window, child);
        }

        [AvaloniaFact]
        public void Rect_ControlAtAnOffset_IsItsBoundsOnTheScreen()
        {
            var (window, child) = ShowChildAtOffset();

            var rect = ScreenOf.Rect(child);

            Assert.Equal(new PixelRect(window.PointToScreen(Offset), new PixelSize(100, 50)), rect);
        }

        [AvaloniaFact]
        public void ClientArea_Window_IsItsClientSizeOnTheScreen()
        {
            var (window, _) = ShowChildAtOffset();

            var rect = ScreenOf.ClientArea(window);

            Assert.Equal(new PixelRect(window.PointToScreen(new Point(0, 0)), new PixelSize(400, 300)), rect);
        }

        [AvaloniaFact]
        public void Pointer_MoveOverTheControl_IsThePointerOnTheScreen()
        {
            var (window, child) = ShowChildAtOffset();
            PixelPoint? seen = null;
            window.PointerMoved += (_, e) => seen = ScreenOf.Pointer(e, child);

            window.MouseMove(new Point(60, 40));

            Assert.Equal(window.PointToScreen(new Point(60, 40)), seen);
        }

        [AvaloniaFact]
        public void PlaceCursorAt_PointOfAControl_PlacesTheCursorAtItsScreenPoint()
        {
            var (window, child) = ShowChildAtOffset();
            using var spy = new CursorSpy();

            DragEditHelper.PlaceCursorAt(child, new Point(10, 5));

            var expected = window.PointToScreen(new Point(Offset.X + 10, Offset.Y + 5));
            Assert.Equal(new[] { new Point(expected.X, expected.Y) }, spy.Placed);
        }
    }
}
