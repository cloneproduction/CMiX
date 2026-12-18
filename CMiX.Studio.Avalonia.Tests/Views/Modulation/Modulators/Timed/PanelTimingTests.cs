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
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Timed
{
    // The Timing of a modulator: the Timebase list, then the beat panel in Beats or the Seconds field in Seconds.
    public class PanelTimingTests : IDisposable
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

        private PanelTiming Show(CurveModulator modulator)
        {
            var view = new PanelTiming { DataContext = modulator };
            windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
            Dispatcher.UIThread.RunJobs();
            return view;
        }

        private static PanelBeat BeatPanel(PanelTiming view) => view.GetVisualDescendants().OfType<PanelBeat>().Single();

        private static DragValue SecondsField(PanelTiming view) => view.FindControl<DragValue>("dragValueSeconds")!;

        [AvaloniaFact]
        public void Show_InBeats_ShowsTheBeatPanelAndHidesTheSeconds()
        {
            var view = Show(NewModulator());

            Assert.True(BeatPanel(view).IsVisible);
            Assert.False(SecondsField(view).IsVisible);
        }

        [AvaloniaFact]
        public void Show_InSeconds_ShowsTheSecondsAndHidesTheBeatPanel()
        {
            var modulator = NewModulator();
            modulator.Timing.Timebase.Value = Timebase.Seconds;

            var view = Show(modulator);

            Assert.False(BeatPanel(view).IsVisible);
            Assert.True(SecondsField(view).IsVisible);
            Assert.Same(modulator.Timing.Seconds, SecondsField(view).DataContext);
        }

        [AvaloniaFact]
        public void TimebaseList_SelectSecondsAndBeats_SetsTheTimebase()
        {
            var modulator = NewModulator();
            var view = Show(modulator);
            var list = view.GetVisualDescendants().OfType<ListBoxCaptioned>().Single(c => c.Caption == "Timebase");

            list.SelectedItem = Timebase.Seconds;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Timebase.Seconds, modulator.Timing.Timebase.Value);
            Assert.True(SecondsField(view).IsVisible);

            list.SelectedItem = Timebase.Beats;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Timebase.Beats, modulator.Timing.Timebase.Value);
            Assert.True(BeatPanel(view).IsVisible);
        }
    }
}
