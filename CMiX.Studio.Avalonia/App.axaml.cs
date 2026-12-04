// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using CMiX.Core;
using CMiX.Core.Compositing;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Networking;
using CMiX.Core.Persistence;
using CMiX.Studio.Avalonia.DependencyInjection;
using CMiX.Studio.Avalonia.Session;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Settings.Theme;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Themes;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.UI.Themes;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia
{
    public partial class App : Application
    {
        // The rule for ambient statics in this app, so the two that exist do not become a
        // habit. A static is acceptable only when the consumer has no injection point at all:
        // either XAML constructs it and its code behind cannot take constructor arguments
        // (ValueDragSource, reached from the value editors), or it runs at process level after the
        // container is gone (_crashSaveProject and _crashSaveSettings, read by the unhandled exception handler).
        // Anything a container builds takes a constructor dependency instead, which is why the
        // view models, the managers and the messenger are all injected rather than reachable
        // here.
        private static Project? _crashSaveProject;
        private static StudioSettingsFile? _crashSaveSettings;

        public override void Initialize()
        {
            StudioIcons.Register();
            AvaloniaXamlLoader.Load(this);
            // A value editor hands its value; the value opens its own drag.
            ValueDragSource.BeginDragHandler = BeginDragOf;
            // A press outside the open popups only closes them (see OutsideClick).
            CMiX.UI.Popups.OutsideClick.Install();
            // A press, a drag to a row of the popup and the release pick the row (see PopupPressDrag).
            CMiX.UI.Popups.PopupPressDrag.Install();
            // A drag of the title of a menu under the cursor moves the menu (see PopupMove).
            CMiX.UI.Popups.PopupMove.Install();
            // A TextBox with the focus ends the typing on a press (see CancelOnRightClick).
            CMiX.UI.Modes.CancelOnRightClick.InstallForEveryTextBox();
            // Registered last so explicit templates declared in views win over the reflection locator.
            DataTemplates.Add(new Views.ViewModelToViewTemplate());
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                var serviceCollection = new ServiceCollection();
                serviceCollection.AddLogging();

                serviceCollection.AddCMiXCore();
                serviceCollection.AddCMiXStudio(StudioSettings.DefaultPath, ShortcutMap.DefaultPath);

                IServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
                _crashSaveProject = serviceProvider.GetRequiredService<Project>();
                var settingsFile = serviceProvider.GetRequiredService<StudioSettingsFile>();
                _crashSaveSettings = settingsFile;
                var credentialStore = serviceProvider.GetRequiredService<ICredentialStore>();
                // Post, not Invoke, so the Redis reader thread never waits for the UI thread.
                serviceProvider.GetRequiredService<SyncPeer>().StartAsStudio(
                    serviceProvider.GetRequiredService<ControlMessenger>(),
                    a => Dispatcher.UIThread.Post(a), settingsFile.Current.Resolve(credentialStore).Options);

                // The roles of theme.json shadow the theme. A key the file does not name keeps the value of the theme.
                ThemeColors.Apply(Resources, serviceProvider.GetRequiredService<ThemeSettingsFile>().Load().Roles());

                serviceProvider.GetRequiredService<BeatAnimations>().Attach();

                var mainWindow = serviceProvider.GetRequiredService<Views.Windows.MainWindow>();
                mainWindow.DataContext = serviceProvider.GetRequiredService<MainViewModel>();
                serviceProvider.GetRequiredService<ControlRegistry>().ActivateAll();
                // The new session is the saved state. The window asks about unsaved changes against it.
                serviceProvider.GetRequiredService<UnsavedChanges>().MarkSaved();
                desktop.MainWindow = mainWindow;
            }

            base.OnFrameworkInitializationCompleted();
        }

        internal static void HandleUnhandledException(object exceptionObj)
        {
            try
            {
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "cmix-crash.txt"), $"{DateTime.Now}: {exceptionObj}\n");
            }
            catch
            {
                // Logging must never throw during crash handling.
            }

            EmergencySave();
        }

        private static void EmergencySave()
        {
            try
            {
                if (_crashSaveProject == null) return;

                var projectModel = (ProjectModel)_crashSaveProject.ToModel();
                ProjectSerializer.Save(projectModel, Path.Combine(Path.GetTempPath(), "cmix-emergency.cmix"));
                _crashSaveSettings?.SaveCurrent();
            }
            catch
            {
                // Emergency save must never throw during crash handling.
            }
        }

        private static CMiX.UI.Values.IValueDrag? BeginDragOf(object? value)
        {
            if (value is not IDraggable draggable) return null;

            return new ValueDragOfEditor(draggable.BeginDrag());
        }

        // Gives the drag of a Core value to a value editor of CMiX.UI.
        private sealed class ValueDragOfEditor : CMiX.UI.Values.IValueDrag
        {
            private readonly CMiX.Core.IValueDrag _drag;

            public ValueDragOfEditor(CMiX.Core.IValueDrag drag) => _drag = drag;

            public void Dispose() => _drag.Dispose();

            public void Cancel() => _drag.Cancel();
        }
    }
}
