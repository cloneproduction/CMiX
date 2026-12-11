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

namespace CMiX.Studio.Avalonia.Tests.Views.Windows
{
    // The behaviors and the menus of the views find the context through the window, not through its view model.
    public class WindowContextTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Of_AControlInTheMainWindow_GivesTheContextOfTheContainer()
        {
            var (provider, window, _) = windows.ShowMainWindow();
            var control = window.GetVisualDescendants().OfType<Control>().Last();

            Assert.Same(provider.GetRequiredService<WindowContext>(), WindowContext.Of(control));
        }

        [AvaloniaFact]
        public void Of_AControlInAWindowWithoutContext_GivesNull()
        {
            var control = new Border();
            windows.Add(new Window { Content = control }).Show();
            Dispatcher.UIThread.RunJobs();

            Assert.Null(WindowContext.Of(control));
        }

        [AvaloniaFact]
        public void Of_AControlOutsideAWindow_GivesNull()
        {
            Assert.Null(WindowContext.Of(new Border()));
        }
    }
}
