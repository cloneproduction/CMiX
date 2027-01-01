// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using CMiX.Studio.Avalonia.Shell.DependencyInjection;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Language;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.DependencyInjection;

// The start of the Studio, with an in-memory store, so no test connects to Redis.
public class StudioStartupTests : IAsyncLifetime
{
    private readonly FakeTimeProvider time = new();
    private readonly IServiceProvider provider;

    public StudioStartupTests()
    {
        provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => new InMemorySyncStore());
            services.AddSingleton<TimeProvider>(time);
        });
    }

    public Task InitializeAsync() => Task.CompletedTask;

    // A peer that still posts after its test can break the dispatcher of the next test.
    public async Task DisposeAsync()
    {
        provider.GetRequiredService<AutoSave>().Detach();
        provider.GetRequiredService<NetworkStatus>().Detach();
        var peer = provider.GetRequiredService<SyncPeer>();
        peer.Stop();
        await peer.Stopped;
        provider.GetRequiredService<TempFolder>().Dispose();
        TestServiceProviderFactory.RemoveSettingsFolderOf(SettingsFile);
    }

    private SettingsFile<ConnectionSettings> SettingsFile => provider.GetRequiredService<SettingsFile<ConnectionSettings>>();

    private string SavedIp() => new SettingsFile<ConnectionSettings>(SettingsFile.FilePath).Load().Redis.Ip;

    private void ChangeIp(string ip) => SettingsFile.Change(settings => settings.Redis.Ip = ip);

    private void PassTheDelayOfTheSave()
    {
        time.Now += (long)(SettingsSave.Delay.TotalSeconds * time.TimestampFrequency);
        time.FireDueTimers();
        Dispatcher.UIThread.RunJobs();
    }

    private MainWindow Start() => provider.GetRequiredService<StudioStartup>().Start(new ResourceDictionary());

    [AvaloniaFact]
    public void Start_TheStudio_GivesTheMainWindowOfTheContainerItsViewModel()
    {
        var window = Start();

        Assert.Same(provider.GetRequiredService<MainWindow>(), window);
        Assert.Same(provider.GetRequiredService<Main>(), window.DataContext);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Start_TheSettingOfTheStartPage_OpensThePageOnlyWhenItIsOn(bool isOn)
    {
        provider.GetRequiredService<InterfaceState>().ShowStartPage = isOn;

        Start();

        Assert.Equal(isOn, provider.GetRequiredService<StartPage>().IsOpen);
    }

    [AvaloniaFact]
    public void CreateMainWindow_TheSettingOfTheStartPageIsOn_KeepsThePageClosed()
    {
        Assert.True(provider.GetRequiredService<InterfaceState>().ShowStartPage);

        provider.GetRequiredService<StudioStartup>().CreateMainWindow();

        Assert.False(provider.GetRequiredService<StartPage>().IsOpen);
    }

    [AvaloniaFact]
    public void Start_TheStudio_StartsThePeerAsTheWriter()
    {
        Start();

        Assert.True(provider.GetRequiredService<SyncPeer>().IsWriter);
    }

    [AvaloniaFact]
    public void Start_TheStudio_StartsTheMessagesWithTheOptionsOfThePeer()
    {
        Start();

        var started = Assert.Single(provider.GetRequiredService<FakeLatestMessages>().StartedOptions);
        Assert.Same(provider.GetRequiredService<SyncPeer>().Options, started);
    }

    [AvaloniaFact]
    public void Start_TheStudio_ActivatesTheProject()
    {
        Start();

        var project = provider.GetRequiredService<Project>();
        Assert.True(project.Name.IsActive);
        Assert.True(project.Hidden.IsActive);
        Assert.True(project.Solo.IsActive);
    }

    [AvaloniaFact]
    public void Start_TheStudio_StartsTheTimerOfTheAutoSave()
    {
        Start();
        var timersAfterStart = time.TimerCount;

        provider.GetRequiredService<AutoSave>().Detach();

        Assert.Equal(timersAfterStart - 1, time.TimerCount);
    }

    [AvaloniaFact]
    public void Start_TheStudio_StartsTheNetworkStatusOfTheMainViewModel()
    {
        Start();
        var timersAfterStart = time.TimerCount;

        provider.GetRequiredService<Main>().NetworkStatus.Detach();

        Assert.Equal(timersAfterStart - 1, time.TimerCount);
    }

    [AvaloniaFact]
    public void Close_TheMainWindow_StopsTheTimersOfTheAutoSaveAndTheNetworkStatus()
    {
        var window = Start();
        window.Show();
        var timersAfterStart = time.TimerCount;

        window.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(timersAfterStart - 2, time.TimerCount);
    }

    [AvaloniaFact]
    public void Start_TheStudio_StartsNoTimerForTheSettings()
    {
        Start();
        var timersAfterStart = time.TimerCount;

        provider.GetRequiredService<SettingsSave>().Detach();

        Assert.Equal(timersAfterStart, time.TimerCount);
    }

    [AvaloniaFact]
    public void Start_ThenAChangeOfTheSettings_SavesItAfterTheDelay()
    {
        Start();

        ChangeIp("10.0.0.6");
        Assert.False(File.Exists(SettingsFile.FilePath));
        PassTheDelayOfTheSave();

        Assert.Equal("10.0.0.6", SavedIp());
    }

    [AvaloniaFact]
    public void Close_AChangeThatWaits_SavesItAndNoLaterTimerWrites()
    {
        var window = Start();
        window.Show();
        ChangeIp("10.0.0.6");

        window.Close();
        Assert.Equal("10.0.0.6", SavedIp());

        ChangeIp("10.0.0.7");
        PassTheDelayOfTheSave();
        Assert.Equal("10.0.0.6", SavedIp());
    }

    [AvaloniaFact]
    public void Close_TheDiskRefusesTheWrite_ClosesTheWindow()
    {
        var window = Start();
        window.Show();
        var isClosed = false;
        window.Closed += (_, _) => isClosed = true;
        ChangeIp("10.0.0.6");
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile.FilePath)!);

        // A lock on the temporary file stands for a disk that refuses the write.
        using (File.Open(SettingsFile.FilePath + ".tmp", FileMode.OpenOrCreate, FileAccess.Read, FileShare.None))
            window.Close();

        Assert.True(isClosed);
        Assert.False(File.Exists(SettingsFile.FilePath));
    }

    [AvaloniaFact]
    public void Start_TheStudio_MakesTheNewSessionTheSavedState()
    {
        provider.GetRequiredService<Project>().CompositionManager.Edits.AddItem(typeof(Composition));

        Start();

        Assert.False(provider.GetRequiredService<UnsavedChanges>().HasChanges);
    }

    [AvaloniaFact]
    public void CreateMainWindow_ChineseInTheSettingsFile_HasTheChineseWordsBeforeTheWindowExists()
    {
        var file = provider.GetRequiredService<SettingsFile<PreferencesSettings>>();
        file.Save(new PreferencesSettings { Interface = new InterfaceSettings { Language = "zh-Hans" } });
        var wordAtTheWindow = "";
        var chinese = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton(_ =>
            {
                var state = new InterfaceState(file, provider.GetRequiredService<SettingsFile<StudioSettings>>());
                state.Load();
                return state;
            });
            services.AddSingleton(services =>
            {
                wordAtTheWindow = UiText.Of("Language");
                return ActivatorUtilities.CreateInstance<MainWindow>(services);
            });
        });

        try
        {
            chinese.GetRequiredService<StudioStartup>().CreateMainWindow();

            Assert.Equal("语言 (Language)", wordAtTheWindow);
        }
        finally
        {
            UiText.SetTable(Application.Current!, TextTable.English);
            chinese.GetRequiredService<TempFolder>().Dispose();
        }
    }
}
