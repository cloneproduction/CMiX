// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Tempo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Tempo;

public class PanelClockSourceSettingsTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Language_ChangedTwoTimes_TranslatesTheNameOfTheSource()
    {
        var view = new PanelClockSourceSettings { DataContext = TestServiceProviderFactory.Create().GetRequiredService<MasterBeatTempo>() };
        windows.Add(new Window { Content = view, Width = 400, Height = 200 }).Show();
        TestServiceProviderFactory.Pump();
        var name = view.GetVisualDescendants().OfType<TextBlock>().First();

        LanguageScope.ChangeTwoTimes(() => Assert.Equal("内部", name.Text), () => Assert.Equal("Internal", name.Text));
    }
}
