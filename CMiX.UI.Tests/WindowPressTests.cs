// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The press handler that an editor adds to the window for the time of an edit.
    public class WindowPressTests
    {
        [AvaloniaFact]
        public void Hook_ThenAPressOnTheWindow_CallsTheHandler()
        {
            var owner = new Border { Width = 50, Height = 50 };
            var panel = new StackPanel();
            panel.Children.Add(owner);
            var window = TestWindow.Show(panel);
            var presses = 0;

            using var press = WindowPress.Hook(owner, RoutingStrategies.Tunnel, (_, _) => presses++);
            PointerInput.Click(window, new Point(200, 200));

            Assert.NotNull(press);
            Assert.Equal(1, presses);
        }

        [AvaloniaFact]
        public void Dispose_AfterTheOwnerLeftTheTree_RemovesTheHandler()
        {
            var owner = new Border { Width = 50, Height = 50 };
            var panel = new StackPanel();
            panel.Children.Add(owner);
            var window = TestWindow.Show(panel);
            var presses = 0;

            var press = WindowPress.Hook(owner, RoutingStrategies.Tunnel, (_, _) => presses++);
            panel.Children.Remove(owner);
            press!.Dispose();
            PointerInput.Click(window, new Point(200, 200));

            Assert.Equal(0, presses);
        }

        [AvaloniaFact]
        public void Hook_WithoutATopLevel_GivesNull()
        {
            var owner = new Border();

            var press = WindowPress.Hook(owner, RoutingStrategies.Tunnel, (_, _) => { });

            Assert.Null(press);
        }
    }
}
