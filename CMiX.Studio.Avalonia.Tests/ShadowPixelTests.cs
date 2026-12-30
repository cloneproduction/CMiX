// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Entries;
using CMiX.UI.Themes;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// The kind icon, the toggle icon and the name of a tree row have the same shadow: the row under the lowest ink of the glyph
// has the colour of EffectTextShadow over the background. A box that clips its content would cut that row.
// This needs the real renderer, which TestAppBuilder starts.
public class ShadowPixelTests
{
    private const string Name = "Layer 1";
    private const double LeastCoverage = 0.5;

    // Skia draws the edge of a black letter thinner than the edge of a light letter. A lost row of the shadow gives 32 or more.
    private const int MostDifference = 26;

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
        TextShadow.SetBrush(part, null);
        var glyph = InkFrame.Capture(window);
        part.ClearValue(Visual.EffectProperty);
        part.ClearValue(TextShadow.BrushProperty);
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
                Assert.True(Math.Abs(actual - expected) <= MostDifference, $"{partName}: column {x}, row {shadowRow}, channel {channel} is {actual}, the shadow is {expected:0}. The ink ends at row {lastRow}.");
            }
        }
    }

    private static Control Sample(string name) => name switch
    {
        "Text" => new TextBlockShadowed { Text = "Layer 12, Wave gjpq" },
        "TwoLines" => new TextBlockShadowed { Text = "Two lines of text that wrap", Width = 100, TextWrapping = TextWrapping.Wrap },
        "ColouredRun" => new TextBlockHighlighted { Text = "Layer gjpq", HighlightText = "gj" },
        "Trimmed" => new TextBlockTrimmed { Text = "A long name of a layer that does not fit", Width = 120 },
        "Outlined" => new TextOutlined { Text = "38", OutlineBrush = Brushes.DarkBlue, OutlineThickness = 2 },
        "IconOfAGlyph" => new AppIcon { IconKey = "Visible" },
        "IconOfAGeometry" => new AppIcon { IconKey = Icons.Geometries.Keys.First() },
        "ChevronOpen" => new Chevron { IsOpen = true },
        "ChevronClosed" => new Chevron(),
        "ChevronClosedAfterItsText" => new Chevron { ClosedAngle = 90 },
        "Centred" => new TextBlockShadowed { Text = "gjpq", Width = 100, TextAlignment = TextAlignment.Center },
        "Padded" => new TextBlockShadowed { Text = "gjpq", Padding = new Thickness(8, 4) },
        "Disabled" => new TextBlockShadowed { Text = "Layer gjpq", IsEnabled = false },
        "TransparentInk" => new TextBlockShadowed { Text = "Layer gjpq", Foreground = new SolidColorBrush(Colors.White, 0.5) },
        "InADimPart" => new Border { Opacity = 0.5, Child = new TextBlockShadowed { Text = "Layer gjpq" } },
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null)
    };

    private static Window WindowOf(Control sample)
    {
        sample.Margin = new Thickness(12);
        sample.HorizontalAlignment = HorizontalAlignment.Left;
        sample.VerticalAlignment = VerticalAlignment.Top;
        return new Window { Width = 200, Height = 80, Background = Brushes.Gray, Content = new Panel { Children = { sample } } };
    }

    private static int LargestDifference(InkFrame one, InkFrame other, double scale) =>
        Enumerable.Range(0, (int)(200 * scale)).SelectMany(x => Enumerable.Range(0, (int)(80 * scale)).SelectMany(y =>
            Enumerable.Range(0, 3).Select(channel => Math.Abs(one.Channel(x, y, channel) - other.Channel(x, y, channel))))).Max();

    [AvaloniaTheory]
    [InlineData("Text", 1)]
    [InlineData("Text", 1.75)]
    [InlineData("TwoLines", 1)]
    [InlineData("TwoLines", 1.75)]
    [InlineData("ColouredRun", 1)]
    [InlineData("ColouredRun", 1.75)]
    [InlineData("Trimmed", 1)]
    [InlineData("Trimmed", 1.75)]
    [InlineData("Outlined", 1)]
    [InlineData("Outlined", 1.75)]
    [InlineData("IconOfAGlyph", 1)]
    [InlineData("IconOfAGlyph", 1.75)]
    [InlineData("IconOfAGeometry", 1)]
    [InlineData("IconOfAGeometry", 1.75)]
    [InlineData("ChevronOpen", 1)]
    [InlineData("ChevronClosed", 1)]
    [InlineData("ChevronClosed", 1.75)]
    [InlineData("ChevronClosedAfterItsText", 1)]
    [InlineData("ChevronClosedAfterItsText", 1.75)]
    [InlineData("Centred", 1)]
    [InlineData("Padded", 1.75)]
    [InlineData("Disabled", 1)]
    [InlineData("TransparentInk", 1)]
    [InlineData("InADimPart", 1)]
    [InlineData("InADimPart", 1.75)]
    public void Render_ADrawnShadow_LooksLikeTheEffect(string name, double scale)
    {
        var sample = Sample(name);
        var window = WindowOf(sample);
        window.Show();
        TestWindows.SetScale(window, scale);
        var drawn = InkFrame.Capture(window);

        var part = sample.GetSelfAndVisualDescendants().OfType<Control>().Single(control => TextShadow.GetBrush(control) is not null);
        TextShadow.SetBrush(part, null);
        var none = InkFrame.Capture(window);
        part.Effect = Shadow;
        var effect = InkFrame.Capture(window);
        window.Close();

        Assert.True(LargestDifference(none, effect, scale) > 0, "The effect draws no shadow. The test is broken.");
        var difference = LargestDifference(drawn, effect, scale);
        Assert.True(difference <= MostDifference, $"{name} at {scale}: the largest difference is {difference}.");
    }

    [AvaloniaFact]
    public void Render_TheScaleChangesWhileTheWindowIsOpen_TheShadowIsOnePixelLower()
    {
        const double Scale = 1.75;
        var changed = WindowOf(Sample("Text"));
        changed.Show();
        InkFrame.Capture(changed);
        TestWindows.SetScale(changed, Scale);
        var opened = WindowOf(Sample("Text"));
        TestWindows.SetScale(opened, Scale);
        opened.Show();

        var difference = LargestDifference(InkFrame.Capture(changed), InkFrame.Capture(opened), Scale);
        changed.Close();
        opened.Close();

        Assert.Equal(0, difference);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Render_AChevronTurns_TheShadowStaysUnderIt(bool opens)
    {
        var turned = new Chevron { IsOpen = !opens };
        var turnedWindow = WindowOf(turned);
        turnedWindow.Show();
        InkFrame.Capture(turnedWindow);
        turned.Transitions = null;
        turned.IsOpen = opens;
        var openedWindow = WindowOf(new Chevron { IsOpen = opens });
        openedWindow.Show();

        var difference = LargestDifference(InkFrame.Capture(turnedWindow), InkFrame.Capture(openedWindow), 1);
        turnedWindow.Close();
        openedWindow.Close();

        Assert.Equal(0, difference);
    }

    [AvaloniaFact]
    public void Render_AnIconChangesItsKeyAndItsSize_TheShadowFollows()
    {
        var changed = new AppIcon { IconKey = "Visible" };
        var changedWindow = WindowOf(changed);
        changedWindow.Show();
        InkFrame.Capture(changedWindow);
        changed.IconKey = "Composition";
        InkFrame.Capture(changedWindow);
        changed.Size = 24;
        var openedWindow = WindowOf(new AppIcon { IconKey = "Composition", Size = 24 });
        openedWindow.Show();

        var difference = LargestDifference(InkFrame.Capture(changedWindow), InkFrame.Capture(openedWindow), 1);
        changedWindow.Close();
        openedWindow.Close();

        Assert.Equal(0, difference);
    }
}
