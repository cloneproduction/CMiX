// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Timed;

// The pulse of the beat row blinks on the beat clock of the modulator, not on the clock of the master beat.
public class PanelBeatTests : IDisposable
{
    private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_AnLFOWithBeatIndexOne_TicksItsBeatClockAndBlinksOnIt()
    {
        var beatAnimations = _provider.GetRequiredService<BeatAnimations>();
        beatAnimations.Attach();
        var blur = (Blur)_provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var modulator = (LFOModulator)blur.ModulatorManager.SelectedItem;
        modulator.BeatIndex.Value = 1;
        var view = new PanelBeat { DataContext = modulator };
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();

        var beat = (AnimatedDouble)modulator.AnimatedDouble;
        Assert.NotSame(modulator.MasterBeat.AnimatedDouble, beat);
        Assert.True(beat.IsObserved);

        beatAnimations.Tick();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(beat.AnimationPosition, view.FindControl<Border>("borderPulse")!.Opacity, 6);
    }

    // An icon button writes its tooltip again when its command arrives, so the test gives the panel a modulator.
    [AvaloniaTheory]
    [InlineData("Add", "Twice as fast")]
    [InlineData("Sub", "Half as fast")]
    public void Hover_ASpeedButtonOfAModulator_OpensItsTooltip(string iconKey, string expected)
    {
        var blur = (Blur)_provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var view = new PanelBeat { DataContext = blur.ModulatorManager.SelectedItem };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 400 });
        window.Show();
        window.Settle();
        var button = view.GetVisualDescendants().OfType<ButtonIcon>().Single(candidate => candidate.IconKey == iconKey);
        ToolTip.SetShowDelay(button, 0);

        window.Hover(button);

        Assert.Equal(expected, ToolTip.GetTip(button));
        Assert.True(ToolTip.GetIsOpen(button));
        ToolTip.SetIsOpen(button, false);
    }

    [AvaloniaFact]
    public void ResetCommand_AfterTwoDivides_PutsTheBeatIndexBackAsOneUndoStep()
    {
        var blur = (Blur)_provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var modulator = (LFOModulator)blur.ModulatorManager.SelectedItem;
        var view = new PanelBeat { DataContext = modulator };
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();
        var row = view.GetVisualDescendants().OfType<ContentCaptioned>().Single();
        Assert.Same(modulator.BeatIndex.ResetCommand, row.ResetCommand);
        modulator.Divide();
        modulator.Divide();

        row.ResetCommand!.Execute(null);
        Assert.Equal(0, modulator.BeatIndex.Value);

        _provider.GetRequiredService<TransactionManager>().Undo();
        Assert.Equal(2, modulator.BeatIndex.Value);
    }
}
