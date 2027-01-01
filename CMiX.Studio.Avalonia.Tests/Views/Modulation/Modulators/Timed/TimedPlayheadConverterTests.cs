// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Steps;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewCurveModulator = CMiX.Studio.Avalonia.Views.CurveModulator;
using ViewLFOModulator = CMiX.Studio.Avalonia.Views.LFOModulator;
using ViewStepModulator = CMiX.Studio.Avalonia.Views.StepModulator;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Timed;

// The line of a modulator on its card. One beat is 1000 ms.
public sealed class TimedPlayheadConverterTests : IDisposable
{
    private readonly FakeEngineBeats engine = new();

    private readonly TestWindows windows = new();

    public void Dispose()
    {
        windows.Dispose();
        engine.Dispose();
    }

    [AvaloniaTheory]
    [InlineData(typeof(LFOModulator), Timebase.Seconds)]
    [InlineData(typeof(LFOModulator), Timebase.Beats)]
    [InlineData(typeof(CurveModulator), Timebase.Seconds)]
    [InlineData(typeof(CurveModulator), Timebase.Beats)]
    [InlineData(typeof(StepModulator), Timebase.Seconds)]
    [InlineData(typeof(StepModulator), Timebase.Beats)]
    public void Convert_AfterAResyncInPause_IsTheStart(Type type, Timebase timebase)
    {
        var view = Show(type, timebase);
        TickAt(0);
        var start = PlayheadOf(view);

        for (var round = 1; round <= 2; round++)
        {
            engine.Advance(3300);
            TickAt(3.3);
            engine.MasterBeat.Pause.Value = true;
            TickAt(3.3);
            Assert.NotEqual(start, PlayheadOf(view), 3);

            engine.MasterBeat.Resync.ClickCommand.Execute(null);
            engine.Advance(20);
            TickAt(0);
            Assert.Equal(start, PlayheadOf(view), 6);

            engine.MasterBeat.Pause.Value = false;
        }
    }

    // The engine sends its beats, then the clock of the Studio ticks.
    private void TickAt(double beats)
    {
        engine.Receive(beats);
        engine.Animations.Tick();
        Dispatcher.UIThread.RunJobs();
    }

    private Control Show(Type type, Timebase timebase)
    {
        var blur = (Blur)engine.Provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(type);
        var modulator = (TimedModulatorBase)blur.ModulatorManager.SelectedItem;
        modulator.Timing.Timebase.Value = timebase;
        modulator.Timing.Seconds.Value = 1;

        var view = NewViewOf(modulator);
        windows.Add(new Window { Content = view, Width = 400, Height = 900 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    private static Control NewViewOf(TimedModulatorBase modulator) => modulator switch
    {
        LFOModulator => new ViewLFOModulator { DataContext = modulator },
        CurveModulator => new ViewCurveModulator { DataContext = modulator },
        _ => new ViewStepModulator { DataContext = modulator },
    };

    private static double PlayheadOf(Control view)
    {
        if (view is ViewStepModulator)
            return view.GetVisualDescendants().OfType<EditorSteps>().Single().Playhead;

        return view.GetVisualDescendants().OfType<EditorCurve>().Single().Playhead;
    }
}
