// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewModifierModeSelector = CMiX.Studio.Avalonia.Views.ModifierModeSelector;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modifiers;

// The Type row of a spread modifier.
public class ModifierModeSelectorTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_TheTypeRow_HasNoCaptionOfItsOwn()
    {
        var modifier = (LinearModifier)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(LinearModifier));
        var view = new ViewModifierModeSelector { DataContext = modifier.ModifierModeSelector };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 100 });
        window.Show();
        window.Settle();

        Assert.Equal(string.Empty, view.Caption);
        Assert.True(string.IsNullOrEmpty(ControlTitle.Of(view)));
        Assert.Equal(["Type", "Per Instance", "To Spread"], VisibleTexts.Of(view));
    }
}
