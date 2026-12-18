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
using CMiX.UI.Controls.Number;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewEasing = CMiX.Studio.Avalonia.Views.Easing;
using ViewRandomModulator = CMiX.Studio.Avalonia.Views.RandomModulator;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Timed
{
    // The card of a Random: its Timing, Center and Width, Seed and Easing.
    public class RandomModulatorViewTests : IDisposable
    {
        private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private RandomModulator NewModulator()
        {
            _provider.GetRequiredService<BeatAnimations>().Attach();
            var blur = (Blur)_provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(RandomModulator));
            return (RandomModulator)blur.ModulatorManager.SelectedItem;
        }

        private ViewRandomModulator Show(RandomModulator modulator)
        {
            var view = new ViewRandomModulator { DataContext = modulator };
            windows.Add(new Window { Content = view, Width = 400, Height = 900 }).Show();
            Dispatcher.UIThread.RunJobs();
            return view;
        }

        private static global::Avalonia.Controls.Controls SectionsOf(ViewRandomModulator view) =>
            view.GetVisualDescendants().OfType<StackPanelSections>().First().Children;

        [AvaloniaFact]
        public void Show_ARandom_PutsTheRangeTimingSeedAndEasingInOrder()
        {
            var sections = SectionsOf(Show(NewModulator()));

            Assert.IsType<PanelCenterWidth>(sections[0]);
            Assert.IsType<PanelTiming>(sections[1]);
            Assert.Equal("Seed", Assert.IsType<DragValue>(sections[2]).Caption);
            Assert.IsType<ViewEasing>(sections[3]);
            Assert.Equal(4, sections.Count);
        }

        [AvaloniaFact]
        public void PanelTiming_OfARandom_HasTheModulatorAsItsDataContext()
        {
            var modulator = NewModulator();
            var sections = SectionsOf(Show(modulator));

            Assert.Same(modulator, Assert.IsType<PanelTiming>(sections[1]).DataContext);
        }

        [AvaloniaFact]
        public void Seed_OfARandom_BindsTheSeedOfTheModulator()
        {
            var modulator = NewModulator();
            modulator.Seed.Value = 5;
            var seed = Assert.IsType<DragValue>(SectionsOf(Show(modulator))[2]);

            Assert.Same(modulator.Seed, seed.DataContext);
            Assert.Equal(5d, seed.Value);
            Assert.True(seed.IsInteger);
        }
    }
}
