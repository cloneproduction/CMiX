// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using CMiX.Core.Networking;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Studio.Avalonia.Editing;
using CMiX.Studio.Avalonia.FileDrop;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Prompts;
using CMiX.Studio.Avalonia.Session;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Settings.Theme;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Dialogs;
using CMiX.Studio.Avalonia.Views.Keyboard;
using CMiX.Studio.Avalonia.Views;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.DependencyInjection
{
    // The object graph of the Studio. The app and the tests call it; a test registers its fakes after the call.
    public static class StudioServiceCollectionExtensions
    {
        public static IServiceCollection AddCMiXStudio(this IServiceCollection services, string settingsPath, string shortcutsPath)
        {
            services.AddSingleton<Views.Windows.MainWindow>();
            services.AddSingleton<Main>();
            services.AddSingleton<ITempoStrip, MasterBeatTempo>();
            services.AddSingleton<BeatAnimations>();
            services.AddSingleton<Views.Windows.WindowCommands>();
            services.AddSingleton<Views.Windows.WindowCloseRules>();
            services.AddSingleton<MainMenu>();
            services.AddSingleton<ProjectFile>();
            services.AddSingleton<SyncSetup>();
            services.AddSingleton<Preferences>();
            services.AddSingleton(ProjectSession.Create);
            services.AddSingleton<UnsavedChanges>();
            services.AddSingleton(provider => new CrashSave(provider.GetRequiredService<CMiX.Core.Compositing.Project>(),
                                                            provider.GetRequiredService<StudioSettingsFile>(), Path.GetTempPath()));
            services.AddSingleton<StudioStartup>();
            services.AddSingleton<IUnsavedChangesPrompt, UnsavedChangesPrompt>();
            services.AddSingleton<IPresetRemovePrompt, PresetRemovePrompt>();
            services.AddSingleton<IMoveBlockedNotice, MoveBlockedNotice>();
            services.AddSingleton<IMessageNotice, MessageNotice>();
            services.AddSingleton<Views.Windows.WindowContext>();
            services.AddSingleton<ProjectTree>();
            services.AddSingleton<PanelFocusCycle>();
            services.AddSingleton(_ => new StudioSettingsFile(settingsPath));
            // The theme file is in the folder of the settings file.
            var themePath = Path.Combine(Path.GetDirectoryName(settingsPath) ?? string.Empty, ThemeSettings.FileName);
            services.AddSingleton(_ => new ThemeSettingsFile(themePath));
            services.AddSingleton<ICredentialStore, WindowsCredentialStore>();
            services.AddSingleton(provider =>
            {
                var state = new InterfaceState(provider.GetRequiredService<StudioSettingsFile>());
                state.Load();
                return state;
            });
            services.AddSingleton(_ =>
            {
                var shortcuts = new ShortcutMap(shortcutsPath);
                shortcuts.Load();
                return shortcuts;
            });
            services.AddSingleton<ShortcutTable>();
            // The presets folder is in the folder of the shortcut file.
            var presetsPath = Path.Combine(Path.GetDirectoryName(shortcutsPath) ?? string.Empty, "Presets");
            services.AddSingleton(provider => new PresetFiles(presetsPath, provider.GetRequiredService<FactoryPresets>()));
            services.AddSingleton<IDialogService>(provider => new DialogService(
                new MainWindowDialogManager(new EmptyViewLocator(), new DialogFactory()),
                viewModelFactory: type => provider.GetService(type)));
            services.AddSingleton<ManagerReorderFactory>(
                _ => (data, move) => new ManagerReorder(data, move));
            return services;
        }
    }
}
