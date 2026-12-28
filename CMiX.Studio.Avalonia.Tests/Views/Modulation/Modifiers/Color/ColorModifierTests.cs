// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Colors;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Choices;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ColorModifier = CMiX.Core.Modulation.Modifiers.ColorModifier;
using ViewColorModifier = CMiX.Studio.Avalonia.Views.ColorModifier;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modifiers.Color;

// The rows of the Color card.
public class ColorModifierTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static double RightOf(Control control, Control root) =>
        control.TranslatePoint(new Point(control.Bounds.Width, 0), root)!.Value.X;

    [AvaloniaFact]
    public void Show_TheColorModeRowAndTheValueRows_EndTheirValueAtTheSameX()
    {
        var modifier = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ColorModifier));
        var view = new ViewColorModifier { DataContext = modifier };
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();

        var list = view.GetVisualDescendants().OfType<ListBoxCaptioned>().Single(row => row.Caption == "Color Mode")
            .GetVisualDescendants().OfType<ListBox>().Single();
        var value = view.GetVisualDescendants().OfType<DragValueModulatable>().First()
            .GetVisualDescendants().OfType<Border>().First(border => border.Name == "mainBorder");

        Assert.Equal(RightOf(value, view), RightOf(list, view), 0.5);
    }

    [AvaloniaTheory]
    [InlineData(ColorMode.RGB, "Red", "Green", "Blue")]
    [InlineData(ColorMode.HSV, "Hue", "Saturation", "Value")]
    [InlineData(ColorMode.HSL, "Hue", "Saturation", "Lightness")]
    public void ColorMode_Changed_NamesTheFirstThreeRowsAndKeepsAlpha(ColorMode mode, string first, string second, string third)
    {
        var modifier = (ColorModifier)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ColorModifier));
        var view = new ViewColorModifier { DataContext = modifier };
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();

        modifier.ColorMode.Value = mode;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([first, second, third, "Alpha"], ModulatableCaptions.Of(view));
    }

    // The V of HSV is a brightness, and not a number.
    [AvaloniaFact]
    public void ColorMode_HsvInChinese_NamesTheThirdRowBrightness()
    {
        var modifier = (ColorModifier)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ColorModifier));
        modifier.ColorMode.Value = ColorMode.HSV;

        LanguageScope.RunInChinese(() =>
        {
            var view = new ViewColorModifier { DataContext = modifier };
            windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
            Dispatcher.UIThread.RunJobs();

            Assert.Contains("亮度", VisibleTexts.Of(view));
            Assert.DoesNotContain("值", VisibleTexts.Of(view));
        });
    }
}
