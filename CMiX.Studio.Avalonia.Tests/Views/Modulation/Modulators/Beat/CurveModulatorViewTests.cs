// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Curves;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Number;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewCurveModulator = CMiX.Studio.Avalonia.Views.CurveModulator;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Beat
{
    // The card of a CurveModulator: the time editor of its curve, the loop rule of its mode, its length and its playhead.
    public class CurveModulatorViewTests : IDisposable
    {
        private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private CurveModulator NewModulator()
        {
            _provider.GetRequiredService<BeatAnimations>().Attach();
            var blur = (Blur)_provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(CurveModulator));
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
        public void Mode_SetToOnceAndBack_IsLoopingFollowsAndThePlayheadWaitsAtTheEndInOnce()
        {
            var modulator = NewModulator();
            var editor = ShowEditor(modulator);
            Assert.True(editor.IsLooping);
            Assert.Equal(modulator.PlayheadAt(modulator.AnimatedDouble.ElapsedMilliseconds), editor.Playhead);

            modulator.Mode.Value = CurvePlayMode.Once;
            Dispatcher.UIThread.RunJobs();
            Assert.False(editor.IsLooping);
            Assert.Equal(1d, editor.Playhead);

            modulator.Mode.Value = CurvePlayMode.Loop;
            Dispatcher.UIThread.RunJobs();
            Assert.True(editor.IsLooping);
            Assert.Equal(modulator.PlayheadAt(modulator.AnimatedDouble.ElapsedMilliseconds), editor.Playhead);
        }

        [AvaloniaFact]
        public void Mode_LoopAndOnce_KeepsPlayOn()
        {
            var modulator = NewModulator();
            var editor = ShowEditor(modulator);
            var play = editor.GetVisualAncestors().OfType<ViewCurveModulator>().Single().FindControl<Control>("playButton")!;
            Assert.True(play.IsEnabled);

            modulator.Mode.Value = CurvePlayMode.Once;
            Dispatcher.UIThread.RunJobs();
            Assert.True(play.IsEnabled);
        }

        [AvaloniaFact]
        public void Show_ACurveModulator_PutsTheGraphFirstThenCenterWidthAndPlayLast()
        {
            var modulator = NewModulator();
            var editor = ShowEditor(modulator);
            var view = editor.GetVisualAncestors().OfType<ViewCurveModulator>().Single();
            var sections = view.GetVisualDescendants().OfType<StackPanelSections>().First().Children;

            Assert.IsType<EditorCurveValue>(sections[0]);
            Assert.IsType<RangeValue>(sections[1]);
            Assert.Same(view.FindControl<Control>("playButton"), sections[^1]);
        }

        [AvaloniaFact]
        public void Timebase_SetToSecondsAndBack_SwapsTheBeatPanelAndTheSecondsFieldAndTheGrid()
        {
            var modulator = NewModulator();
            var editor = ShowEditor(modulator);
            var view = editor.GetVisualAncestors().OfType<ViewCurveModulator>().Single();
            var panelBeat = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Modulation.PanelBeat>().Single();
            var seconds = view.FindControl<CMiX.UI.Controls.Number.DragValue>("dragValueSeconds")!;
            Assert.True(panelBeat.IsVisible);
            Assert.False(seconds.IsVisible);

            modulator.Seconds.Value = 3;
            modulator.Timebase.Value = CurveTimebase.Seconds;
            Dispatcher.UIThread.RunJobs();
            Assert.False(panelBeat.IsVisible);
            Assert.True(seconds.IsVisible);
            Assert.Equal(3d, editor.Beats);
            Assert.Equal(3d, editor.GetVisualDescendants().OfType<CMiX.UI.Controls.Curves.EditorCurve>().Single().Seconds);
            Assert.Equal(modulator.PlayheadAt(modulator.AnimatedDouble.ElapsedMilliseconds), editor.Playhead);

            modulator.Timebase.Value = CurveTimebase.Beats;
            Dispatcher.UIThread.RunJobs();
            Assert.True(panelBeat.IsVisible);
            Assert.False(seconds.IsVisible);
            Assert.Equal(1d, editor.Beats);
            Assert.True(double.IsNaN(editor.Seconds));
        }

        [AvaloniaFact]
        public void BeatIndex_Changed_GivesTheLengthInBeats()
        {
            var modulator = NewModulator();
            var editor = ShowEditor(modulator);
            Assert.Equal(1d, editor.Beats);

            modulator.Divide();
            modulator.Divide();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(4d, editor.Beats);

            modulator.Reset();
            modulator.Multiply();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0.5, editor.Beats);
        }
    }
}
