// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Number;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A click to type a value puts the edit text on the pixel of the value text. The Studio runs at a display scale of 175%,
    // and the real font of the Studio gives the rounding that the owner sees.
    public class ValueEditPositionTests
    {
        // In the pixels of the monitor: the origin of the box of the text and the origin of its first glyph.
        private sealed record TextOrigins(Point ShownBox, Point EditedBox, Point ShownGlyph, Point EditedGlyph);

        private static T Part<T>(Visual root, string name) where T : Control =>
            root.GetVisualDescendants().OfType<T>().First(part => part.Name == name);

        // The shown value text, then the edit text after a click to type.
        private static TextOrigins TextOriginsInPixels(Control editor, Action startEdit, double scale)
        {
            var window = TestWindows.WindowAtScale(editor, scale);
            window.Show();
            TestServiceProviderFactory.Pump();
            var value = Part<TextBlock>(editor, "valueDisplay");
            var shownBox = value.TranslatePoint(default, window)!.Value * scale;
            var shownGlyph = value.TranslatePoint(new Point(value.TextLayout.HitTestTextPosition(0).X, 0), window)!.Value * scale;

            startEdit();
            TestServiceProviderFactory.Pump();
            window.UpdateLayout();
            var presenter = Part<TextPresenter>(editor, "PART_TextPresenter");
            var editedBox = presenter.TranslatePoint(default, window)!.Value * scale;
            var editedGlyph = presenter.TranslatePoint(new Point(presenter.TextLayout.HitTestTextPosition(0).X, 0), window)!.Value * scale;
            TestWindows.Close(window);
            return new TextOrigins(shownBox, editedBox, shownGlyph, editedGlyph);
        }

        // The boxes of the two texts start on the same pixel row. The first glyph starts in the same pixel: the edit box
        // aligns its text in a width that it rounds up to a whole unit, so a centred or a right text moves by less than one pixel.
        private static void AssertSamePixel(TextOrigins origins, double scale)
        {
            Assert.True(Math.Abs(origins.ShownBox.Y - origins.EditedBox.Y) < 0.01, $"At {scale}: {origins}.");
            Assert.True(Math.Abs(origins.ShownGlyph.X - origins.EditedGlyph.X) < 1, $"At {scale}: {origins}.");
        }

        [AvaloniaTheory]
        [InlineData(null)]
        [InlineData("DragValuePlain")]
        [InlineData("DragValueInlineCaption")]
        public void Edit_ADragValueAtAnyDisplayScale_KeepsTheTextOnTheSamePixel(string? theme)
        {
            foreach (var scale in new[] { 1.0, 1.75 })
            {
                var drag = new DragValue { Width = 200, Minimum = 0, Maximum = 10, Value = 4, Caption = "Speed" };
                if (theme is not null)
                    drag.Theme = (ControlTheme)global::Avalonia.Application.Current!.FindResource(theme)!;

                AssertSamePixel(TextOriginsInPixels(drag, () => drag.IsEditing = true, scale), scale);
            }
        }

        [AvaloniaFact]
        public void Edit_ASliderAtAnyDisplayScale_KeepsTheValueOnTheSamePixel()
        {
            foreach (var scale in new[] { 1.0, 1.75 })
            {
                var slider = new SliderCMiX { Width = 200, Minimum = 0, Maximum = 10, Value = 4, Caption = "Speed" };

                AssertSamePixel(TextOriginsInPixels(slider, () => slider.IsEditing = true, scale), scale);
            }
        }
    }
}
