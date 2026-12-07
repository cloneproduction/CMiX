// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views.Settings;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Sync
{
    // The sync panel shows the status. The connection fields are on the Sync page of Preferences.
    public class PanelSyncTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (Main Main, PanelSync Panel) Show()
        {
            var main = TestServiceProviderFactory.Create().GetRequiredService<Main>();
            var panel = new PanelSync { DataContext = main.SettingsSync };
            windows.Add(new Window { DataContext = main, Content = panel, Width = 400, Height = 800 }).Show();
            TestServiceProviderFactory.Pump();
            return (main, panel);
        }

        [AvaloniaFact]
        public void Show_ThePanel_HasNoConnectionFields()
        {
            var (_, panel) = Show();

            Assert.Empty(panel.GetVisualDescendants().OfType<SettingsSyncConnection>());
            Assert.Empty(panel.GetVisualDescendants().OfType<TextBox>());
        }

        [AvaloniaFact]
        public void Click_TheConnectionButton_OpensPreferencesOnTheSyncPage()
        {
            var (main, panel) = Show();
            var opened = false;
            main.Preferences.OpenRequested += (_, _) => opened = true;
            var button = panel.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "connectionButton");

            PopupMouse.ClickEntry(button);

            Assert.True(opened);
            Assert.Equal(PreferencesPage.Sync, main.Preferences.Page);
        }
    }
}
