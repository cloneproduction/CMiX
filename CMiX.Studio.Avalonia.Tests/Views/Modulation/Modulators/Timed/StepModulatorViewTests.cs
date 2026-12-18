// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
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

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Timed
{
    // The card of a StepModulator: the step editor, Center and Width, the timing, Bipolar and the easing.
    public class StepModulatorViewTests : IDisposable
    {
        private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private StepModulator NewModulator()
        {
            _provider.GetRequiredService<BeatAnimations>().Attach();
            var blur = (Blur)_provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(StepModulator));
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
        public void Show_AStepModulator_PutsTheGraphCenterWidthTimingBipolarAndEasingInOrder()
        {
            var modulator = NewModulator();

            var view = Show(modulator);
            var sections = view.GetVisualDescendants().OfType<StackPanelSections>().First().Children;

            Assert.Equal(5, sections.Count);
            var editor = Assert.IsType<EditorStepsValue>(sections[0]);
            Assert.IsType<PanelCenterWidth>(sections[1]);
            Assert.IsType<PanelTiming>(sections[2]);
            var bipolar = Assert.IsType<ToggleButtonCaptioned>(sections[3]);
            Assert.IsType<ViewEasing>(sections[4]);
            Assert.Same(modulator.Steps, editor.Value);
            Assert.Same(modulator.StepCount, editor.Count);
            Assert.Same(modulator.Direction, editor.Direction);
            Assert.Equal("Bipolar", bipolar.Caption);
        }

        [AvaloniaFact]
        public void Bipolar_CheckedAndUnchecked_ReachesTheEditor()
        {
            var modulator = NewModulator();
            var view = Show(modulator);
            var bipolar = view.GetVisualDescendants().OfType<ToggleButtonCaptioned>().Single(t => t.Caption == "Bipolar");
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
    }
}
