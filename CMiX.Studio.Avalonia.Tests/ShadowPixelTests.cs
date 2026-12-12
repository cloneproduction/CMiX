// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Entries;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The kind icon, the toggle icon and the name of a tree row have the same shadow: the row under the lowest ink of the glyph
    // has the colour of EffectTextShadow over the background. A box that clips its content would cut that row.
    // This needs the real renderer, which TestAppBuilder starts.
    public class ShadowPixelTests
    {
        private const string Name = "Layer 1";
        private const int Tolerance = 8;
        private const double LeastCoverage = 0.5;

        private static DropShadowEffect Shadow => (DropShadowEffect)Application.Current!.FindResource("EffectTextShadow")!;

        private static int Total(InkFrame frame, InkFrame background, int x, int y)
        {
            var total = 0;
            for (var channel = 0; channel < 3; channel++)
                total += Math.Abs(frame.Channel(x, y, channel) - background.Channel(x, y, channel));
            return total;
        }

        private static PixelRect Area(Window window, Control part)
        {
            var origin = part.TranslatePoint(new Point(0, 0), window)!.Value;
            var x = (int)Math.Round(origin.X);
            var y = (int)Math.Round(origin.Y);
            return new PixelRect(x, y, (int)Math.Round(part.Bounds.Width), (int)Math.Round(part.Bounds.Height) + 4);
        }

        [AvaloniaTheory]
        [InlineData("KindIcon")]
        [InlineData("Toggle")]
        [InlineData("Name")]
        public void Render_APartOfATreeRow_DrawsTheTokenShadowRightUnderItsInk(string partName)
        {
            var eye = new AppIcon { IconKey = "Visible" };
            var content = new EntryContent { IconKey = "Composition", Text = Name, Toggles = new ToggleButton { Content = eye }, Width = 300 };
            Canvas.SetLeft(content, 10);
            Canvas.SetTop(content, 10);
            var window = new Window { Width = 320, Height = 60, Background = new SolidColorBrush(Color.Parse("#FF808080")), Content = new Canvas { Children = { content } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            Control part = partName switch
            {
                "KindIcon" => content.KindIcon!,
                "Toggle" => eye,
                _ => content.GetVisualDescendants().OfType<TextBlock>().First(block => block.Text == Name)
            };
            var area = Area(window, part);

            part.Opacity = 0;
            var hidden = InkFrame.Capture(window);
            part.Opacity = 1;
            part.Effect = null;
            var glyph = InkFrame.Capture(window);
            part.ClearValue(Visual.EffectProperty);
            var shadowed = InkFrame.Capture(window);
            window.Close();

            var ink = glyph.InkIn(hidden, area);
            Assert.True(ink.HasValue, $"{partName} draws no ink.");
            var shadow = Shadow;
            var strongest = Enumerable.Range(ink.Value.X, ink.Value.Width).SelectMany(x => Enumerable.Range(ink.Value.Y, ink.Value.Height).Select(y => Total(glyph, hidden, x, y))).Max();
            var lastRow = ink.Value.Bottom - 1;
            var columns = Enumerable.Range(ink.Value.X, ink.Value.Width).Where(x => Total(glyph, hidden, x, lastRow) >= LeastCoverage * strongest).ToList();
            Assert.NotEmpty(columns);

            Assert.Equal(shadow.Color.R, shadow.Color.G);
            var shadowRow = lastRow + (int)shadow.OffsetY;
            foreach (var x in columns)
            {
                for (var channel = 0; channel < 3; channel++)
                {
                    var alpha = shadow.Opacity * Math.Min(1.0, Total(glyph, hidden, x, lastRow) / (double)strongest);
                    var expected = hidden.Channel(x, shadowRow, channel) * (1 - alpha) + shadow.Color.R * alpha;
                    var actual = shadowed.Channel(x, shadowRow, channel);
                    Assert.True(Math.Abs(actual - expected) <= Tolerance, $"{partName}: column {x}, row {shadowRow}, channel {channel} is {actual}, the shadow is {expected:0}. The ink ends at row {lastRow}.");
                }
            }
        }
    }
}
