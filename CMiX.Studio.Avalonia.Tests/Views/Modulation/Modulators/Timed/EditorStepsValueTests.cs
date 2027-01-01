// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Steps;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Timed;

// The step editor of a value: the graph, then the direction, the value of the active bar, the count and Bipolar on one line.
public class EditorStepsValueTests : IDisposable
{
    private const float Near = 0.001f;

    private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private sealed record Shown(Window Window, EditorStepsValue View, EditorSteps Editor);

    private StepModulator NewModulator()
    {
        _provider.GetRequiredService<BeatAnimations>().Attach();
        var blur = (Blur)_provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(StepModulator));
        return (StepModulator)blur.ModulatorManager.SelectedItem;
    }

    private Shown Show(StepModulator modulator)
    {
        var view = new EditorStepsValue { Value = modulator.Steps, Count = modulator.StepCount, Direction = modulator.Direction, Bipolar = modulator.Bipolar, Width = 300 };
        var window = windows.Add(new Window { Content = new Border { Padding = new Thickness(20), Child = view }, Width = 340, Height = 500 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return new Shown(window, view, view.GetVisualDescendants().OfType<EditorSteps>().Single());
    }

    private static DragValue FieldOf(Shown shown, string name) => shown.View.FindControl<DragValue>(name)!;

    private static ListBox DirectionOf(Shown shown) => shown.View.FindControl<ListBox>("listBoxDirection")!;

    private static ToggleButtonCMiX BipolarOf(Shown shown) => shown.View.FindControl<ToggleButtonCMiX>("toggleBipolar")!;

    private static Rect BoundsIn(Shown shown, Control control) =>
        new(control.TranslatePoint(new Point(), shown.View)!.Value, control.Bounds.Size);

    private static Point CenterOfColumn(Shown shown, int index) =>
        shown.Editor.TranslatePoint(shown.Editor.ColumnBox(index).Center, shown.Window)!.Value;

    [AvaloniaFact]
    public void Show_AModulator_PutsTheGraphThenTheDirectionTheActiveValueAndTheSteps()
    {
        var shown = Show(NewModulator());

        var graph = BoundsIn(shown, shown.Editor);
        var direction = BoundsIn(shown, DirectionOf(shown));
        var active = BoundsIn(shown, FieldOf(shown, "dragValueActive"));
        var count = BoundsIn(shown, FieldOf(shown, "dragValueCount"));

        Assert.True(direction.Y > graph.Bottom);
        Assert.Equal(direction.Center.Y, active.Center.Y, 1);
        Assert.Equal(direction.Center.Y, count.Center.Y, 1);
        Assert.True(active.X >= direction.Right);
        Assert.True(count.X > active.X);
        Assert.Equal(graph.X, direction.X, 1);
        Assert.True(count.Right < graph.Right);
    }

    [AvaloniaFact]
    public void Show_AModulator_PutsTheSquareBipolarToggleAtTheRightEndOfTheTools()
    {
        var shown = Show(NewModulator());

        var bipolar = BipolarOf(shown);
        var box = BoundsIn(shown, bipolar);
        var count = BoundsIn(shown, FieldOf(shown, "dragValueCount"));
        var size = (double)Application.Current!.FindResource("ControlHeightMD")!;

        Assert.Equal(size, box.Width, 1);
        Assert.Equal(size, box.Height, 1);
        Assert.Equal(count.Center.Y, box.Center.Y, 1);
        Assert.True(box.X > count.Right);
        Assert.Equal(BoundsIn(shown, shown.Editor).Right, box.Right, 1);
        Assert.Equal("Bipolar", Assert.IsType<AppIcon>(bipolar.Content).IconKey);
        Assert.Equal("Bipolar", ToolTip.GetTip(bipolar));
    }

    [AvaloniaFact]
    public void Show_TheDirections_HaveTheirNamesWithSpacesAsTooltips()
    {
        var shown = Show(NewModulator());

        var icons = DirectionOf(shown).GetVisualDescendants().OfType<AppIcon>();

        Assert.Equal(["Forward", "Backward", "Ping Pong", "Random"], icons.Select(ToolTip.GetTip));
    }

    [AvaloniaFact]
    public void Click_OnTheBipolarToggle_SetsBipolarOnTheModelAndTheGraph()
    {
        var modulator = NewModulator();
        var shown = Show(modulator);
        Assert.False(shown.Editor.IsBipolar);

        PointerInput.Click(shown.Window, BipolarOf(shown), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.True(modulator.Bipolar.Value);
        Assert.True(shown.Editor.IsBipolar);
        Assert.Same(modulator.Bipolar.ResetCommand, BipolarOf(shown).ResetCommand);
    }

    [AvaloniaFact]
    public void Show_AModulator_ListsTheFourDirectionsAndSelectsTheValue()
    {
        var modulator = NewModulator();
        modulator.Direction.Value = StepDirection.PingPong;

        var shown = Show(modulator);

        Assert.Equal([StepDirection.Forward, StepDirection.Backward, StepDirection.PingPong, StepDirection.Random],
            DirectionOf(shown).Items.Cast<object>().ToArray());
        Assert.Equal(StepDirection.PingPong, DirectionOf(shown).SelectedItem);
    }

    [AvaloniaFact]
    public void Show_AModulator_GivesTheEditorTheSyncThePresetsAndTheReset()
    {
        var modulator = NewModulator();

        var shown = Show(modulator);

        var sync = Assert.IsType<StepsEditSync>(shown.Editor.DataContext);
        Assert.Same(sync.Editor, shown.Editor.Steps);
        Assert.Same(modulator.Steps.ResetCommand, shown.Editor.ResetCommand);
        Assert.Equal(StepPatternPresets.All.Count, shown.Editor.Presets!.Count);
    }

    [AvaloniaFact]
    public void Count_AChange_ReachesTheEditor()
    {
        var modulator = NewModulator();
        var shown = Show(modulator);
        Assert.Equal(modulator.StepCount.Value, shown.Editor.Steps!.Count);

        modulator.StepCount.Value = 8;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(8, shown.Editor.Steps!.Count);
    }

    // The view of the modulator, so the pattern and the count come from its bindings.
    private (Window Window, CMiX.Studio.Avalonia.Views.StepModulator View) ShowTheViewOf(StepModulator modulator)
    {
        var view = new CMiX.Studio.Avalonia.Views.StepModulator { DataContext = modulator };
        var window = windows.Add(new Window { Content = view, Width = 340, Height = 500 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, view);
    }

    private static StepsEdit StepsIn(Visual view) => view.GetVisualDescendants().OfType<EditorSteps>().Single().Steps!;

    [AvaloniaTheory]
    [InlineData(32, 20, 8, 5)]
    [InlineData(8, 5, 32, 20)]
    [InlineData(16, 15, 4, 3)]
    public void DataContext_AnotherModulatorAndBack_ShowsTheActiveStepOfEachOne(int firstCount, int firstStep, int secondCount, int secondStep)
    {
        var (first, second) = (NewModulator(), NewModulator());
        first.StepCount.Value = firstCount;
        second.StepCount.Value = secondCount;
        var view = ShowTheViewOf(first).View;
        StepsIn(view).Select(firstStep);

        view.DataContext = second;
        Assert.Equal(0, StepsIn(view).ActiveIndex);
        Assert.Equal(secondCount, StepsIn(view).Count);
        StepsIn(view).Select(secondStep);

        view.DataContext = first;
        Assert.Equal(firstStep, StepsIn(view).ActiveIndex);
        Assert.Equal(firstCount, StepsIn(view).Count);
        view.DataContext = second;
        Assert.Equal(secondStep, StepsIn(view).ActiveIndex);
        Assert.Equal(secondCount, StepsIn(view).Count);
    }

    [AvaloniaTheory]
    [InlineData(32, 20)]
    [InlineData(8, 0)]
    [InlineData(48, 0)]
    public void Return_ToTheWindow_ShowsTheActiveStepOnlyWithTheSameCount(int countOfTheReturn, int expected)
    {
        var modulator = NewModulator();
        modulator.StepCount.Value = 32;
        var (window, view) = ShowTheViewOf(modulator);
        StepsIn(view).Select(20);

        window.Content = null;
        Dispatcher.UIThread.RunJobs();
        modulator.StepCount.Value = countOfTheReturn;
        window.Content = view;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(expected, StepsIn(view).ActiveIndex);
        Assert.Equal(countOfTheReturn, StepsIn(view).Count);
    }

    [AvaloniaFact]
    public void Show_AModulator_GivesTheStepsFieldTheLimitsOfTheEditor()
    {
        var shown = Show(NewModulator());

        var count = FieldOf(shown, "dragValueCount");

        Assert.Equal(StepsEdit.MinimumCount, count.Minimum);
        Assert.Equal(StepsEdit.ValueCount, count.Maximum);
    }

    [AvaloniaFact]
    public void Show_ASavedCountOfOne_ShowsTwoStepsAndWritesNothingBack()
    {
        var undoManager = _provider.GetRequiredService<UndoManager>();
        var modulator = NewModulator();
        modulator.StepCount.Value = 1;
        var pattern = modulator.Steps.Value;
        var stepsBefore = undoManager.StepCount;

        var shown = Show(modulator);

        Assert.Equal(2, shown.Editor.Steps!.Count);
        Assert.Equal(1, modulator.StepCount.Value);
        Assert.Same(pattern, modulator.Steps.Value);
        Assert.Equal(stepsBefore, undoManager.StepCount);
    }

    [AvaloniaFact]
    public void Drag_OfTheStepsField_IsOneUndoStepOnTheCount()
    {
        var undoManager = _provider.GetRequiredService<UndoManager>();
        var modulator = NewModulator();
        var before = modulator.StepCount.Value;
        var shown = Show(modulator);
        var stepsBefore = undoManager.StepCount;
        var area = FieldOf(shown, "dragValueCount").GetVisualDescendants().OfType<Border>().Single(border => border.Name == "borderValueDisplay");
        var start = PointerInput.CenterOf(shown.Window, area);

        PointerInput.Drag(shown.Window, start, start + new Point(20, 0), start + new Point(40, 0), start + new Point(60, 0));

        Assert.True(modulator.StepCount.Value > before);
        Assert.Equal(modulator.StepCount.Value, shown.Editor.Steps!.Count);
        Assert.Equal(stepsBefore + 1, undoManager.StepCount);
        undoManager.Undo();
        Assert.Equal(before, modulator.StepCount.Value);
    }

    [AvaloniaFact]
    public void Click_OnABar_ShowsItsNumberAndValueInTheActiveField()
    {
        var modulator = NewModulator();
        var shown = Show(modulator);

        PointerInput.Click(shown.Window, CenterOfColumn(shown, 4));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(4, shown.Editor.Steps!.ActiveIndex);
        Assert.Equal("5", FieldOf(shown, "dragValueActive").Caption);
        Assert.Equal(modulator.Steps.Value.Values[4], FieldOf(shown, "dragValueActive").Value, 4);
    }

    [AvaloniaFact]
    public void RightClick_OnTheActiveField_OpensItsOwnMenu()
    {
        var shown = Show(NewModulator());
        var field = FieldOf(shown, "dragValueActive");

        PointerInput.Click(shown.Window, field, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.True(field.ContextMenu!.IsOpen);
        Assert.Equal(["Reset", "-", "Copy", "Paste"], field.ContextMenu.Items.OfType<MenuItem>().Select(entry => entry.Header));
    }

    [AvaloniaFact]
    public void RightClick_OnADirection_KeepsTheDirectionAndOpensTheMenuOfTheList()
    {
        var modulator = NewModulator();
        var shown = Show(modulator);
        var list = DirectionOf(shown);

        PointerInput.Click(shown.Window, list.ContainerFromIndex(2)!, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(StepDirection.Forward, modulator.Direction.Value);
        Assert.True(list.ContextMenu!.IsOpen);
        Assert.Equal(["Reset", "-", "Copy", "Paste"], list.ContextMenu.Items.OfType<MenuItem>().Select(entry => entry.Header));
    }

    [AvaloniaFact]
    public void ActiveField_ANewValue_ChangesTheActiveBarAsOneUndoStep()
    {
        var undoManager = _provider.GetRequiredService<UndoManager>();
        var modulator = NewModulator();
        var shown = Show(modulator);
        shown.Editor.Steps!.Select(2);
        Dispatcher.UIThread.RunJobs();
        var stepsBefore = undoManager.StepCount;
        var otherBefore = modulator.Steps.Value.Values[3];

        FieldOf(shown, "dragValueActive").Value = 0.25;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0.25f, modulator.Steps.Value.Values[2], Near);
        Assert.Equal(otherBefore, modulator.Steps.Value.Values[3]);
        Assert.Equal(0.25f, shown.Editor.Steps!.Values[2], Near);
        Assert.Equal(stepsBefore + 1, undoManager.StepCount);
    }

    [AvaloniaFact]
    public void IsPlayheadDimmed_OnAndOffTwice_ReachesTheGraph()
    {
        var shown = Show(NewModulator());

        for (var round = 0; round < 2; round++)
        {
            shown.View.IsPlayheadDimmed = true;
            Assert.True(shown.Editor.IsPlayheadDimmed);

            shown.View.IsPlayheadDimmed = false;
            Assert.False(shown.Editor.IsPlayheadDimmed);
        }
    }

    private static Color ColorOf(Shown shown, string brushKey) =>
        ((ISolidColorBrush)shown.Editor.FindResource(shown.Editor.ActualThemeVariant, brushKey)!).Color;

    // The color of the pixel in the middle of the bar at the index. The frame is BGRA.
    private static Color BarPixel(Shown shown, int index)
    {
        var at = shown.Editor.TranslatePoint(StepsBars.BarBox(shown.Editor, index).Center, shown.Window)!.Value;
        var frame = InkFrame.Capture(shown.Window);
        int Channel(int channel) => frame.Channel((int)at.X, (int)at.Y, channel);
        return Color.FromRgb((byte)Channel(2), (byte)Channel(1), (byte)Channel(0));
    }

    [AvaloniaFact]
    public void IsPlayheadDimmed_OnAndOffTwice_DrawsTheLightBarBetweenRestAndLight()
    {
        var shown = Show(NewModulator());
        shown.Editor.Steps!.Load(Enumerable.Repeat(1f, shown.Editor.Steps.Count).ToArray());
        var rest = ColorOf(shown, "SliderFillBrush");
        var light = ColorOf(shown, "TextMutedBrush");
        Assert.Equal(rest, BarPixel(shown, 2));
        shown.View.Playhead = 2.5 / shown.Editor.Steps.Count;

        for (var round = 0; round < 2; round++)
        {
            Assert.Equal(light, BarPixel(shown, 2));

            shown.View.IsPlayheadDimmed = true;
            Assert.InRange(BarPixel(shown, 2).G, rest.G + 1, light.G - 1);

            shown.View.IsPlayheadDimmed = false;
        }

        Assert.Equal(light, BarPixel(shown, 2));
    }
}
