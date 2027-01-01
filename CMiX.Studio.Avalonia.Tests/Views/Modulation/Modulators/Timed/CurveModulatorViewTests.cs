// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Curves;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Number;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewCurveModulator = CMiX.Studio.Avalonia.Views.CurveModulator;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Timed;

// The card of a CurveModulator: the time editor of its curve, its mode, its length and its playhead.
public class CurveModulatorViewTests : IDisposable
{
    private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private CurveModulator NewModulator()
    {
        _provider.GetRequiredService<BeatAnimations>().Attach();
        var blur = (Blur)_provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(CurveModulator));
        return (CurveModulator)blur.ModulatorManager.SelectedItem;
    }

    private EditorCurveValue ShowEditor(CurveModulator modulator)
    {
        var view = new ViewCurveModulator { DataContext = modulator };
        windows.Add(new Window { Content = view, Width = 400, Height = 900 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view.GetVisualDescendants().OfType<EditorCurveValue>().Single();
    }

    [AvaloniaFact]
    public void Show_ANewModulator_EditsTheCurveOnTheTimeAxis()
    {
        var modulator = NewModulator();

        var editor = ShowEditor(modulator);

        Assert.Same(modulator.Curve, editor.Value);
        Assert.Equal(CurveAxis.Time, editor.Axis);
        Assert.Same(CurvePresets.Time, editor.Presets);
    }

    [AvaloniaFact]
    public void Mode_SetToOnceAndBack_ThePlayheadWaitsAtTheEndInOnce()
    {
        var modulator = NewModulator();
        var editor = ShowEditor(modulator);
        Assert.Equal(modulator.PlayheadAt(modulator.AnimatedDouble.ElapsedMilliseconds), editor.Playhead);

        modulator.Mode.Value = CurvePlayMode.Once;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1d, editor.Playhead);

        modulator.Mode.Value = CurvePlayMode.Loop;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(modulator.PlayheadAt(modulator.AnimatedDouble.ElapsedMilliseconds), editor.Playhead);
    }

    [AvaloniaFact]
    public void Playhead_InPause_HoldsAndMovesAgainAfterPlay()
    {
        var modulator = NewModulator();
        var editor = ShowEditor(modulator);
        TickAfterAWait();
        modulator.MasterBeat.Pause.Value = true;
        TickAfterAWait();
        var held = editor.Playhead;

        TickAfterAWait();
        Assert.Equal(held, editor.Playhead);

        modulator.MasterBeat.Pause.Value = false;
        TickAfterAWait();
        Assert.NotEqual(held, editor.Playhead);
    }

    [AvaloniaFact]
    public void IsEngineBeatLost_OnAndOffTwice_DimsTheGraph()
    {
        var modulator = NewModulator();
        var graph = ShowEditor(modulator).GetVisualDescendants().OfType<EditorCurve>().Single();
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
    public void Play_InPauseInOnce_StartsThePlayheadWhenTheClockGoesOn()
    {
        var modulator = NewModulator();
        modulator.Mode.Value = CurvePlayMode.Once;
        modulator.Timing.Timebase.Value = Timebase.Seconds;
        modulator.Timing.Seconds.Value = 60;
        var editor = ShowEditor(modulator);
        modulator.MasterBeat.Pause.Value = true;
        TickAfterAWait();

        modulator.Play.ClickCommand.Execute(null);
        TickAfterAWait();
        Assert.Equal(0d, modulator.PlayheadAt(modulator.AnimatedDouble.ElapsedMilliseconds));
        Assert.Equal(1d, editor.Playhead);

        modulator.MasterBeat.Pause.Value = false;
        TickAfterAWait();
        Assert.InRange(editor.Playhead, double.Epsilon, 0.5);
    }

    private void TickAfterAWait()
    {
        Thread.Sleep(20);
        _provider.GetRequiredService<BeatAnimations>().Tick();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Mode_InLoopOnDifferentEnds_KeepsTheEndsInTheCoreAndInTheEditor()
    {
        var modulator = NewModulator();
        modulator.Curve.Value = Curve.Identity();

        var editor = ShowEditor(modulator);
        Assert.Equal(CurvePlayMode.Loop, modulator.Mode.Value);
        AssertEndsAreZeroAndOne(modulator, editor);

        modulator.Mode.Value = CurvePlayMode.Once;
        Dispatcher.UIThread.RunJobs();
        modulator.Mode.Value = CurvePlayMode.Loop;
        Dispatcher.UIThread.RunJobs();
        AssertEndsAreZeroAndOne(modulator, editor);
    }

    private static void AssertEndsAreZeroAndOne(CurveModulator modulator, EditorCurveValue editor)
    {
        var sync = (CurveEditSync)editor.GetVisualDescendants().OfType<EditorCurve>().Single().DataContext!;

        Assert.Equal(Curve.Identity(), modulator.Curve.Value);
        Assert.Equal(Curve.Identity(), CurveEditSync.CurveOf(sync.Editor.Points));
    }

    [AvaloniaFact]
    public void OnceToggle_OnAndOff_SetsTheModeAndTurnsTriggerOnInOnceOnly()
    {
        var modulator = NewModulator();
        var editor = ShowEditor(modulator);
        var view = editor.GetVisualAncestors().OfType<ViewCurveModulator>().Single();
        var once = view.FindControl<ToggleButton>("onceToggle")!;
        var trigger = view.FindControl<Control>("triggerButton")!;
        Assert.False(once.IsChecked);
        Assert.False(trigger.IsEnabled);

        for (var i = 0; i < 2; i++)
        {
            Click(once);
            Assert.Equal(CurvePlayMode.Once, modulator.Mode.Value);
            Assert.True(once.IsChecked);
            Assert.True(trigger.IsEnabled);

            Click(once);
            Assert.Equal(CurvePlayMode.Loop, modulator.Mode.Value);
            Assert.False(once.IsChecked);
            Assert.False(trigger.IsEnabled);
        }
    }

    private static void Click(Control control) =>
        PopupMouse.Click((Window)TopLevel.GetTopLevel(control)!, control, MouseButton.Left);

    [AvaloniaFact]
    public void OnceToggle_ClickedThenOneUndo_BringsTheModeBack()
    {
        var modulator = NewModulator();
        var editor = ShowEditor(modulator);
        var once = editor.GetVisualAncestors().OfType<ViewCurveModulator>().Single().FindControl<ToggleButton>("onceToggle")!;
        Click(once);
        Assert.Equal(CurvePlayMode.Once, modulator.Mode.Value);

        _provider.GetRequiredService<TransactionManager>().Undo();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(CurvePlayMode.Loop, modulator.Mode.Value);
        Assert.False(once.IsChecked);
    }

    [AvaloniaFact]
    public void OnceToggle_CtrlAndWheel_FlipsTheModeAtEachStep()
    {
        var modulator = NewModulator();
        var editor = ShowEditor(modulator);
        var once = editor.GetVisualAncestors().OfType<ViewCurveModulator>().Single().FindControl<ToggleButton>("onceToggle")!;
        var window = (Window)TopLevel.GetTopLevel(once)!;

        foreach (var expected in new[] { CurvePlayMode.Once, CurvePlayMode.Loop, CurvePlayMode.Once })
        {
            window.MouseWheel(PopupMouse.PointOf(window, once), new Vector(0, 1), RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(expected, modulator.Mode.Value);
            Assert.Equal(expected == CurvePlayMode.Once, once.IsChecked);
        }
    }

    [AvaloniaFact]
    public void OnceToggle_InTheLeadingCellOfTrigger_IsACheckBoxCenteredBeforeTrigger()
    {
        var modulator = NewModulator();
        var editor = ShowEditor(modulator);
        var view = editor.GetVisualAncestors().OfType<ViewCurveModulator>().Single();
        var once = view.FindControl<ToggleButton>("onceToggle")!;
        var trigger = view.FindControl<Control>("triggerButton")!;
        var slots = trigger.GetVisualAncestors().OfType<CMiX.UI.Controls.Parts.ContentControlSlots>().First();

        Assert.Same(view.FindResource("ToggleButtonBox"), once.Theme);
        var triggerLeft = trigger.TranslatePoint(new Point(), slots)!.Value.X;
        var onceCenter = once.TranslatePoint(new Point(once.Bounds.Width / 2, once.Bounds.Height / 2), slots)!.Value;
        var triggerMiddle = trigger.TranslatePoint(new Point(0, trigger.Bounds.Height / 2), slots)!.Value.Y;
        Assert.Equal(triggerLeft / 2, onceCenter.X, 1);
        Assert.Equal(triggerMiddle, onceCenter.Y, 1);
    }

    [AvaloniaFact]
    public void TriggerButton_IconAndCaption_SitTogetherInTheCenter()
    {
        var modulator = NewModulator();
        var editor = ShowEditor(modulator);
        var view = editor.GetVisualAncestors().OfType<ViewCurveModulator>().Single();
        var trigger = view.FindControl<Control>("triggerButton")!;
        var icon = trigger.GetVisualDescendants().OfType<CMiX.UI.Controls.Parts.AppIcon>().Single(i => i.IsVisible);
        var text = trigger.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Trigger");

        var iconLeft = icon.TranslatePoint(new Point(), trigger)!.Value.X;
        var iconRight = iconLeft + icon.Bounds.Width;
        var textLeft = text.TranslatePoint(new Point(), trigger)!.Value.X;
        var textRight = textLeft + text.Bounds.Width;

        Assert.True(iconRight <= textLeft);
        Assert.Equal(trigger.Bounds.Width / 2, (iconLeft + textRight) / 2, 0);
    }

    [AvaloniaFact]
    public void Show_ACurveModulator_PutsTheGraphFirstThenCenterWidthAndTheRowOfTriggerLast()
    {
        var modulator = NewModulator();
        var editor = ShowEditor(modulator);
        var view = editor.GetVisualAncestors().OfType<ViewCurveModulator>().Single();
        var sections = view.GetVisualDescendants().OfType<StackPanelSections>().First().Children;

        Assert.IsType<EditorCurveValue>(sections[0]);
        Assert.IsType<CMiX.Studio.Avalonia.Views.Modulation.PanelCenterWidth>(sections[1]);
        Assert.Same(view.FindControl<Control>("triggerButton")!.Parent, sections[^1]);
    }

    [AvaloniaFact]
    public void Timebase_SetToSecondsAndBack_SwapsTheBeatPanelAndTheSecondsFieldAndTheGrid()
    {
        var modulator = NewModulator();
        var editor = ShowEditor(modulator);
        var view = editor.GetVisualAncestors().OfType<ViewCurveModulator>().Single();
        var panelBeat = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Modulation.PanelBeat>().Single();
        var seconds = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Modulation.PanelTiming>().Single().FindControl<CMiX.UI.Controls.Number.DragValue>("dragValueSeconds")!;
        Assert.True(panelBeat.IsVisible);
        Assert.False(seconds.IsVisible);

        modulator.Timing.Seconds.Value = 3;
        modulator.Timing.Timebase.Value = Timebase.Seconds;
        Dispatcher.UIThread.RunJobs();
        Assert.False(panelBeat.IsVisible);
        Assert.True(seconds.IsVisible);
        Assert.Equal(CMiX.UI.Controls.Graphs.TimeGrid.Seconds(3), editor.GetVisualDescendants().OfType<CMiX.UI.Controls.Curves.EditorCurve>().Single().Grid);
        Assert.Equal(modulator.PlayheadAt(modulator.AnimatedDouble.ElapsedMilliseconds), editor.Playhead);

        modulator.Timing.Timebase.Value = Timebase.Beats;
        Dispatcher.UIThread.RunJobs();
        Assert.True(panelBeat.IsVisible);
        Assert.False(seconds.IsVisible);
        Assert.Equal(CMiX.UI.Controls.Graphs.TimeGrid.Beats(1), editor.Grid);
    }

    [AvaloniaFact]
    public void BeatIndex_Changed_GivesTheLengthInBeats()
    {
        var modulator = NewModulator();
        var editor = ShowEditor(modulator);
        Assert.Equal(1d, editor.Grid.Length);

        modulator.Divide();
        modulator.Divide();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(4d, editor.Grid.Length);

        modulator.BeatIndex.Reset();
        modulator.Multiply();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0.5, editor.Grid.Length);
    }
}
