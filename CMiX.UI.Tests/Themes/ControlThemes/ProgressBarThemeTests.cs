// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes;

// A ProgressBar looks as a read-only SliderCMiX with fewer parts.
public class ProgressBarThemeTests
{
    private const double BarWidth = 200;
    private const int MostVisuals = 8;

    private static ProgressBar Show(double value)
    {
        var bar = new ProgressBar { Width = BarWidth, Value = value, ShowProgressText = true, ProgressTextFormat = "{0:0.0}" };
        TestWindow.Show(bar, 300, 100);
        return bar;
    }

    private static BorderPositioned Part(Visual root, string name) => Parts.Find<BorderPositioned>(root, name);

    private static TextBlock TextOf(ProgressBar bar) => Parts.Find<TextBlock>(bar, "progressText");

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    // The place of the glyphs in the control: the box of the text without its padding.
    private static Rect GlyphBox(TextBlock text, Visual control) =>
        new Rect(text.Bounds.Size).Deflate(text.Padding).TransformToAABB(text.TransformToVisual(control)!.Value);

    [AvaloniaTheory]
    [InlineData(0, 0)]
    [InlineData(50, BarWidth / 2)]
    [InlineData(100, BarWidth)]
    public void Show_AValue_FillsItsPartOfTheWidth(double value, double expected)
    {
        var fill = Part(Show(value), "PART_Indicator");

        Assert.Equal(expected, fill.Bounds.Width);
        Assert.Equal(0, fill.Bounds.X);
    }

    [AvaloniaFact]
    public void Value_Changes_MovesTheFillAndTheText()
    {
        var bar = Show(20);

        foreach (var value in new[] { 50.0, 100.0, 0.0 })
        {
            bar.Value = value;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(BarWidth * value / 100, Part(bar, "PART_Indicator").Bounds.Width);
            Assert.Equal(string.Format("{0:0.0}", value), TextOf(bar).Text);
        }
    }

    [AvaloniaFact]
    public void Show_AFormat_GivesTheTextOfTheValue() =>
        CultureScope.Run("en-US", () => Assert.Equal("5.7", TextOf(Show(5.68)).Text));

    [AvaloniaFact]
    public void ShowProgressText_Off_ShowsNoText()
    {
        var bar = Show(50);
        Assert.True(TextOf(bar).IsEffectivelyVisible);

        bar.ShowProgressText = false;

        Assert.False(TextOf(bar).IsEffectivelyVisible);
    }

    // The fill keeps its square right side until the rest is narrower than the radius.
    [AvaloniaTheory]
    [InlineData(1, CornerSide.Start)]
    [InlineData(50, CornerSide.Start)]
    [InlineData(98, CornerSide.Start)]
    [InlineData(99, CornerSide.All)]
    [InlineData(100, CornerSide.All)]
    public void Show_AValue_GivesTheFillItsCorners(double value, CornerSide expected) =>
        Assert.Equal(expected, Part(Show(value), "PART_Indicator").Corners);

    [AvaloniaFact]
    public void Warning_AddedAndRemoved_ColorsTheText()
    {
        var bar = Show(95);
        Assert.Equal(Tokens.Color("ForegroundBrush"), ColorOf(TextOf(bar).Foreground));

        bar.Classes.Add("warning");
        Assert.Equal(Tokens.Color("StatusWarningBrush"), ColorOf(TextOf(bar).Foreground));
        Assert.Equal(Tokens.Color("SliderFillBrush"), ColorOf(Part(bar, "PART_Indicator").Background));

        bar.Classes.Remove("warning");
        Assert.Equal(Tokens.Color("ForegroundBrush"), ColorOf(TextOf(bar).Foreground));
    }

    [AvaloniaFact]
    public void Show_BesideAReadOnlySlider_HasTheSameLook()
    {
        var bar = new ProgressBar { Width = BarWidth, Maximum = 1, Value = 0.5, ShowProgressText = true, ProgressTextFormat = "{0:0.000}" };
        var slider = new SliderCMiX { Width = BarWidth, Value = 0.5, IsReadOnly = true };
        TestWindow.Show(new StackPanel { Children = { bar, slider } }, 300, 100);
        var surface = Part(bar, "surface");
        var outline = Part(bar, "outline");
        var sliderSurface = Part(slider, "sliderSurface");
        var sliderOutline = Part(slider, "sliderBorder");
        var sliderText = Parts.Find<TextBlock>(slider, "valueDisplay");

        Assert.Equal(slider.Bounds.Size, bar.Bounds.Size);
        Assert.Equal(ColorOf(sliderSurface.Background), ColorOf(surface.Background));
        Assert.Equal(ColorOf(sliderOutline.BorderBrush), ColorOf(outline.BorderBrush));
        Assert.Equal(sliderOutline.BorderThickness, outline.BorderThickness);
        Assert.Equal(sliderOutline.CornerRadius, outline.CornerRadius);
        Assert.Equal(sliderSurface.CornerRadius, surface.CornerRadius);
        Assert.Equal(sliderText.Text, TextOf(bar).Text);

        // The slider pads its text with a Border around the presenter.
        var expected = GlyphBox(sliderText, slider);
        var actual = GlyphBox(TextOf(bar), bar);
        Assert.Equal(expected.Right, actual.Right);
        Assert.Equal(expected.Top, actual.Top);
        Assert.Equal(expected.Bottom, actual.Bottom);
    }

    [AvaloniaFact]
    public void Show_ABar_HasFewVisualsAndTakesNoFocus()
    {
        var bar = Show(50);

        var count = bar.GetVisualDescendants().Count();

        Assert.True(count <= MostVisuals, $"The bar has {count} visuals.");
        Assert.False(bar.Focusable);
        Assert.Equal(0, bar.MinWidth);
    }
}
