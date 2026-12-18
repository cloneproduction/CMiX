// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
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
        private readonly Button item;
        private readonly MenuItemAddPanel addPanel;
        private readonly PanelAdd panel;
        private readonly PanelAddHover hover;

        public PanelAddHoverTests()
        {
            var scene = TreeFixtures.CreateScene([2]);
            item = new Button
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
            addPanel = new MenuItemAddPanel(panel, () => scene.Tree.GetAddGroups(scene.LayerNode), true);
        }

        // An open menu with the Add entry and one other entry, wired by WireTo.
        private MenuItem OpenWiredMenu(out ContextMenu menu)
        {
            var addItem = new MenuItem { Header = "Add", StaysOpenOnClick = true };
            menu = new ContextMenu { ItemsSource = new[] { addItem, new MenuItem { Header = "Rename" } } };
            PanelAddHover.WireTo(menu, addItem, addPanel);
            menu.Open(item);
            window.Settle();
            return addItem;
        }

        private static void PressRight(MenuItem entry) =>
            entry.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Right, Source = entry });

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
        public void WireTo_RightKeyOnTheAddEntryOfAnOpenMenu_OpensThePanel()
        {
            var addItem = OpenWiredMenu(out var menu);

            PressRight(addItem);
            window.Settle();

            Assert.True(panel.IsOpen);
            menu.Close();
        }

        [AvaloniaFact]
        public void WireTo_TheMenuCloses_ClosesThePanel()
        {
            var addItem = OpenWiredMenu(out var menu);
            PressRight(addItem);
            window.Settle();

            menu.Close();
            window.Settle();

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
