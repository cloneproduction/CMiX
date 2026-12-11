// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.UI.Panels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Areas
{
    // The Settings tab: its panels.
    public class TabSettingsTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Show_TheTab_HasTheOutputMappingsAndTheRedisAddresses()
        {
            var tab = new TabSettings();
            var window = windows.Add(new Window { Content = tab, Width = 400, Height = 400 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var headers = tab.GetVisualDescendants().OfType<ExpanderIndented>()
                .Where(expander => expander.IsEffectivelyVisible)
                .Select(expander => expander.Header);

            Assert.Equal(new object[] { "Output Mappings", "Redis Addresses" }, headers);
        }
    }
}
