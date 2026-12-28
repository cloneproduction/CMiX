// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Foundation.Networking.Store;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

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
        Assert.DoesNotContain(panel.GetVisualDescendants().OfType<TextBox>(), box => box.IsEffectivelyVisible);
    }

    // The role Camera is also a word of CMiX. No peer has it, so it stays as it is.
    [AvaloniaTheory]
    [InlineData("studio", "studio", "Studio")]
    [InlineData("engine", "engine", "渲染引擎")]
    [InlineData("Camera", "Camera", "Camera")]
    public void Role_LanguageChangedTwoTimes_IsTranslatedWhenCMiXKnowsIt(string role, string english, string chinese)
    {
        var (main, panel) = Show();
        var peers = panel.GetVisualDescendants().OfType<ExpanderIndented>().First();
        peers.IsExpanded = true;
        main.SettingsSync.Peer.Peers.Add(new PeerInfo("1", "Left wall", role, "PC-1", StreamPosition.Zero, SyncProtocol.Version));
        TestServiceProviderFactory.Pump();

        Assert.Contains(english, VisibleTexts.Of(peers));
        for (var i = 0; i < 2; i++)
            LanguageScope.ChangeTwoTimes(() => Assert.Contains(chinese, VisibleTexts.Of(peers)), () => Assert.Contains(english, VisibleTexts.Of(peers)));
    }

    [AvaloniaFact]
    public void Click_TheConnectionButton_OpensThePreferencesWindowOnTheSyncPage()
    {
        var (_, mainWindow, main) = windows.ShowMainWindow();
        var panel = new PanelSync { DataContext = main.SettingsSync };
        windows.Add(new Window { DataContext = main, Content = panel, Width = 400, Height = 800 }).Show();
        TestServiceProviderFactory.Pump();
        var button = panel.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "connectionButton");

        PopupMouse.ClickEntry(button);

        var preferences = TestWindows.PreferencesOf(mainWindow);
        Assert.NotNull(preferences);
        Assert.Same(main.Preferences, preferences.DataContext);
        Assert.Equal(PreferencesPage.Sync, main.Preferences.Page);
        var pages = preferences.GetVisualDescendants().OfType<TabControl>().Single(control => control.Name == "pages");
        Assert.Equal((int)PreferencesPage.Sync, pages.SelectedIndex);
    }
}
