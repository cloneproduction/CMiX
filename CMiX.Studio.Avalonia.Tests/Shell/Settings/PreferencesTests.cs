// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

// The Preferences window opens on the page that was open last, or on the page that a command names.
public class PreferencesTests
{
    [AvaloniaFact]
    public void Page_ByDefault_IsInterface()
    {
        var preferences = TestServiceProviderFactory.Create().GetRequiredService<Preferences>();

        Assert.Equal(PreferencesPage.Interface, preferences.Page);
    }

    [AvaloniaFact]
    public void OpenPage_Keymap_SelectsKeymapAndRaisesOpenRequested()
    {
        var preferences = TestServiceProviderFactory.Create().GetRequiredService<Preferences>();
        var opened = 0;
        preferences.OpenRequested += (_, _) => opened++;

        preferences.OpenPageCommand.Execute(PreferencesPage.Keymap);

        Assert.Equal(PreferencesPage.Keymap, preferences.Page);
        Assert.Equal(1, opened);
    }

    [AvaloniaFact]
    public void Open_AfterAPick_KeepsThePage()
    {
        var preferences = TestServiceProviderFactory.Create().GetRequiredService<Preferences>();
        preferences.OpenPageCommand.Execute(PreferencesPage.Sync);
        var opened = 0;
        preferences.OpenRequested += (_, _) => opened++;

        preferences.OpenCommand.Execute(null);

        Assert.Equal(PreferencesPage.Sync, preferences.Page);
        Assert.Equal(1, opened);
    }

    [AvaloniaFact]
    public void GetRequiredService_TwoCalls_GiveOneInstanceWithTheStatesOfTheGraph()
    {
        var provider = TestServiceProviderFactory.Create();

        var preferences = provider.GetRequiredService<Preferences>();

        Assert.Same(preferences, provider.GetRequiredService<Preferences>());
        Assert.Same(provider.GetRequiredService<InterfaceState>(), preferences.Interface);
        Assert.Same(provider.GetRequiredService<AutoSaveState>(), preferences.AutoSave);
        Assert.Same(provider.GetRequiredService<ShortcutTable>(), preferences.Shortcuts);
        Assert.Same(provider.GetRequiredService<SyncSetup>(), preferences.Sync);
        Assert.Same(provider.GetRequiredService<StartPageState>(), preferences.StartPage);
    }
}
