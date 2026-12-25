// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Themes.Styles;

// The caption of a color selector is the label of its value. UserControlModulatableTests tests the Modulatable editors.
public class CaptionStylesTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly Keying keying = (Keying)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Keying));

    public void Dispose() => windows.Dispose();

    private void Show(SelectorColor selector)
    {
        windows.Add(new Window { Content = selector, Width = 400, Height = 100 }).Show();
        TestServiceProviderFactory.Pump();
    }

    private static string? ShownCaption(SelectorColor selector) =>
        selector.GetVisualDescendants().OfType<ContentCaptioned>().Single().Caption;

    [AvaloniaFact]
    public void Caption_NotSetOnAColorSelector_IsTheLabelOfTheValue()
    {
        var selector = new SelectorColor { DataContext = keying.KeyColor };

        Show(selector);

        Assert.Equal("Key Color", selector.Caption);
        Assert.Equal("Key Color", ShownCaption(selector));
    }

    [AvaloniaFact]
    public void Caption_WrittenOnAColorSelector_WinsAndKeepsTheLabelOfTheValue()
    {
        var selector = new SelectorColor { Caption = "Other", DataContext = keying.KeyColor };

        Show(selector);

        Assert.Equal("Other", ShownCaption(selector));
        Assert.Equal("Key Color", keying.KeyColor.Label);
    }
}
