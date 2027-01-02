// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using Avalonia.Headless.XUnit;
using CMiX.Core.Tests;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Networking;

public class SyncSetupTests
{
    // Port 1 fails at once, so no test reaches a Redis server or the cmix:default keys.
    private static void FillGoodValues(SyncSetup viewModel)
    {
        viewModel.Ip = "127.0.0.1";
        viewModel.Port = "1";
        viewModel.Database = "0";
        viewModel.User = "default";
        viewModel.Password = string.Empty;
        viewModel.KeyPrefix = "cmix:test-settingssync";
        viewModel.PeerName = "Studio";
    }

    [AvaloniaFact]
    public void Connect_APortOfZero_ShowsThePortMessageAndSavesNothing()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<SettingsFile<ConnectionSettings>>();
        FillGoodValues(viewModel);
        viewModel.Port = "0";

        viewModel.ConnectCommand.Execute(null);

        Assert.Equal("The port must be a whole number above zero.", viewModel.ErrorText);
        Assert.False(File.Exists(file.FilePath));
    }

    [AvaloniaFact]
    public void Connect_ANegativeDatabase_ShowsTheDatabaseMessage()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<SettingsFile<ConnectionSettings>>();
        FillGoodValues(viewModel);
        viewModel.Database = "-1";

        viewModel.ConnectCommand.Execute(null);

        Assert.Equal("The database must be a whole number of zero or more.", viewModel.ErrorText);
        Assert.False(File.Exists(file.FilePath));
    }

    [AvaloniaFact]
    public void Connect_ASaveFailure_ShowsTheMessage()
    {
        // A file in the place of the folder makes the save fail.
        using var blocker = TempFolder.PathOnly("settingssync-blocker");
        File.WriteAllText(blocker.Path, string.Empty);
        var provider = TestServiceProviderFactory.Create(services =>
            services.AddSingleton(_ => new SettingsFile<ConnectionSettings>(blocker.PathOf(ConnectionSettings.FileName))));
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var applied = false;
        viewModel.ConnectionApplied += (_, _) => applied = true;
        FillGoodValues(viewModel);

        viewModel.ConnectCommand.Execute(null);

        Assert.StartsWith("The sync settings are not saved: ", viewModel.ErrorText);
        Assert.False(applied);
    }

    [AvaloniaFact]
    public void Connect_ABadPathOfTheSettingsTwoTimes_ShowsTheMessage()
    {
        var provider = TestServiceProviderFactory.Create(services =>
            services.AddSingleton(_ => new SettingsFile<ConnectionSettings>("a\0folder\\connection.json")));
        var viewModel = provider.GetRequiredService<SyncSetup>();
        FillGoodValues(viewModel);

        viewModel.ConnectCommand.Execute(null);
        viewModel.ConnectCommand.Execute(null);

        Assert.StartsWith("The sync settings are not saved: ", viewModel.ErrorText);
    }

    [AvaloniaFact]
    public void Connect_GoodValues_SavesTheFile()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<SettingsFile<ConnectionSettings>>();
        var peer = provider.GetRequiredService<SyncPeer>();
        var applied = false;
        viewModel.ConnectionApplied += (_, _) => applied = true;
        FillGoodValues(viewModel);

        try
        {
            viewModel.ConnectCommand.Execute(null);
            var saved = file.Load();

            Assert.Equal(string.Empty, viewModel.ErrorText);
            Assert.Equal(1, saved.Redis.Port);
            Assert.Equal("cmix:test-settingssync", saved.Redis.KeyPrefix);
            Assert.True(applied);
        }
        finally
        {
            peer.Dispose();
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    // The name, the text and the write time of each file of the user folder.
    private static List<string> FilesOf(string folder) =>
        Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Order()
            .Select(path => $"{path} {File.GetLastWriteTimeUtc(path):O} {File.ReadAllText(path)}")
            .ToList();

    [AvaloniaFact]
    public void Connect_Twice_WritesOnlyTheConnectionFile()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<SettingsFile<ConnectionSettings>>();
        var stateFile = provider.GetRequiredService<SettingsFile<StateSettings>>();
        var peer = provider.GetRequiredService<SyncPeer>();
        provider.GetRequiredService<SettingsFile<PreferencesSettings>>().Save(new PreferencesSettings());
        stateFile.Save(new StateSettings { EngineListCount = 12 });
        File.SetLastWriteTimeUtc(stateFile.FilePath, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var folder = Path.GetDirectoryName(stateFile.FilePath)!;
        var before = FilesOf(folder);
        FillGoodValues(viewModel);

        try
        {
            foreach (var prefix in new[] { "cmix:test-first", "cmix:test-second" })
            {
                viewModel.KeyPrefix = prefix;
                viewModel.ConnectCommand.Execute(null);

                Assert.Equal(prefix, new SettingsFile<ConnectionSettings>(file.FilePath).Load().Redis.KeyPrefix);
                Assert.Equal(before, FilesOf(folder).Where(text => !text.StartsWith(file.FilePath + " ")));
            }
        }
        finally
        {
            peer.Dispose();
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    [AvaloniaFact]
    public void Connect_WhileTheFileIsLocked_ShowsTheMessageAndWorksAfterTheLock()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<SettingsFile<ConnectionSettings>>();
        var peer = provider.GetRequiredService<SyncPeer>();
        file.Save(new ConnectionSettings { Redis = new RedisSettings { Ip = "10.0.0.5" } });
        var applied = 0;
        viewModel.ConnectionApplied += (_, _) => applied++;
        FillGoodValues(viewModel);

        try
        {
            using (File.Open(file.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                for (var attempt = 0; attempt < 2; attempt++)
                {
                    viewModel.ErrorText = string.Empty;
                    viewModel.ConnectCommand.Execute(null);
                    Assert.StartsWith("The sync settings are not saved: ", viewModel.ErrorText);
                }

                Assert.Equal("10.0.0.5", new SettingsFile<ConnectionSettings>(file.FilePath).Load().Redis.Ip);
                Assert.Equal(0, applied);
            }

            viewModel.ConnectCommand.Execute(null);

            Assert.Equal(string.Empty, viewModel.ErrorText);
            Assert.Equal("127.0.0.1", new SettingsFile<ConnectionSettings>(file.FilePath).Load().Redis.Ip);
            Assert.Equal(1, applied);
        }
        finally
        {
            peer.Dispose();
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    [AvaloniaFact]
    public void Connect_AFileWithUnknownKeys_KeepsThemAfterEachConnect()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<SettingsFile<ConnectionSettings>>();
        var peer = provider.GetRequiredService<SyncPeer>();
        Directory.CreateDirectory(Path.GetDirectoryName(file.FilePath)!);
        File.WriteAllText(file.FilePath, "{ \"Later\": 1, \"Redis\": { \"Ip\": \"10.0.0.5\", \"Inside\": \"kept\" } }");
        FillGoodValues(viewModel);

        try
        {
            viewModel.ConnectCommand.Execute(null);
            viewModel.ConnectCommand.Execute(null);

            var saved = new SettingsFile<ConnectionSettings>(file.FilePath).Load();
            Assert.Equal("127.0.0.1", saved.Redis.Ip);
            Assert.Equal(1, saved.ExtensionData!["Later"].GetInt32());
            Assert.Equal("kept", saved.Redis.ExtensionData!["Inside"].GetString());
        }
        finally
        {
            peer.Dispose();
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    [AvaloniaFact]
    public void Connect_AFileWithRedisNull_SavesTheValues()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<SettingsFile<ConnectionSettings>>();
        var peer = provider.GetRequiredService<SyncPeer>();
        Directory.CreateDirectory(Path.GetDirectoryName(file.FilePath)!);
        File.WriteAllText(file.FilePath, "{ \"Redis\": null }");
        FillGoodValues(viewModel);

        try
        {
            viewModel.ConnectCommand.Execute(null);

            Assert.Equal(1, new SettingsFile<ConnectionSettings>(file.FilePath).Load().Redis.Port);
        }
        finally
        {
            peer.Dispose();
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    [AvaloniaFact]
    public void LoadConnection_AFile_FillsTheBoxesAndClearsTheError()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<SettingsFile<ConnectionSettings>>();
        file.Save(new ConnectionSettings
        {
            Redis = new RedisSettings { Ip = "10.0.0.5", Port = 6390, Database = 2, KeyPrefix = "cmix:test-load", UseCredentialManager = true, CredentialName = "MyRedis" }
        });
        viewModel.ErrorText = "An old message";

        try
        {
            viewModel.LoadConnectionCommand.Execute(null);

            Assert.Equal("10.0.0.5", viewModel.Ip);
            Assert.Equal("6390", viewModel.Port);
            Assert.Equal("2", viewModel.Database);
            Assert.Equal("cmix:test-load", viewModel.KeyPrefix);
            Assert.True(viewModel.UseCredentialManager);
            Assert.Equal("MyRedis", viewModel.CredentialName);
            Assert.Equal(string.Empty, viewModel.ErrorText);
        }
        finally
        {
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    [AvaloniaFact]
    public void LoadConnectionOnce_ASecondCall_KeepsTheTypedValues()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        provider.GetRequiredService<SettingsFile<ConnectionSettings>>().Current.Redis.Port = 6390;

        viewModel.LoadConnectionOnce();
        Assert.Equal("6390", viewModel.Port);
        viewModel.Port = "7002";
        viewModel.LoadConnectionOnce();

        Assert.Equal("7002", viewModel.Port);
    }

    [AvaloniaFact]
    public void IsUserEditable_ACredentialNameAndTheToggle_IsFalse()
    {
        var viewModel = TestServiceProviderFactory.Create().GetRequiredService<SyncSetup>();

        viewModel.UseCredentialManager = true;
        viewModel.CredentialName = "MyRedis";

        Assert.False(viewModel.IsUserEditable);
    }

    [AvaloniaFact]
    public void Pull_WithUnsavedChanges_AsksBeforeEachPull()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var prompt = provider.GetRequiredService<FakeUnsavedChangesPrompt>();
        prompt.Answer = UnsavedChangesChoice.Cancel;

        viewModel.PullCommand.Execute(null);
        viewModel.PullCommand.Execute(null);

        Assert.Equal(2, prompt.TimesAsked);
    }

    [AvaloniaFact]
    public void Pull_OfASavedProject_AsksNothing()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var prompt = provider.GetRequiredService<FakeUnsavedChangesPrompt>();
        provider.GetRequiredService<UnsavedChanges>().MarkSaved();

        viewModel.PullCommand.Execute(null);

        Assert.Equal(0, prompt.TimesAsked);
    }

    [AvaloniaFact]
    public void Connect_WithChangedInterfaceAndAutoSaveSettings_KeepsThemForTheirOwnFile()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<SettingsFile<PreferencesSettings>>();
        var peer = provider.GetRequiredService<SyncPeer>();
        var autoSave = provider.GetRequiredService<AutoSaveState>();
        file.Change(settings => settings.Interface.ShowKeyHints = false);
        autoSave.Minutes = 10;
        autoSave.Folder = @"D:\Backups";
        FillGoodValues(viewModel);

        try
        {
            viewModel.ConnectCommand.Execute(null);
            viewModel.ConnectCommand.Execute(null);
            file.SaveCurrent();

            var saved = new SettingsFile<PreferencesSettings>(file.FilePath).Load();
            Assert.False(saved.Interface.ShowKeyHints);
            Assert.Equal(10, saved.AutoSave.Minutes);
            Assert.Equal(@"D:\Backups", saved.AutoSave.Folder);
        }
        finally
        {
            peer.Dispose();
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    [AvaloniaFact]
    public void Pull_ThatDoesNotJoin_KeepsThePathOfTheProject()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var projectFile = provider.GetRequiredService<ProjectFile>();
        provider.GetRequiredService<UnsavedChanges>().MarkSaved();
        projectFile.ProjectPath = @"C:\shows\Old.cmix";

        viewModel.PullCommand.Execute(null);
        viewModel.PullCommand.Execute(null);

        Assert.Equal(@"C:\shows\Old.cmix", projectFile.ProjectPath);
        Assert.False(projectFile.HasUnsavedChanges);
    }
}
