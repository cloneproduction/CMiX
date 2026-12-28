// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using Avalonia.Headless.XUnit;
using CMiX.Core.Tests;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Credentials;
using CMiX.Studio.Avalonia.Language;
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

    [Fact]
    public void Connect_APortOfZero_ShowsThePortMessageAndSavesNothing()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<StudioSettingsFile>();
        FillGoodValues(viewModel);
        viewModel.Port = "0";

        viewModel.ConnectCommand.Execute(null);

        Assert.Equal("The port must be a whole number above zero.", viewModel.ErrorText);
        Assert.False(File.Exists(file.FilePath));
    }

    [Fact]
    public void Connect_ANegativeDatabase_ShowsTheDatabaseMessage()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<StudioSettingsFile>();
        FillGoodValues(viewModel);
        viewModel.Database = "-1";

        viewModel.ConnectCommand.Execute(null);

        Assert.Equal("The database must be a whole number of zero or more.", viewModel.ErrorText);
        Assert.False(File.Exists(file.FilePath));
    }

    [Fact]
    public void Connect_ASaveFailure_ShowsTheMessage()
    {
        // A file in the place of the folder makes the save fail.
        using var blocker = TempFolder.PathOnly("settingssync-blocker");
        File.WriteAllText(blocker.Path, string.Empty);
        var provider = TestServiceProviderFactory.Create(services =>
            services.AddSingleton(_ => new StudioSettingsFile(blocker.PathOf(StudioSettings.FileName))));
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var applied = false;
        viewModel.ConnectionApplied += (_, _) => applied = true;
        FillGoodValues(viewModel);

        viewModel.ConnectCommand.Execute(null);

        Assert.StartsWith("The sync settings are not saved: ", viewModel.ErrorText);
        Assert.False(applied);
    }

    [Fact]
    public void Connect_GoodValues_SavesTheFileAndKeepsTheInterfacePart()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<StudioSettingsFile>();
        var peer = provider.GetRequiredService<SyncPeer>();
        file.Save(new StudioSettings { Interface = new InterfaceSettings { ShowKeyHints = false } });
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
            Assert.False(saved.Interface.ShowKeyHints);
            Assert.True(applied);
        }
        finally
        {
            peer.Dispose();
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    [Fact]
    public void Connect_AfterAChangeOfTheInterface_KeepsTheChange()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<StudioSettingsFile>();
        var peer = provider.GetRequiredService<SyncPeer>();
        file.Current.Interface.ShowKeyHints = false;
        FillGoodValues(viewModel);

        try
        {
            viewModel.ConnectCommand.Execute(null);

            Assert.False(file.Load().Interface.ShowKeyHints);
        }
        finally
        {
            peer.Dispose();
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    [Fact]
    public void LoadConnection_AFile_FillsTheBoxesAndClearsTheError()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<StudioSettingsFile>();
        file.Save(new StudioSettings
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

    [Fact]
    public void LoadConnectionOnce_ASecondCall_KeepsTheTypedValues()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        provider.GetRequiredService<StudioSettingsFile>().Current.Redis.Port = 6390;

        viewModel.LoadConnectionOnce();
        Assert.Equal("6390", viewModel.Port);
        viewModel.Port = "7002";
        viewModel.LoadConnectionOnce();

        Assert.Equal("7002", viewModel.Port);
    }

    [Fact]
    public void IsUserEditable_ACredentialNameAndTheToggle_IsFalse()
    {
        var viewModel = TestServiceProviderFactory.Create().GetRequiredService<SyncSetup>();

        viewModel.UseCredentialManager = true;
        viewModel.CredentialName = "MyRedis";

        Assert.False(viewModel.IsUserEditable);
    }

    [Fact]
    public void ShowEndpoint_ACredential_NamesTheUserSource()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<StudioSettingsFile>();
        var peer = provider.GetRequiredService<SyncPeer>();
        ((FakeCredentialStore)provider.GetRequiredService<ICredentialStore>()).Add("MyRedis", "vault-user", "secret");
        file.Save(new StudioSettings { Redis = new RedisSettings { UseCredentialManager = true, CredentialName = "MyRedis" } });
        peer.Start(SyncOptions.Defaults with { Port = 1, User = "vault-user", KeyPrefix = "cmix:test-settingssync" });

        try
        {
            viewModel.ShowEndpointCommand.Execute(null);

            Assert.Equal("127.0.0.1:1 db 0, user vault-user from credential MyRedis", viewModel.EndpointText);
        }
        finally
        {
            peer.Dispose();
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    [AvaloniaTheory]
    [InlineData("", "127.0.0.1:1 db 0, user operator from file", "127.0.0.1:1 数据库 0，用户 operator（来自文件）")]
    [InlineData("MyRedis", "127.0.0.1:1 db 0, user operator from credential MyRedis", "127.0.0.1:1 数据库 0，用户 operator（来自凭据 MyRedis）")]
    [InlineData("Other", "127.0.0.1:1 db 0, user operator from file, credential Other not found", "127.0.0.1:1 数据库 0，用户 operator（来自文件，未找到凭据 Other）")]
    public void EndpointText_LanguageChangedTwoTimes_FollowsAtOnce(string credential, string english, string chinese)
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<StudioSettingsFile>();
        using var peer = provider.GetRequiredService<SyncPeer>();
        provider.GetRequiredService<LanguageWatcher>().Attach();
        ((FakeCredentialStore)provider.GetRequiredService<ICredentialStore>()).Add("MyRedis", "operator", "secret");
        file.Current.Redis.UseCredentialManager = credential.Length > 0;
        file.Current.Redis.CredentialName = credential;
        peer.Start(SyncOptions.Defaults with { Port = 1, User = "operator", KeyPrefix = "cmix:test-settingssync" });

        viewModel.ShowEndpointCommand.Execute(null);

        Assert.Equal(english, viewModel.EndpointText);
        var state = provider.GetRequiredService<InterfaceState>();
        for (var i = 0; i < 2; i++)
            LanguageScope.ChangeTwoTimes(state, () => Assert.Equal(chinese, viewModel.EndpointText), () => Assert.Equal(english, viewModel.EndpointText));
    }

    [Fact]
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

    [Fact]
    public void Pull_OfASavedProject_AsksNothing()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var prompt = provider.GetRequiredService<FakeUnsavedChangesPrompt>();
        provider.GetRequiredService<UnsavedChanges>().MarkSaved();

        viewModel.PullCommand.Execute(null);

        Assert.Equal(0, prompt.TimesAsked);
    }

    [Fact]
    public void Connect_WithChangedAutoSaveSettings_KeepsThemInTheFileAfterEachConnect()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var file = provider.GetRequiredService<StudioSettingsFile>();
        var peer = provider.GetRequiredService<SyncPeer>();
        var autoSave = provider.GetRequiredService<AutoSaveState>();
        autoSave.Minutes = 10;
        autoSave.Folder = @"D:\Backups";
        FillGoodValues(viewModel);

        try
        {
            viewModel.ConnectCommand.Execute(null);
            viewModel.ConnectCommand.Execute(null);

            var saved = new StudioSettingsFile(file.FilePath).Load().AutoSave;
            Assert.Equal(10, saved.Minutes);
            Assert.Equal(@"D:\Backups", saved.Folder);
            Assert.Equal(10, file.Current.AutoSave.Minutes);
        }
        finally
        {
            peer.Dispose();
            TestServiceProviderFactory.RemoveSettingsFolderOf(file);
        }
    }

    [Fact]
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
