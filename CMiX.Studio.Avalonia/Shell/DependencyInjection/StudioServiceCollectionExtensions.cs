// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using CMiX.Core.Presets;
using CMiX.Core.Tempo;
using CMiX.Foundation.Networking.Credentials;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.FileDrop;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Shell.Settings.Theme;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.Studio.Avalonia.Views.Shell.Keyboard;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Shell.DependencyInjection;

// The object graph of the Studio. The app and the tests call it; a test registers its fakes after the call.
public static class StudioServiceCollectionExtensions
{
    public static IServiceCollection AddCMiXStudio(this IServiceCollection services, string userFolder, string programFolder, string tempFolder)
    {
        services.AddSingleton<Views.Shell.Windows.MainWindow>();
        services.AddSingleton<Main>();
        services.AddSingleton<MasterBeatTempo>();
        services.AddSingleton<BeatAnimations>();
        services.AddSingleton<Views.Shell.Windows.WindowCloseRules>();
        services.AddSingleton<MainMenu>();
        services.AddSingleton<ProjectPicture>();
        services.AddSingleton<ProjectFile>();
        services.AddSingleton<ProjectRecovery>();
        services.AddSingleton<RecentProjects>();
        services.AddSingleton<PinnedProjects>();
        services.AddSingleton<ProjectCardReader>();
        services.AddSingleton<ProjectList>();
        services.AddSingleton<ProjectsFolder>();
        services.AddSingleton<ProjectChoice>();
        services.AddSingleton<RunningShowQuestion>();
        services.AddSingleton<ProjectOpener>();
        services.AddSingleton<RunningShow>();
        services.AddSingleton<NewerCopy>();
        services.AddSingleton<StartPage>();
        services.AddSingleton<SyncSetup>();
        services.AddSingleton<NetworkStatus>();
        services.AddSingleton<Preferences>();
        services.AddSingleton(ProjectSession.Create);
        services.AddSingleton<UnsavedChanges>();
        services.AddSingleton(provider => new ProjectCopies(provider.GetRequiredService<ProjectSession>(),
                                                            provider.GetRequiredService<AutoSaveState>(),
                                                            tempFolder));
        services.AddSingleton(provider => new CrashSave(provider.GetRequiredService<CMiX.Core.Compositing.Project>(),
                                                        provider.GetRequiredService<SettingsSave>(),
                                                        provider.GetRequiredService<ProjectFile>(),
                                                        provider.GetRequiredService<ProjectCopies>(),
                                                        provider.GetRequiredService<Log>(),
                                                        provider.GetRequiredService<TimeProvider>(),
                                                        Environment.ProcessId));
        services.AddSingleton(provider => new AutoSave(provider.GetRequiredService<ProjectSession>(),
                                                       provider.GetRequiredService<ProjectFile>(),
                                                       provider.GetRequiredService<AutoSaveState>(),
                                                       provider.GetRequiredService<Log>(),
                                                       provider.GetRequiredService<TimeProvider>(),
                                                       provider.GetRequiredService<ProjectCopies>(),
                                                       Environment.ProcessId));
        services.AddSingleton<StudioStartup>();
        services.AddSingleton<IUnsavedChangesPrompt, UnsavedChangesPrompt>();
        services.AddSingleton<IRunningShowPrompt, RunningShowPrompt>();
        services.AddSingleton<Log>();
        services.AddSingleton<PreviewReceivers>();
        services.AddSingleton<PreviewSources>();
        services.AddSingleton<PreviewSelection>();
        services.AddSingleton<IOutputPicture, OutputPicture>();
        services.AddSingleton<LanguageWatcher>();
        services.AddSingleton<LutErrorWatcher>();
        services.AddSingleton<OtherStudioWatcher>();
        services.AddSingleton<ExpressionErrorWatcher>();
        services.AddSingleton<ClipboardErrorWatcher>();
        services.AddSingleton<RenderStepLog>();
        services.AddSingleton<MasterBeatReader>();
        services.AddSingleton<Views.Shell.Windows.WindowContext>();
        services.AddSingleton<ProjectTree>();
        services.AddSingleton<PanelFocusCycle>();
        services.AddSingleton(_ => new FirstSettings(userFolder, programFolder));
        services.AddSingleton(provider => new SettingsFile<ConnectionSettings>(Path.Combine(userFolder, ConnectionSettings.FileName),
                                                                               provider.GetRequiredService<FirstSettings>().Connection));
        services.AddSingleton(provider => new SettingsFile<PreferencesSettings>(Path.Combine(userFolder, PreferencesSettings.FileName),
                                                                                provider.GetRequiredService<FirstSettings>().Preferences));
        services.AddSingleton(provider => new SettingsFile<StateSettings>(Path.Combine(userFolder, StateSettings.FileName),
                                                                          provider.GetRequiredService<FirstSettings>().State));
        services.AddSingleton(_ => new SettingsFile<ShortcutFile>(Path.Combine(userFolder, ShortcutMap.FileName)));
        services.AddSingleton(_ => new SettingsFile<StartPageSettings>(Path.Combine(userFolder, StartPageSettings.FileName)));
        services.AddSingleton(provider => new SettingsSave([provider.GetRequiredService<SettingsFile<ConnectionSettings>>(),
                                                            provider.GetRequiredService<SettingsFile<PreferencesSettings>>(),
                                                            provider.GetRequiredService<SettingsFile<StateSettings>>(),
                                                            provider.GetRequiredService<SettingsFile<ShortcutFile>>(),
                                                            provider.GetRequiredService<SettingsFile<StartPageSettings>>()],
                                                           provider.GetRequiredService<Log>(),
                                                           provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton(_ => new ThemeSettingsFile(Path.Combine(programFolder, ThemeSettings.FileName)));
        services.AddSingleton<ICredentialStore, WindowsCredentialStore>();
        services.AddSingleton(provider =>
        {
            var state = new InterfaceState(provider.GetRequiredService<SettingsFile<PreferencesSettings>>(),
                                           provider.GetRequiredService<SettingsFile<StateSettings>>());
            state.Load();
            return state;
        });
        services.AddSingleton(provider =>
        {
            var state = new AutoSaveState(provider.GetRequiredService<SettingsFile<PreferencesSettings>>());
            state.Load();
            return state;
        });
        services.AddSingleton(provider =>
        {
            var state = new StartPageState(provider.GetRequiredService<SettingsFile<StartPageSettings>>());
            state.Load();
            return state;
        });
        services.AddSingleton<RecentAddsState>();
        services.AddSingleton(provider =>
        {
            var shortcuts = new ShortcutMap(provider.GetRequiredService<SettingsFile<ShortcutFile>>());
            shortcuts.Load();
            return shortcuts;
        });
        services.AddSingleton<IKeyboardLanguage, KeyboardLanguageWin32>();
        services.AddSingleton<ShortcutTable>();
        services.AddSingleton(_ => new PresetFiles(Path.Combine(userFolder, "Presets")));
        services.AddSingleton<PresetRepository>();
        services.AddSingleton<ShaderPresetFactory>(provider => item => new ShaderPreset(item,
            provider.GetRequiredService<PresetApplier>(),
            provider.GetRequiredService<UndoManager>(),
            provider.GetRequiredService<PresetRepository>()));
        services.AddSingleton<IDialogService>(_ => new DialogService(
            new MainWindowDialogManager(new EmptyViewLocator(), new DialogFactory())));
        return services;
    }
}
