// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using Avalonia.Headless.XUnit;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.DependencyInjection;
using CMiX.Studio.Avalonia.Shell.Settings;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

public sealed class FirstSettingsTests : IDisposable
{
    private const string Shipped = "{ \"Redis\": { \"Ip\": \"10.0.0.5\" }, \"Interface\": { \"Language\": \"tr\" } }";

    private readonly TempFolder temp = TempFolder.Create("firstsettings");

    public void Dispose() => temp.Dispose();

    private FirstSettings Create() => new(temp.PathOf("user"), temp.PathOf("program"));

    private void Ship(string text) => temp.File(Path.Combine("program", StudioSettings.FileName), text);

    [Fact]
    public void Studio_ShippedFile_GivesItsSettings()
    {
        Ship(Shipped);

        var settings = Create().Studio();

        Assert.Equal("10.0.0.5", settings?.Redis.Ip);
        Assert.Equal("tr", settings?.Interface.Language);
    }

    [Fact]
    public void Studio_CalledTwice_GivesAnObjectOfItsOwnToEachCall()
    {
        Ship(Shipped);
        var first = Create();
        first.Studio()!.Redis.Ip = "10.0.0.6";

        Assert.Equal("10.0.0.5", first.Studio()?.Redis.Ip);
    }

    [Fact]
    public void Studio_NoShippedFile_GivesNull() => Assert.Null(Create().Studio());

    [Fact]
    public void Studio_DamagedShippedFile_GivesNull()
    {
        Ship("{ not json");

        Assert.Null(Create().Studio());
    }

    [Fact]
    public void Connection_NoOldFile_GivesNull()
    {
        var first = Create();

        Assert.Null(first.Connection());
        Assert.Null(first.Connection());
    }

    [Fact]
    public void Connection_OnlyTheShippedFile_GivesItsRedis()
    {
        Ship(Shipped);

        Assert.Equal("10.0.0.5", Create().Connection()?.Redis.Ip);
    }

    [Fact]
    public void Connection_BothFiles_GivesTheRedisOfTheUser()
    {
        Ship(Shipped);
        WriteUserFile("{ \"Redis\": { \"Ip\": \"10.0.0.6\" } }");

        Assert.Equal("10.0.0.6", Create().Connection()?.Redis.Ip);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    public void Connection_DamagedFileOfTheUser_NeverGivesTheShippedRedis(string text)
    {
        Ship(Shipped);
        WriteUserFile(text);
        var first = Create();

        Assert.Null(first.Connection());
        Assert.Null(first.Connection());
    }

    [Fact]
    public void Connection_RedisIsNull_GivesTheDefaults()
    {
        WriteUserFile("{ \"Redis\": null }");

        Assert.Equal("127.0.0.1", Create().Connection()?.ToSyncOptions().Ip);
    }

    // A new field of RedisSettings needs a value here, so nobody forgets its move.
    [Fact]
    public void Connection_AFileWithEachField_MovesAllOfThem()
    {
        var old = new RedisSettings
        {
            Ip = "10.0.0.5",
            Port = 6400,
            Database = 2,
            UseCredentialManager = true,
            CredentialName = "MyRedis",
            User = "studio-user",
            Password = "secret",
            KeyPrefix = "cmix:show",
            PeerName = "Desk",
            ExtensionData = new Dictionary<string, JsonElement> { ["Later"] = JsonSerializer.SerializeToElement("kept") }
        };
        WriteUserFile(JsonSettingsFile.Serialize(new StudioSettings { Redis = old }));

        var moved = Create().Connection()!.Redis;

        foreach (var property in typeof(RedisSettings).GetProperties())
            Assert.NotEqual(property.GetValue(new RedisSettings()), property.GetValue(old));
        Assert.Equal(JsonSettingsFile.Serialize(old), JsonSettingsFile.Serialize(moved));
    }

    [Fact]
    public void Preferences_NoOldFile_GivesNull()
    {
        var first = Create();

        Assert.Null(first.Preferences());
        Assert.Null(first.Preferences());
    }

    [Fact]
    public void Preferences_OnlyTheShippedFile_GivesItsInterface()
    {
        Ship(Shipped);

        Assert.Equal("tr", Create().Preferences()?.Interface.Language);
    }

    [Fact]
    public void Preferences_BothFiles_GivesThePreferencesOfTheUser()
    {
        Ship(Shipped);
        WriteUserFile("{ \"Interface\": { \"Language\": \"zh-Hans\" }, \"AutoSave\": { \"Minutes\": 7 } }");

        var moved = Create().Preferences()!;

        Assert.Equal("zh-Hans", moved.Interface.Language);
        Assert.Equal(7, moved.AutoSave.Minutes);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    public void Preferences_DamagedFileOfTheUser_NeverGivesTheShippedPreferences(string text)
    {
        Ship(Shipped);
        WriteUserFile(text);
        var first = Create();

        Assert.Null(first.Preferences());
        Assert.Null(first.Preferences());
    }

    [Fact]
    public void Preferences_TheSectionsAreNull_GivesTheDefaults()
    {
        WriteUserFile("{ \"Interface\": null, \"AutoSave\": null }");

        Assert.Equal(JsonSettingsFile.Serialize(new PreferencesSettings()), JsonSettingsFile.Serialize(Create().Preferences()));
    }

    [Fact]
    public void Preferences_CalledTwice_GivesAnObjectOfItsOwnToEachCall()
    {
        WriteUserFile("{ \"AutoSave\": { \"Minutes\": 7 } }");
        var first = Create();
        first.Preferences()!.AutoSave.Minutes = 8;

        Assert.Equal(7, first.Preferences()?.AutoSave.Minutes);
    }

    // A new property of a section needs a value here, so nobody forgets its move.
    [Fact]
    public void Preferences_AFileWithEachProperty_MovesAllOfThem()
    {
        var look = new InterfaceSettings
        {
            ShowKeyHints = false,
            ShowStartPage = false,
            LogRenderList = true,
            Language = "tr",
            ExtensionData = UnknownKey()
        };
        var autoSave = new AutoSaveSettings
        {
            IsEnabled = false,
            Minutes = 7,
            Folder = "D:/Copies",
            ExtensionData = UnknownKey()
        };
        WriteUserFile("{ \"Interface\": " + JsonSettingsFile.Serialize(look) + ", \"AutoSave\": " + JsonSettingsFile.Serialize(autoSave) + " }");

        var moved = Create().Preferences()!;

        AssertEachPropertyMoved(look, moved.Interface);
        AssertEachPropertyMoved(autoSave, moved.AutoSave);
    }

    [Fact]
    public void Preferences_AFileWithAreasRecentAddsAndEngineCount_LeavesThemInTheOldFile()
    {
        WriteUserFile("{ \"Later\": 1, \"Interface\": { \"EngineListCount\": 12, \"Areas\": { \"Choice\": \"Tree\" }, " +
                      "\"RecentAdds\": [\"entry.add-text-entity\"], \"ShowKeyHints\": false } }");

        var moved = Create().Preferences()!;

        Assert.False(moved.Interface.ShowKeyHints);
        Assert.Null(moved.Interface.ExtensionData);
        Assert.Null(moved.ExtensionData);
        var text = JsonSettingsFile.Serialize(moved);
        Assert.DoesNotContain("Areas", text);
        Assert.DoesNotContain("RecentAdds", text);
        Assert.DoesNotContain("EngineListCount", text);
    }

    private static Dictionary<string, JsonElement> UnknownKey() => new() { ["Later"] = JsonSerializer.SerializeToElement("kept") };

    private static void AssertEachPropertyMoved<T>(T old, T moved) where T : new()
    {
        foreach (var property in typeof(T).GetProperties())
        {
            Assert.NotEqual(property.GetValue(new T()), property.GetValue(old));
            Assert.Equal(JsonSettingsFile.Serialize(property.GetValue(old)), JsonSettingsFile.Serialize(property.GetValue(moved)));
        }
    }

    [AvaloniaFact]
    public void Attach_AnOldFileOfTheUser_MovesItsRedisOnlyAtTheFirstStart()
    {
        Ship(Shipped);
        WriteUserFile("{ \"Redis\": { \"Ip\": \"10.0.0.6\" } }");
        Assert.Equal("10.0.0.6", IpOfAStart());
        Assert.Equal("10.0.0.6", SavedConnectionIp());

        WriteUserFile("{ \"Redis\": { \"Ip\": \"10.0.0.7\" } }");

        Assert.Equal("10.0.0.6", IpOfAStart());
        Assert.Equal("10.0.0.6", SavedConnectionIp());
    }

    [AvaloniaFact]
    public void Attach_OnlyTheShippedFile_MovesItsRedisOnlyAtTheFirstStart()
    {
        Ship(Shipped);
        Assert.Equal("10.0.0.5", IpOfAStart());
        Assert.Equal("10.0.0.5", SavedConnectionIp());

        Ship("{ \"Redis\": { \"Ip\": \"10.0.0.7\" } }");

        Assert.Equal("10.0.0.5", IpOfAStart());
        Assert.Equal("10.0.0.5", SavedConnectionIp());
    }

    private void WriteUserFile(string text) => temp.File(Path.Combine("user", StudioSettings.FileName), text);

    private string SavedConnectionIp() =>
        new SettingsFile<ConnectionSettings>(Path.Combine(temp.PathOf("user"), ConnectionSettings.FileName)).Load().Redis.Ip;

    private string IpOfAStart()
    {
        using var provider = CreateProvider();
        var ip = provider.GetRequiredService<SettingsFile<ConnectionSettings>>().Current.Redis.Ip;
        var save = provider.GetRequiredService<SettingsSave>();
        save.Attach();
        save.Detach();
        return ip;
    }

    private ServiceProvider CreateProvider() =>
        new ServiceCollection().AddCMiXCore()
            .AddCMiXStudio(temp.PathOf("user"), temp.PathOf("program"), temp.PathOf("temp"))
            .BuildServiceProvider();

    [AvaloniaFact]
    public void Attach_ShippedFileAndNoFileOfTheUser_WritesItsSettingsIntoTheUserFolder()
    {
        Ship(Shipped);
        using var provider = CreateProvider();
        var file = provider.GetRequiredService<SettingsFile<StudioSettings>>();
        var save = provider.GetRequiredService<SettingsSave>();
        Assert.Equal("10.0.0.5", file.Current.Redis.Ip);

        save.Attach();
        save.Detach();

        var saved = new SettingsFile<StudioSettings>(Path.Combine(temp.PathOf("user"), StudioSettings.FileName)).Load();
        Assert.Equal("10.0.0.5", saved.Redis.Ip);
        Assert.Equal("tr", saved.Interface.Language);
    }
}
