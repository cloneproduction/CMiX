// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Menus;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Menus
{
    // The hover of the Add entry: the panel opens after the delay, and not when the hover stops or goes before it.
    public class PanelAddHoverTests : IDisposable
    {
        private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(20);
        private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(5);

        private readonly Window window;
        private readonly PanelAdd panel;
        private readonly PanelAddHover hover;

        public PanelAddHoverTests()
        {
            var scene = TreeFixtures.CreateScene([2]);
            var item = new Button
            {
                Content = "Add", Width = 80, Height = 24,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(40, 100, 0, 0),
            };
            window = new Window { Content = new Panel { Children = { item } }, Width = 900, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            panel = PanelAdd.Of(item)!;
            hover = new PanelAddHover(panel, item, Delay, () => hover!.Open(scene.Tree.GetAddGroups(scene.LayerNode)));
        }

        public void Dispose()
        {
            hover.Dispose();
            panel.Close();
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }

        // The headless dispatcher fires a timer at a Settle once the timer is due.
        private void WaitPastTheDelay()
        {
            Thread.Sleep(Delay * 5);
            window.Settle();
        }

        // Under load the platform timer fires late, so the test settles again until the panel opens.
        private void SettleUntilOpen()
        {
            var waited = Stopwatch.StartNew();
            while (!panel.IsOpen && waited.Elapsed < WaitLimit)
            {
                Thread.Sleep(Delay);
                window.Settle();
            }
        }

        [AvaloniaFact]
        public void Schedule_AfterTheDelay_OpensThePanel()
        {
            hover.Schedule();
            SettleUntilOpen();

            Assert.True(panel.IsOpen);
        }

        [AvaloniaFact]
        public void Stop_BeforeTheDelay_OpensNothing()
        {
            hover.Schedule();
            hover.Stop();
            WaitPastTheDelay();

            Assert.False(panel.IsOpen);
        }

        [AvaloniaFact]
        public void Dispose_AfterSchedule_OpensNothing()
        {
            hover.Schedule();
            hover.Dispose();
            WaitPastTheDelay();

            Assert.False(panel.IsOpen);
        }
    }
}
