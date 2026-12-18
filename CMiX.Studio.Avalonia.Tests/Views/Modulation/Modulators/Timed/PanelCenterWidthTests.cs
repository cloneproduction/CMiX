// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators.Timed
{
    // The Center and the Width of a beat-timed modulator, in one RangeValue.
    public class PanelCenterWidthTests : IDisposable
    {
        private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private RangeValue Show(RandomModulator modulator)
        {
            var view = new PanelCenterWidth { DataContext = modulator };
            windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
            Dispatcher.UIThread.RunJobs();
            return view.GetVisualDescendants().OfType<RangeValue>().Single();
        }

        [AvaloniaFact]
        public void SetValue_TheLeftAndTheRightValue_SetTheCenterAndTheWidth()
        {
            var modulator = (RandomModulator)_provider.GetRequiredService<ControlFactory>().Create(typeof(RandomModulator));
            var range = Show(modulator);

            range.LeftValue = 0.25;
            range.RightValue = 0.5;

            Assert.Equal(0.25f, modulator.Center.Value);
            Assert.Equal(0.5f, modulator.Width.Value);
            Assert.Equal("Center", range.LeftCaption);
            Assert.Equal("Width", range.RightCaption);
        }
    }
}
