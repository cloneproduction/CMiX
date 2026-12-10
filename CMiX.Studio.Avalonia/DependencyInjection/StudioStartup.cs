// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.Core;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Credentials;
using CMiX.Core.Networking.Messages;
using CMiX.Studio.Avalonia.Session;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Settings.Theme;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Themes;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.DependencyInjection
{
    // The start of the Studio. It gets each object from the container at its step, so the objects are made in this order.
    public sealed class StudioStartup
    {
        private readonly IServiceProvider _provider;

        public StudioStartup(IServiceProvider provider)
        {
            _provider = provider;
        }

        // Starts the sync, applies the theme roles to the resources, starts the beat animations, and gives the main window its view model.
        // Then every control activates, and the new session is the saved state.
        public MainWindow Start(IResourceDictionary resources)
        {
            var settingsFile = Get<StudioSettingsFile>();
            var credentialStore = Get<ICredentialStore>();
            // Post, not Invoke, so the Redis reader thread never waits for the UI thread.
            Get<SyncPeer>().StartAsStudio(Get<ControlMessenger>(), a => Dispatcher.UIThread.Post(a), settingsFile.Current.Resolve(credentialStore).Options);

            // The roles of theme.json shadow the theme. A key the file does not name keeps the value of the theme.
            ThemeColors.Apply(resources, Get<ThemeSettingsFile>().Load().Roles());

            Get<BeatAnimations>().Attach();

            var mainWindow = Get<MainWindow>();
            mainWindow.DataContext = Get<Main>();
            Get<ControlRegistry>().ActivateAll();
            // The window asks about unsaved changes against this state.
            Get<UnsavedChanges>().MarkSaved();
            return mainWindow;
        }

        private T Get<T>() where T : notnull => _provider.GetRequiredService<T>();
    }
}
