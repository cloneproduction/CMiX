// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.Foundation;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Connection;
using CMiX.Foundation.Networking.LiveValues;
using CMiX.Foundation.Networking.Messages;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Theme;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Language;
using CMiX.UI.Themes;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Shell.DependencyInjection;

// The start of the Studio. It gets each object from the container at its step, so the objects are made in this order.
public sealed class StudioStartup
{
    private readonly IServiceProvider _provider;

    public StudioStartup(IServiceProvider provider)
    {
        _provider = provider;
    }

    // Starts the sync and the messages of the engine, applies the theme roles to the resources, starts the beat animations, the search for a newer copy and the autosave timer, creates the main window, starts the save of the settings, warns about an old settings file that cannot be read, starts the network status, and opens the start page when the setting is on.
    public MainWindow Start(IResourceDictionary resources)
    {
        var connectionFile = Get<SettingsFile<ConnectionSettings>>();
        var credentialStore = Get<ICredentialStore>();
        Get<EngineMessages>().Attach(Get<SyncPeer>());
        // Post, not Invoke, so the Redis reader thread never waits for the UI thread.
        Get<SyncPeer>().StartAsStudio(Get<ControlMessenger>(), a => Dispatcher.UIThread.Post(a), connectionFile.Current.Resolve(credentialStore).Options);

        // The roles of theme.json shadow the theme. A key the file does not name keeps the value of the theme.
        ThemeColors.Apply(resources, Get<ThemeSettingsFile>().Load().Roles());

        Get<BeatAnimations>().Attach();
        _ = Get<NewerCopy>().ReadAsync();
        Get<AutoSave>().Attach();

        var mainWindow = CreateMainWindow();
        // The texts of these three need the words of the language, which CreateMainWindow sets. No reading of the peers comes before: each one is a post.
        Get<SettingsSave>().Attach();
        WarnUnreadOldFile();
        Get<NetworkStatus>().Attach();

        if (Get<InterfaceState>().ShowStartPage)
            Get<StartPage>().Open();

        return mainWindow;
    }

    // Sets the language, gives the main window its view model, watches the LUT, expression and clipboard errors, the other Studios and the render list, follows the recent projects, and activates every control.
    // The tests start here, with no sync.
    internal MainWindow CreateMainWindow()
    {
        Get<LanguageWatcher>().Attach();
        Get<LutErrorWatcher>().Attach();
        Get<OtherStudioWatcher>().Attach();
        Get<RenderStepLog>().Attach();
        Get<RecentProjects>().Attach();
        var mainWindow = Get<MainWindow>();
        Get<ExpressionErrorWatcher>().Attach(mainWindow);
        Get<ClipboardErrorWatcher>().Attach(mainWindow);
        mainWindow.DataContext = Get<Main>();
        Get<ControlRegistry>().ActivateAll();
        // The window asks about unsaved changes against this state.
        Get<UnsavedChanges>().MarkSaved();
        return mainWindow;
    }

    private void WarnUnreadOldFile()
    {
        if (!Get<FirstSettings>().IsOldFileUnread)
            return;

        Get<Log>().Warning(UiText.Format("{0} cannot be read. CMiX uses the default settings. To get the old settings back: close CMiX, repair the file, delete {1}, {2} and {3}, and start CMiX again.",
            StudioSettings.FileName, ConnectionSettings.FileName, PreferencesSettings.FileName, StateSettings.FileName));
    }

    private T Get<T>() where T : notnull => _provider.GetRequiredService<T>();
}
