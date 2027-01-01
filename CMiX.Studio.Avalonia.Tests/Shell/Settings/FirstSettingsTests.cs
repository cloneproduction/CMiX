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
    public void Preferences_AFileWithAreasRecentAddsAndEngineCount_LeavesThemOut()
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

    [Fact]
    public void State_NoOldFile_GivesNull()
    {
        var first = Create();

        Assert.Null(first.State());
        Assert.Null(first.State());
    }

    [Fact]
    public void State_OnlyTheShippedFile_GivesItsState()
    {
        Ship("{ \"Interface\": { \"EngineListCount\": 12 } }");

        Assert.Equal(12, Create().State()?.EngineListCount);
    }

    [Fact]
    public void State_BothFiles_GivesTheStateOfTheUser()
    {
        Ship("{ \"Interface\": { \"EngineListCount\": 12, \"RecentAdds\": [\"shipped\"] } }");
        WriteUserFile("{ \"Interface\": { \"EngineListCount\": 13 } }");

        var moved = Create().State()!;

        Assert.Equal(13, moved.EngineListCount);
        Assert.Null(moved.RecentAdds);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    public void State_DamagedFileOfTheUser_NeverGivesTheShippedState(string text)
    {
        Ship(Shipped);
        WriteUserFile(text);
        var first = Create();

        Assert.Null(first.State());
        Assert.Null(first.State());
    }

    [Theory]
    [InlineData("{ }")]
    [InlineData("{ \"Interface\": null }")]
    public void State_NoValuesInTheOldFile_GivesTheDefaults(string text)
    {
        WriteUserFile(text);

        Assert.Equal(JsonSettingsFile.Serialize(new StateSettings()), JsonSettingsFile.Serialize(Create().State()));
    }

    [Fact]
    public void State_CalledTwice_GivesAnObjectOfItsOwnToEachCall()
    {
        WriteUserFile("{ \"Interface\": { \"RecentAdds\": [\"a\"] } }");
        var first = Create();
        first.State()!.RecentAdds!.Add("b");

        Assert.Equal(["a"], first.State()?.RecentAdds);
    }

    // A new property of the old section needs a value here. The unknown keys go only into the preferences.
    [Fact]
    public void State_EachPropertyOfTheOldInterface_HasOneNewPlace()
    {
        var old = new StudioInterfaceSettings
        {
            ShowKeyHints = false,
            ShowStartPage = false,
            LogRenderList = true,
            EngineListCount = 12,
            Language = "tr",
            Areas = new AreaSettings { Choice = "Assets" },
            RecentAdds = ["entry.add-text-entity"],
            ExtensionData = UnknownKey()
        };
        WriteUserFile(JsonSettingsFile.Serialize(new StudioSettings { Interface = old }));
        var preferences = Create().Preferences()!.Interface;
        var state = Create().State()!;

        foreach (var property in typeof(StudioInterfaceSettings).GetProperties())
        {
            var oldValue = property.GetValue(old);
            Assert.NotEqual(property.GetValue(new StudioInterfaceSettings()), oldValue);

            var inPreferences = typeof(InterfaceSettings).GetProperty(property.Name);
            var inState = typeof(StateSettings).GetProperty(property.Name);
            if (property.Name == nameof(StudioInterfaceSettings.ExtensionData))
                inState = null;

            Assert.True(inPreferences is null != inState is null, $"{property.Name} does not have one new place.");
            var newValue = inPreferences is null ? inState!.GetValue(state) : inPreferences.GetValue(preferences);
            Assert.Equal(JsonSettingsFile.Serialize(oldValue), JsonSettingsFile.Serialize(newValue));
        }

        Assert.Null(state.ExtensionData);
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

    private string OldPath => Path.Combine(temp.PathOf("user"), StudioSettings.FileName);

    private string StatePath => Path.Combine(temp.PathOf("user"), StateSettings.FileName);

    private StateSettings SavedState() => new SettingsFile<StateSettings>(StatePath).Load();

    private string PreferencesPath => Path.Combine(temp.PathOf("user"), PreferencesSettings.FileName);

    private PreferencesSettings SavedPreferences() => new SettingsFile<PreferencesSettings>(PreferencesPath).Load();

    private const string OldFile = "{ \"Redis\": { \"Ip\": \"10.0.0.6\" }, \"Interface\": { \"Language\": \"tr\", \"ShowKeyHints\": false, \"ShowStartPage\": false, " +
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
        Assert.Equal("10.0.0.6", provider.GetRequiredService<SettingsFile<ConnectionSettings>>().Current.Redis.Ip);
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
        Assert.Equal(["entry.add-text-entity"], provider.GetRequiredService<SettingsFile<StateSettings>>().Current.RecentAdds!);
    }

    private static readonly DateTime OldWriteTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private void AssertTheFilesHaveTheValuesOfTheOldFile()
    {
        Assert.Equal("10.0.0.6", SavedConnectionIp());
        var preferences = SavedPreferences();
        Assert.Equal("tr", preferences.Interface.Language);
        Assert.False(preferences.Interface.ShowKeyHints);
        Assert.False(preferences.Interface.ShowStartPage);
        Assert.True(preferences.Interface.LogRenderList);
        Assert.False(preferences.AutoSave.IsEnabled);
        Assert.Equal(7, preferences.AutoSave.Minutes);
        Assert.Equal("D:/Copies", preferences.AutoSave.Folder);
        AssertTheStateFileHasTheValuesOfTheOldFile();
    }

    private void AssertTheStateFileHasTheValuesOfTheOldFile()
    {
        var state = SavedState();
        Assert.Equal(12, state.EngineListCount);
        Assert.Equal("Assets", state.Areas?.Choice);
        Assert.Equal(["entry.add-text-entity"], state.RecentAdds);
    }

    // The name, the text and the write time of each file of the user folder, without the file at this path.
    private List<string> OtherFilesThan(string leftOut) =>
        Directory.GetFiles(temp.PathOf("user")).Order().Where(path => path != leftOut)
            .Select(path => $"{path} {File.GetLastWriteTimeUtc(path):O} {File.ReadAllText(path)}")
            .ToList();

    [AvaloniaFact]
    public void Attach_AnOldFileOfTheUserWithEachSetting_MovesAllOfThemAndKeepsTheOldFile()
    {
        WriteUserFile(OldFile);
        File.SetLastWriteTimeUtc(OldPath, OldWriteTime);

        for (var start = 1; start <= 2; start++)
        {
            AssertAStartHasTheValuesOfTheOldFile();

            AssertTheFilesHaveTheValuesOfTheOldFile();
            Assert.Equal(OldFile, File.ReadAllText(OldPath));
            Assert.Equal(OldWriteTime, File.GetLastWriteTimeUtc(OldPath));
        }
    }

    [AvaloniaFact]
    public void Attach_OnlyAShippedFileWithEachSetting_MovesAllOfThemAndMakesNoOldFile()
    {
        Ship(OldFile);

        for (var start = 1; start <= 2; start++)
        {
            AssertAStartHasTheValuesOfTheOldFile();

            AssertTheFilesHaveTheValuesOfTheOldFile();
            Assert.False(File.Exists(OldPath));
        }
    }

    [AvaloniaFact]
    public void Attach_AnOldFileThatChangedAfterTheFirstStart_KeepsTheValues()
    {
        WriteUserFile(OldFile);
        AssertAStartHasTheValuesOfTheOldFile();

        WriteUserFile(OldFile.Replace("\"tr\"", "\"zh-Hans\"").Replace("\"Minutes\": 7", "\"Minutes\": 9")
            .Replace("\"Assets\"", "\"Tabs\"").Replace("\"EngineListCount\": 12", "\"EngineListCount\": 13"));

        AssertAStartHasTheValuesOfTheOldFile();
        AssertAStartHasTheValuesOfTheOldFile();
    }

    // A PC that ran a build from before state.json: the old file holds the newest areas.
    [AvaloniaFact]
    public void Attach_TheStateIsMissingAndThePreferencesExist_WritesTheStateOfTheOldFileAndKeepsThePreferences()
    {
        WriteUserFile(OldFile);
        temp.File(Path.Combine("user", ConnectionSettings.FileName), "{ \"Redis\": { \"Ip\": \"10.0.0.8\" } }");
        temp.File(Path.Combine("user", PreferencesSettings.FileName),
            "{ \"Interface\": { \"Language\": \"zh-Hans\", \"ShowKeyHints\": true }, \"AutoSave\": { \"Minutes\": 9 } }");
        var before = OtherFilesThan(StatePath);

        for (var start = 1; start <= 2; start++)
        {
            using var provider = CreateProvider();
            var look = provider.GetRequiredService<InterfaceState>();
            var save = provider.GetRequiredService<SettingsSave>();

            save.Attach();
            save.Detach();

            Assert.Equal("Assets", Assert.IsType<AreaLeaf>(look.Areas.Root).Key);
            Assert.Equal(12, look.EngineListCount);
            Assert.Equal(["entry.add-text-entity"], provider.GetRequiredService<SettingsFile<StateSettings>>().Current.RecentAdds!);
            Assert.Same(LanguageChoice.Chinese, look.Language);
            Assert.True(look.ShowKeyHints);
            Assert.Equal(9, provider.GetRequiredService<AutoSaveState>().Minutes);
            AssertTheStateFileHasTheValuesOfTheOldFile();
            Assert.Equal(before, OtherFilesThan(StatePath));
        }
    }

    [AvaloniaFact]
    public void SaveAll_AnAreaAndALastAddedTypeChangedTwice_WritesOnlyTheState()
    {
        WriteUserFile(OldFile);
        using var provider = CreateProvider();
        var look = provider.GetRequiredService<InterfaceState>();
        var recentAdds = provider.GetRequiredService<RecentAddsState>();
        var save = provider.GetRequiredService<SettingsSave>();
        save.SaveAll();
        var before = OtherFilesThan(StatePath);

        foreach (var key in new[] { "Tabs", "Inspector" })
        {
            ((AreaLeaf)look.Areas.Root).Key = key;
            save.SaveAll();
            Assert.Equal(key, SavedState().Areas?.Choice);

            recentAdds.Remember(key);
            save.SaveAll();
            Assert.Equal(key, SavedState().RecentAdds![0]);
            Assert.Equal(key, SavedState().Areas?.Choice);
            Assert.Equal(before, OtherFilesThan(StatePath));
        }

        Assert.Equal(["Inspector", "Tabs", "entry.add-text-entity"], SavedState().RecentAdds);
    }

    [AvaloniaFact]
    public void Attach_DamagedState_GivesTheDefaultAreasAndAWarningAndKeepsACopyAndTheOtherFiles()
    {
        const string damaged = "{ not json";
        WriteUserFile(OldFile);
        temp.File(Path.Combine("user", StateSettings.FileName), damaged);
        var copyPath = StatePath + SettingsFile<StateSettings>.UnreadSuffix;
        using var provider = CreateProvider();
        var look = provider.GetRequiredService<InterfaceState>();
        var save = provider.GetRequiredService<SettingsSave>();

        save.Attach();
        save.Detach();

        Assert.Equal(["Tempo", "Tree", "Inspector"], look.Areas.Leaves().Select(leaf => leaf.Key));
        Assert.Equal(10, look.EngineListCount);
        Assert.StartsWith("state.json cannot be read.", Assert.Single(provider.GetRequiredService<Log>().All).Text);
        Assert.Equal(damaged, File.ReadAllText(StatePath));
        Assert.False(File.Exists(copyPath));

        foreach (var count in new[] { 8, 9 })
        {
            look.EngineListCount = count;
            save.SaveAll();

            Assert.Equal(count, SavedState().EngineListCount);
            Assert.Equal(damaged, File.ReadAllText(copyPath));
        }

        Assert.Same(LanguageChoice.Turkish, look.Language);
        Assert.Equal("tr", SavedPreferences().Interface.Language);
        Assert.Equal(7, SavedPreferences().AutoSave.Minutes);
        Assert.Equal("10.0.0.6", SavedConnectionIp());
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

        Assert.Equal("Assets", SavedState().Areas?.Choice);
    }
}
