// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Studio.Avalonia.Shell.Settings;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

public class ConnectionSettingsTests
{
    [Fact]
    public void FromSyncOptions_ThenToSyncOptions_GivesTheSameOptions()
    {
        var original = new SyncOptions("10.0.0.5", 6400, 2, "studio-user", "secret", "cmix:studio", "MyStudio", "engine");

        var roundTripped = ConnectionSettings.FromSyncOptions(original).ToSyncOptions();

        Assert.Equal(original.Ip, roundTripped.Ip);
        Assert.Equal(original.Port, roundTripped.Port);
        Assert.Equal(original.Database, roundTripped.Database);
        Assert.Equal(original.User, roundTripped.User);
        Assert.Equal(original.Password, roundTripped.Password);
        Assert.Equal(original.KeyPrefix, roundTripped.KeyPrefix);
        Assert.Equal(original.PeerName, roundTripped.PeerName);
        Assert.Equal("studio", roundTripped.Role);
    }

    private static FakeCredentialStore StoreWithMyRedis()
    {
        var store = new FakeCredentialStore();
        store.Add("MyRedis", "alice", "secret");
        return store;
    }

    [Fact]
    public void Resolve_UseOff_IgnoresStore()
    {
        var settings = new ConnectionSettings
        {
            Redis = new RedisSettings { User = "fileUser", UseCredentialManager = false, CredentialName = "MyRedis" }
        };

        var resolved = settings.Resolve(StoreWithMyRedis());

        Assert.Equal("fileUser", resolved.Options.User);
        Assert.Equal("from file", resolved.UserSource);
    }

    [Fact]
    public void Resolve_UseOnWithEmptyName_UsesFile()
    {
        var settings = new ConnectionSettings
        {
            Redis = new RedisSettings { User = "fileUser", UseCredentialManager = true, CredentialName = "" }
        };

        var resolved = settings.Resolve(StoreWithMyRedis());

        Assert.Equal("fileUser", resolved.Options.User);
        Assert.Equal("from file", resolved.UserSource);
    }

    [Fact]
    public void Resolve_UseOnAndFound_TakesCredential()
    {
        var settings = new ConnectionSettings
        {
            Redis = new RedisSettings { User = "fileUser", UseCredentialManager = true, CredentialName = "MyRedis" }
        };

        var resolved = settings.Resolve(StoreWithMyRedis());

        Assert.Equal("alice", resolved.Options.User);
        Assert.Equal("secret", resolved.Options.Password);
        Assert.Equal("from credential MyRedis", resolved.UserSource);
        Assert.Equal("Studio", resolved.Options.PeerName);
        Assert.Equal("studio", resolved.Options.Role);
    }

    [Fact]
    public void Resolve_UseOnAndNotFound_UsesFile()
    {
        var settings = new ConnectionSettings
        {
            Redis = new RedisSettings { User = "", Password = "", UseCredentialManager = true, CredentialName = "Other" }
        };

        var resolved = settings.Resolve(StoreWithMyRedis());

        Assert.Equal("default", resolved.Options.User);
        Assert.Equal("", resolved.Options.Password);
        Assert.Equal("from file, credential Other not found", resolved.UserSource);
    }

    [Theory]
    [InlineData("{ \"Redis\": null }")]
    [InlineData("{ }")]
    public void Load_AFileWithNoRedis_GivesTheFallbacks(string text)
    {
        using var temp = TempFolder.Create("connectionsettings");
        var file = new SettingsFile<ConnectionSettings>(temp.File(ConnectionSettings.FileName, text));

        Assert.Equal("127.0.0.1", file.Load().ToSyncOptions().Ip);
        Assert.Equal("127.0.0.1", file.Load().Resolve(StoreWithMyRedis()).Options.Ip);
        Assert.False(file.IsUnread);
    }

    // The file that a user gives to --settings-file today.
    [Fact]
    public void Load_AShippedFileOfToday_ReadsAsItIs()
    {
        using var temp = TempFolder.Create("connectionsettings");
        var file = new SettingsFile<ConnectionSettings>(temp.File(ConnectionSettings.FileName, """
            {
              "Redis": {
                "Ip": "10.0.0.5",
                "Port": 6400,
                "Database": 2,
                "UseCredentialManager": false,
                "CredentialName": "MyRedis",
                "User": "studio-user",
                "Password": "secret",
                "KeyPrefix": "cmix:show",
                "PeerName": "Desk"
              }
            }
            """));

        var loaded = file.Load();
        var options = loaded.ToSyncOptions();

        Assert.False(file.IsUnread);
        Assert.Null(loaded.ExtensionData);
        Assert.Null(loaded.Redis.ExtensionData);
        Assert.Equal("10.0.0.5", options.Ip);
        Assert.Equal(6400, options.Port);
        Assert.Equal(2, options.Database);
        Assert.Equal("studio-user", options.User);
        Assert.Equal("secret", options.Password);
        Assert.Equal("cmix:show", options.KeyPrefix);
        Assert.Equal("Desk", options.PeerName);
        Assert.Equal("MyRedis", loaded.Redis.CredentialName);
    }
}
