// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tempo;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Tempo;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Tempo;

public class PanelTempoTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly MasterBeat masterBeat = TestServiceProviderFactory.Create().GetRequiredService<MasterBeat>();

    public void Dispose() => windows.Dispose();

    private PanelTempo ShowPanel()
    {
        var view = new PanelTempo { DataContext = new MasterBeatTempo(masterBeat, LanguageScope.WatcherOf(new InterfaceState())) };
        windows.Add(new Window { Content = view, Width = 400, Height = 200 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    [AvaloniaFact]
    public void Language_ChangedTwoTimes_TranslatesTheClockSources()
    {
        var view = ShowPanel();
        var sources = view.GetVisualDescendants().OfType<ComboBox>().Single(box => box.ItemsSource is IReadOnlyList<ClockSource>);
        sources.IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();

        string?[] Names() => Enumerable.Range(0, sources.ItemCount)
            .Select(index => sources.ContainerFromIndex(index)!.GetVisualDescendants().OfType<ContentIconName>().Single().Text)
            .ToArray();

        LanguageScope.ChangeTwoTimes(
            () =>
            {
                Assert.Equal(["内部", "Link（尚不可用）", "MIDI（尚不可用）"], Names());
                Assert.Equal("时钟源：内部", ToolTip.GetTip(sources));
            },
            () =>
            {
                Assert.Equal(["Internal", "Link (not available yet)", "MIDI (not available yet)"], Names());
                Assert.Equal("Clock source: Internal", ToolTip.GetTip(sources));
            });
    }

    // The step buttons of a DragValue have a name. The Multiply button and the Divide button have none.
    private static ButtonIcon ButtonOf(PanelTempo view, string iconKey) =>
        view.GetVisualDescendants().OfType<ButtonIcon>().Single(button => button.Name is null && button.IconKey == iconKey);

    [AvaloniaFact]
    public void Show_AtTheLowestIndex_TheMultiplyButtonIsDisabledUntilADivide()
    {
        var view = ShowPanel();
        var multiply = ButtonOf(view, "Add");
        var divide = ButtonOf(view, "Sub");
        Assert.True(multiply.IsEffectivelyEnabled);

        for (var i = 0; i < 3; i++)
            masterBeat.Multiply();
        Dispatcher.UIThread.RunJobs();

        Assert.False(multiply.IsEffectivelyEnabled);
        Assert.True(divide.IsEffectivelyEnabled);

        masterBeat.Divide();
        Dispatcher.UIThread.RunJobs();

        Assert.True(multiply.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Show_AtTheHighestIndex_TheDivideButtonIsDisabledUntilAMultiply()
    {
        var view = ShowPanel();
        var multiply = ButtonOf(view, "Add");
        var divide = ButtonOf(view, "Sub");
        Assert.True(divide.IsEffectivelyEnabled);

        for (var i = 0; i < 3; i++)
            masterBeat.Divide();
        Dispatcher.UIThread.RunJobs();

        Assert.False(divide.IsEffectivelyEnabled);
        Assert.True(multiply.IsEffectivelyEnabled);

        masterBeat.Multiply();
        Dispatcher.UIThread.RunJobs();

        Assert.True(divide.IsEffectivelyEnabled);
    }
}
