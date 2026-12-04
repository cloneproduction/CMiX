// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Windows;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The behaviors and the menus of the views find the services through the window, not through its view model.
    public class StudioServicesTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Of_AControlInTheMainWindow_GivesTheServicesOfTheContainer()
        {
            var (provider, window, _) = windows.ShowMainWindow();
            var control = window.GetVisualDescendants().OfType<Control>().Last();

            Assert.Same(provider.GetRequiredService<StudioServices>(), StudioServices.Of(control));
        }

        [AvaloniaFact]
        public void Of_AControlInAWindowWithoutServices_GivesNull()
        {
            var control = new Border();
            windows.Add(new Window { Content = control }).Show();
            Dispatcher.UIThread.RunJobs();

            Assert.Null(StudioServices.Of(control));
        }

        [AvaloniaFact]
        public void Of_AControlOutsideAWindow_GivesNull()
        {
            Assert.Null(StudioServices.Of(new Border()));
        }
    }
}
