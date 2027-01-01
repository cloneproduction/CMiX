// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using Avalonia.Headless.XUnit;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.DependencyInjection;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Areas.Tree;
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
        Assert.Equal("tr", SavedPreferences().Interface.Language);
    }

    private string PreferencesPath => Path.Combine(temp.PathOf("user"), PreferencesSettings.FileName);

    private PreferencesSettings SavedPreferences() => new SettingsFile<PreferencesSettings>(PreferencesPath).Load();

    private StudioSettings SavedStudioSettings() =>
        new SettingsFile<StudioSettings>(Path.Combine(temp.PathOf("user"), StudioSettings.FileName)).Load();

    private const string OldFile = "{ \"Interface\": { \"Language\": \"tr\", \"ShowKeyHints\": false, \"ShowStartPage\": false, " +
        "\"LogRenderList\": true, \"EngineListCount\": 12, \"RecentAdds\": [\"entry.add-text-entity\"], \"Areas\": { \"Choice\": \"Assets\" } }, " +
        "\"AutoSave\": { \"IsEnabled\": false, \"Minutes\": 7, \"Folder\": \"D:/Copies\" } }";

    // Starts the states and the save, checks each value of OldFile before and after the save.
    private void AssertAStartHasTheValuesOfTheOldFile()
    {
        using var provider = CreateProvider();
        AssertTheValuesOfTheOldFile(provider);
        var save = provider.GetRequiredService<SettingsSave>();

        save.Attach();
        save.Detach();

        AssertTheValuesOfTheOldFile(provider);
    }

    private static void AssertTheValuesOfTheOldFile(ServiceProvider provider)
    {
        var look = provider.GetRequiredService<InterfaceState>();
        Assert.Same(LanguageChoice.Turkish, look.Language);
        Assert.False(look.ShowKeyHints);
        Assert.False(look.ShowStartPage);
        Assert.True(look.LogRenderList);
        Assert.Equal(12, look.EngineListCount);
        Assert.Equal("Assets", Assert.IsType<AreaLeaf>(look.Areas.Root).Key);
        var autoSave = provider.GetRequiredService<AutoSaveState>();
        Assert.False(autoSave.IsEnabled);
        Assert.Equal(7, autoSave.Minutes);
        Assert.Equal("D:/Copies", autoSave.Folder);
        Assert.Equal(["entry.add-text-entity"], provider.GetRequiredService<SettingsFile<StudioSettings>>().Current.Interface.RecentAdds!);
    }

    [AvaloniaFact]
    public void Attach_AnOldFileWithEachSetting_KeepsAllOfThemAtTheFirstAndTheSecondStart()
    {
        WriteUserFile(OldFile);

        AssertAStartHasTheValuesOfTheOldFile();
        var text = File.ReadAllText(PreferencesPath);
        AssertAStartHasTheValuesOfTheOldFile();

        Assert.Equal(text, File.ReadAllText(PreferencesPath));
        Assert.Contains("\"Language\": \"tr\"", text);
        Assert.Contains("\"Minutes\": 7", text);
        Assert.DoesNotContain("Areas", text);
        Assert.DoesNotContain("RecentAdds", text);
        Assert.DoesNotContain("EngineListCount", text);
        Assert.Equal(OldFile, File.ReadAllText(Path.Combine(temp.PathOf("user"), StudioSettings.FileName)));
    }

    [AvaloniaFact]
    public void Attach_AnOldFileThatChangedAfterTheFirstStart_KeepsThePreferences()
    {
        WriteUserFile(OldFile);
        AssertAStartHasTheValuesOfTheOldFile();

        WriteUserFile(OldFile.Replace("\"tr\"", "\"zh-Hans\"").Replace("\"Minutes\": 7", "\"Minutes\": 9"));

        AssertAStartHasTheValuesOfTheOldFile();
        AssertAStartHasTheValuesOfTheOldFile();
    }

    [AvaloniaFact]
    public void SaveAll_AChangeOfEachKindAfterTheFirstStart_KeepsTheOldPreferencesInTheOldFile()
    {
        WriteUserFile(OldFile);
        using var provider = CreateProvider();
        var look = provider.GetRequiredService<InterfaceState>();
        var autoSave = provider.GetRequiredService<AutoSaveState>();

        look.Language = LanguageChoice.Chinese;
        autoSave.Minutes = 9;
        look.EngineListCount = 15;
        provider.GetRequiredService<SettingsSave>().SaveAll();

        Assert.Equal("zh-Hans", SavedPreferences().Interface.Language);
        Assert.Equal(9, SavedPreferences().AutoSave.Minutes);
        var old = SavedStudioSettings();
        Assert.Equal(15, old.Interface.EngineListCount);
        Assert.Equal("tr", old.Interface.Language);
        Assert.Equal(7, old.AutoSave.Minutes);
    }

    [AvaloniaFact]
    public void Attach_DamagedPreferences_GivesTheDefaultsAndAWarningAndKeepsACopyAndTheAreas()
    {
        const string damaged = "{ not json";
        WriteUserFile(OldFile);
        temp.File(Path.Combine("user", PreferencesSettings.FileName), damaged);
        var copyPath = PreferencesPath + SettingsFile<PreferencesSettings>.UnreadSuffix;
        using var provider = CreateProvider();
        var look = provider.GetRequiredService<InterfaceState>();
        var autoSave = provider.GetRequiredService<AutoSaveState>();
        var save = provider.GetRequiredService<SettingsSave>();

        save.Attach();
        save.Detach();

        Assert.Same(LanguageChoice.English, look.Language);
        Assert.True(look.ShowKeyHints);
        Assert.Equal(new AutoSaveSettings().Minutes, autoSave.Minutes);
        Assert.Equal("Assets", Assert.IsType<AreaLeaf>(look.Areas.Root).Key);
        Assert.StartsWith("preferences.json cannot be read.", Assert.Single(provider.GetRequiredService<Log>().All).Text);
        Assert.Equal(damaged, File.ReadAllText(PreferencesPath));
        Assert.False(File.Exists(copyPath));

        foreach (var minutes in new[] { 8, 9 })
        {
            autoSave.Minutes = minutes;
            save.SaveAll();

            Assert.Equal(minutes, SavedPreferences().AutoSave.Minutes);
            Assert.Equal(damaged, File.ReadAllText(copyPath));
        }

        Assert.Equal("Assets", SavedStudioSettings().Interface.Areas?.Choice);
    }
}
