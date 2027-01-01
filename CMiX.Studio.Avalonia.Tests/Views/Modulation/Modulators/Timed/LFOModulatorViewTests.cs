// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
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
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Controls.Number;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using VL.Lib.Mathematics;
using Xunit;
using ComboBoxEnumValue = CMiX.Studio.Avalonia.Views.ComboBoxEnumValue;
using ViewEasing = CMiX.Studio.Avalonia.Views.Easing;
using ViewLFOModulator = CMiX.Studio.Avalonia.Views.LFOModulator;
using ViewQuantize = CMiX.Studio.Avalonia.Views.Quantize;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Timed;

// The card of an LFO: the read-only graph of its wave, its Timing, Center and Width, Wave Type, Easing, Phase and Quantize.
public class LFOModulatorViewTests : IDisposable
{
    private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private LFOModulator NewModulator()
    {
        _provider.GetRequiredService<BeatAnimations>().Attach();
        return NewModulatorWithNoClock();
    }

    // With no beat clock, the graph shows no playhead.
    private LFOModulator NewModulatorWithNoClock() => NewModulatorOf(_provider);

    private static LFOModulator NewModulatorOf(IServiceProvider provider)
    {
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        return (LFOModulator)blur.ModulatorManager.SelectedItem;
    }

    private sealed record Shown(Window Window, ViewLFOModulator View, EditorCurve Graph);

    private Shown Show(LFOModulator modulator)
    {
        var view = new ViewLFOModulator { DataContext = modulator };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 900 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return new Shown(window, view, view.FindControl<EditorCurve>("graphWave")!);
    }

    private static float YAt(EditorCurve graph, float x) => graph.Curve!.Points.OrderBy(point => Math.Abs(point.X - x)).First().Y;

    [AvaloniaFact]
    public void Show_AnLFO_PutsTheGraphRangeTimingWaveTypeEasingPhaseAndQuantizeInOrder()
    {
        var shown = Show(NewModulator());
        var sections = shown.View.GetVisualDescendants().OfType<StackPanelSections>().First().Children;

        Assert.Same(shown.Graph, sections[0]);
        Assert.IsType<PanelCenterWidth>(sections[1]);
        Assert.IsType<PanelTiming>(sections[2]);
        Assert.Equal("Wave Type", Assert.IsType<ComboBoxEnumValue>(sections[3]).Caption);
        Assert.IsType<ViewEasing>(sections[4]);
        Assert.Equal("Phase", Assert.IsType<DragValue>(sections[5]).Caption);
        Assert.IsType<ViewQuantize>(sections[6]);
        Assert.Equal(7, sections.Count);
    }

    [AvaloniaFact]
    public void Graph_OfAnLFO_IsReadOnlyOnTheTimeAxisWithNoSelectedPoint()
    {
        var shown = Show(NewModulator());

        Assert.True(shown.Graph.IsReadOnly);
        Assert.Equal(CurveAxis.Time, shown.Graph.Axis);
        Assert.NotNull(shown.Graph.Curve);
        Assert.Empty(shown.Graph.Curve!.Selection);
    }

    [AvaloniaFact]
    public void WaveType_Changed_RefreshesTheCurveOfTheGraph()
    {
        var modulator = NewModulator();
        var shown = Show(modulator);
        Assert.Equal(1f, YAt(shown.Graph, 0.5f), 3);

        modulator.WaveType.Value = WaveType.Sawtooth;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0f, shown.Graph.Curve!.Points[0].Y, 3);
        Assert.Equal(1f, shown.Graph.Curve.Points[^1].Y, 3);
        Assert.Equal(0.5f, YAt(shown.Graph, 0.5f), 3);
    }

    [AvaloniaFact]
    public void Easing_TurnedOn_BendsTheCurveOfTheGraph()
    {
        var modulator = NewModulator();
        modulator.WaveType.Value = WaveType.Sawtooth;
        var shown = Show(modulator);

        modulator.Easing.Transition.Value = TweenerTransition.Quad;
        modulator.Easing.Mode.Value = TweenerMode.In;
        modulator.Easing.IsEnabled.Value = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0.25f, YAt(shown.Graph, 0.5f), 3);
    }

    [AvaloniaFact]
    public void Easing_ThatOvershoots_GivesTheGraphPointsInsideZeroToOne()
    {
        var modulator = NewModulator();
        modulator.WaveType.Value = WaveType.Sawtooth;
        var shown = Show(modulator);

        modulator.Easing.Transition.Value = TweenerTransition.Back;
        modulator.Easing.Mode.Value = TweenerMode.In;
        modulator.Easing.IsEnabled.Value = true;
        Dispatcher.UIThread.RunJobs();

        Assert.All(shown.Graph.Curve!.Points, point => Assert.InRange(point.Y, 0f, 1f));
        Assert.Contains(shown.Graph.Curve.Points, point => point.X > 0f && point.Y == 0f);
    }

    [AvaloniaFact]
    public void Playhead_OfTheGraph_IsThePlayheadOfTheModulatorAndFollowsThePhase()
    {
        var modulator = NewModulator();
        var shown = Show(modulator);
        Assert.Equal(modulator.PlayheadAt(modulator.AnimatedDouble.ElapsedMilliseconds), shown.Graph.Playhead);

        modulator.Phase.Value = 0.5f;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(modulator.PlayheadAt(modulator.AnimatedDouble.ElapsedMilliseconds), shown.Graph.Playhead);
    }

    [AvaloniaFact]
    public void LFO_WithTheBeatsOfTheEngine_HasThePlayheadOfTheEngine()
    {
        using var engine = new FakeEngineBeats();
        var modulator = NewModulatorOf(engine.Provider);
        modulator.Phase.Value = 0.5f;
        var shown = Show(modulator);

        foreach (var beats in new[] { 1260.3, 7.85 })
        {
            engine.Advance(16);
            engine.Receive(beats);
            engine.Animations.Tick();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal((beats + 0.5) % 1, shown.Graph.Playhead, 9);
        }
    }

    [AvaloniaFact]
    public void IsEngineBeatLost_OnAndOffTwice_DimsTheGraphAlsoOnANewBeat()
    {
        using var engine = new FakeEngineBeats();
        var modulator = NewModulatorOf(engine.Provider);
        var shown = Show(modulator);
        Assert.False(shown.Graph.IsPlayheadDimmed);

        foreach (var beats in new[] { 1260.3, 7.85 })
        {
            engine.Receive(beats);
            engine.Animations.Tick();
            Assert.False(shown.Graph.IsPlayheadDimmed);

            engine.Advance(1000);
            engine.Animations.Tick();
            Assert.True(shown.Graph.IsPlayheadDimmed);

            var old = modulator.AnimatedDouble;
            modulator.Divide();
            Dispatcher.UIThread.RunJobs();
            Assert.NotSame(old, modulator.AnimatedDouble);
            Assert.True(shown.Graph.IsPlayheadDimmed);
        }

        engine.Receive(4.5);
        engine.Animations.Tick();
        Assert.False(shown.Graph.IsPlayheadDimmed);
    }

    [AvaloniaFact]
    public void Timebase_SetToSeconds_ShowsTheSecondsOnTheGridOfTheGraph()
    {
        var modulator = NewModulator();
        var shown = Show(modulator);

        modulator.Timing.Seconds.Value = 3;
        modulator.Timing.Timebase.Value = Timebase.Seconds;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(TimeGrid.Seconds(3), shown.Graph.Grid);
    }

    // An editable graph draws a mark on each point. A read-only graph draws only the line, so the two frames differ.
    [AvaloniaFact]
    public void Render_AReadOnlyGraph_DrawsNoMarkOnThePoints()
    {
        var shown = Show(NewModulatorWithNoClock());
        var bounds = shown.Graph.Bounds;
        var origin = shown.Graph.TranslatePoint(new Point(), shown.Window)!.Value;
        var area = new PixelRect((int)origin.X, (int)origin.Y, (int)bounds.Width, (int)bounds.Height);
        var readOnly = InkFrame.Capture(shown.Window);

        shown.Graph.IsReadOnly = false;
        var editable = InkFrame.Capture(shown.Window);

        Assert.NotNull(editable.InkIn(readOnly, area));
    }
}
