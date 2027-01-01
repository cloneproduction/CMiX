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
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Steps;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewEasing = CMiX.Studio.Avalonia.Views.Easing;
using ViewStepModulator = CMiX.Studio.Avalonia.Views.StepModulator;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Timed;

// The card of a StepModulator: the step editor with Bipolar in its tools, Center and Width, the timing and the easing.
public class StepModulatorViewTests : IDisposable
{
    private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private StepModulator NewModulator()
    {
        _provider.GetRequiredService<BeatAnimations>().Attach();
        var blur = (Blur)_provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(StepModulator));
        return (StepModulator)blur.ModulatorManager.SelectedItem;
    }

    private ViewStepModulator Show(StepModulator modulator)
    {
        var view = new ViewStepModulator { DataContext = modulator };
        windows.Add(new Window { Content = view, Width = 400, Height = 900 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    [AvaloniaFact]
    public void Show_AStepModulator_PutsTheGraphCenterWidthTimingAndEasingInOrder()
    {
        var modulator = NewModulator();

        var view = Show(modulator);
        var sections = view.GetVisualDescendants().OfType<StackPanelSections>().First().Children;

        Assert.Equal(4, sections.Count);
        var editor = Assert.IsType<EditorStepsValue>(sections[0]);
        Assert.IsType<PanelCenterWidth>(sections[1]);
        Assert.IsType<PanelTiming>(sections[2]);
        Assert.IsType<ViewEasing>(sections[3]);
        Assert.Same(modulator.Steps, editor.Value);
        Assert.Same(modulator.StepCount, editor.Count);
        Assert.Same(modulator.Direction, editor.Direction);
        Assert.Same(modulator.Bipolar, editor.Bipolar);
        Assert.DoesNotContain(view.GetVisualDescendants().OfType<ToggleButtonCaptioned>(), t => t.Caption == "Bipolar");
    }

    [AvaloniaFact]
    public void Bipolar_CheckedAndUnchecked_ReachesTheEditor()
    {
        var modulator = NewModulator();
        var view = Show(modulator);
        var bipolar = view.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single(t => t.Name == "toggleBipolar");
        var editor = view.GetVisualDescendants().OfType<EditorSteps>().Single();
        Assert.False(editor.IsBipolar);

        bipolar.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(modulator.Bipolar.Value);
        Assert.True(editor.IsBipolar);

        bipolar.IsChecked = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(modulator.Bipolar.Value);
        Assert.False(editor.IsBipolar);
    }

    [AvaloniaTheory]
    [InlineData(StepDirection.Forward, 5, 1)]
    [InlineData(StepDirection.Backward, 5, 2)]
    [InlineData(StepDirection.Forward, 0, 0)]
    [InlineData(StepDirection.Backward, 0, 3)]
    public void Clock_AfterLoops_LightsTheBarOfTheCurrentStep(StepDirection direction, int loops, int litIndex)
    {
        var modulator = NewModulator();
        modulator.StepCount.Value = 4;
        modulator.Direction.Value = direction;
        var view = Show(modulator);
        var editor = view.GetVisualDescendants().OfType<EditorSteps>().Single();
        var beat = (AnimatedDouble)modulator.AnimatedDouble;
        var length = modulator.Timing.LengthMilliseconds(beat);

        beat.Tick(beat.ResyncMilliseconds + (loops + 0.5) * length, loops + 0.5);

        Assert.Equal((litIndex + 0.5) / 4, editor.Playhead);
        Assert.Equal(litIndex, editor.Steps!.PlayheadIndexAt(editor.Playhead));
    }

    [AvaloniaFact]
    public void IsEngineBeatLost_OnAndOffTwice_DimsTheGraph()
    {
        var modulator = NewModulator();
        var graph = Show(modulator).GetVisualDescendants().OfType<EditorSteps>().Single();
        var beat = (AnimatedDouble)modulator.AnimatedDouble;
        Assert.False(graph.IsPlayheadDimmed);

        for (var i = 0; i < 2; i++)
        {
            beat.IsEngineBeatLost = true;
            Assert.True(graph.IsPlayheadDimmed);

            beat.IsEngineBeatLost = false;
            Assert.False(graph.IsPlayheadDimmed);
        }
    }

    [AvaloniaFact]
    public void Clock_LengthNotKnown_LightsNoBar()
    {
        var modulator = NewModulator();
        modulator.Timing.Timebase.Value = Timebase.Seconds;
        modulator.Timing.Seconds.Value = 0;
        var view = Show(modulator);
        var editor = view.GetVisualDescendants().OfType<EditorSteps>().Single();
        var beat = (AnimatedDouble)modulator.AnimatedDouble;

        beat.Tick(beat.ResyncMilliseconds + 5000, 5);

        Assert.True(double.IsNaN(editor.Playhead));
        Assert.Equal(-1, editor.Steps!.PlayheadIndexAt(editor.Playhead));
    }
}
