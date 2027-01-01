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

    [AvaloniaFact]
    public void Attach_TheStateIsMissingAndThePreferencesExist_GivesTheDefaultAreasAndKeepsTheOtherFiles()
    {
        WriteUserFile(OldFile);
        WriteNewFile(ConnectionSettings.FileName, NewConnection);
        WriteNewFile(PreferencesSettings.FileName, NewPreferences);
        var before = UserFiles();

        for (var start = 1; start <= 2; start++)
        {
            Assert.Equal(DefaultValues with { Ip = "10.0.0.8", Language = LanguageChoice.Chinese, Minutes = 9 }, Start());
            Assert.Equal(before, UserFiles());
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
        WriteNewFile(ConnectionSettings.FileName, "{ \"Redis\": { \"Ip\": \"10.0.0.6\" } }");
        WriteNewFile(PreferencesSettings.FileName, "{ \"Interface\": { \"Language\": \"tr\" }, \"AutoSave\": { \"Minutes\": 7 } }");
        WriteNewFile(StateSettings.FileName, damaged);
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
        WriteNewFile(StateSettings.FileName, "{ \"Areas\": { \"Choice\": \"Assets\" } }");
        WriteNewFile(PreferencesSettings.FileName, damaged);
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

    private const string OtherOldFile = "{ \"Redis\": { \"Ip\": \"10.0.0.7\" }, \"Interface\": { \"Language\": \"zh-Hans\", \"EngineListCount\": 14, " +
        "\"Areas\": { \"Choice\": \"Inspector\" } }, \"AutoSave\": { \"Minutes\": 11 } }";

    private const string NewConnection = "{ \"Redis\": { \"Ip\": \"10.0.0.8\" } }";

    private const string NewPreferences = "{ \"Interface\": { \"Language\": \"zh-Hans\" }, \"AutoSave\": { \"Minutes\": 9 } }";

    private const string NewState = "{ \"EngineListCount\": 13, \"Areas\": { \"Choice\": \"Tabs\" } }";

    private const string PackageConnection = "{ \"Redis\": { \"Ip\": \"10.0.0.9\" } }";

    private const string Damaged = "{ not json";

    // One value or more of each of the three files.
    private sealed record Values(string Ip, LanguageChoice Language, int Minutes, string Areas, int Engines);

    private static Values DefaultValues => new("", LanguageChoice.English, 2, "Tempo Tree Inspector", 10);

    private static Values OldValues => new("10.0.0.6", LanguageChoice.Turkish, 7, "Assets", 12);

    private static Values OtherOldValues => new("10.0.0.7", LanguageChoice.Chinese, 11, "Inspector", 14);

    private string ConnectionPath => Path.Combine(temp.PathOf("user"), ConnectionSettings.FileName);

    private void WriteNewFile(string name, string text) => temp.File(Path.Combine("user", name), text);

    private void ShipConnection(string text) => temp.File(Path.Combine("program", ConnectionSettings.FileName), text);

    private static FileStream Lock(string path) => File.Open(path, FileMode.OpenOrCreate, FileAccess.Read, FileShare.None);

    // A lock on the temporary file stands for a disk that refuses the write.
    private static FileStream RefuseWrites(string path) => Lock(path + ".tmp");

    private List<string> UserFiles()
    {
        if (!Directory.Exists(temp.PathOf("user")))
            return [];

        return OtherFilesThan("");
    }

    // One start of the Studio with a provider of its own, and its first save.
    private Values Start()
    {
        using var provider = CreateProvider();
        var before = ValuesOf(provider);
        var save = provider.GetRequiredService<SettingsSave>();

        save.Attach();
        save.Detach();

        Assert.Equal(before, ValuesOf(provider));
        return before;
    }

    private static Values ValuesOf(ServiceProvider provider)
    {
        var look = provider.GetRequiredService<InterfaceState>();
        return new Values(provider.GetRequiredService<SettingsFile<ConnectionSettings>>().Current.Redis.Ip,
                          look.Language,
                          provider.GetRequiredService<AutoSaveState>().Minutes,
                          string.Join(' ', look.Areas.Leaves().Select(leaf => leaf.Key)),
                          look.EngineListCount);
    }

    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Attach_AnOldFileInEachFolder_MovesItOneTimeAndTheUserWins(bool isInUserFolder, bool isInProgramFolder)
    {
        if (isInProgramFolder)
            Ship(isInUserFolder ? OtherOldFile : OldFile);
        if (isInUserFolder)
            WriteUserFile(OldFile);

        Assert.Equal(OldValues, Start());
        AssertTheFilesHaveTheValuesOfTheOldFile();

        if (isInProgramFolder)
            Ship(OtherOldFile);
        if (isInUserFolder)
            WriteUserFile(OtherOldFile);
        var before = UserFiles();

        for (var start = 2; start <= 3; start++)
        {
            Assert.Equal(OldValues, Start());
            Assert.Equal(before, UserFiles());
        }
    }

    [AvaloniaFact]
    public void Attach_TheThreeFilesAndAnOldFileWithOtherValues_TakesNothingFromItAndWritesNothing()
    {
        WriteUserFile(OldFile);
        ShipConnection(PackageConnection);
        WriteNewFile(ConnectionSettings.FileName, NewConnection);
        WriteNewFile(PreferencesSettings.FileName, NewPreferences);
        WriteNewFile(StateSettings.FileName, NewState);
        foreach (var path in Directory.GetFiles(temp.PathOf("user")))
            File.SetLastWriteTimeUtc(path, OldWriteTime);
        var before = UserFiles();
        Assert.Equal(4, before.Count);

        for (var start = 1; start <= 3; start++)
        {
            Assert.Equal(new Values("10.0.0.8", LanguageChoice.Chinese, 9, "Tabs", 13), Start());
            Assert.Equal(before, UserFiles());
        }
    }

    [AvaloniaFact]
    public void Attach_OnlyTheConnectionExists_MovesThePreferencesAndTheStateAndKeepsTheConnection()
    {
        WriteUserFile(OldFile);
        WriteNewFile(ConnectionSettings.FileName, NewConnection);
        File.SetLastWriteTimeUtc(ConnectionPath, OldWriteTime);

        for (var start = 1; start <= 2; start++)
        {
            Assert.Equal(OldValues with { Ip = "10.0.0.8" }, Start());
            Assert.Equal("tr", SavedPreferences().Interface.Language);
            Assert.Equal(7, SavedPreferences().AutoSave.Minutes);
            AssertTheStateFileHasTheValuesOfTheOldFile();
            Assert.Equal(NewConnection, File.ReadAllText(ConnectionPath));
            Assert.Equal(OldWriteTime, File.GetLastWriteTimeUtc(ConnectionPath));
        }
    }

    [AvaloniaFact]
    public void SaveAll_TheWritesOfTheMoveFailed_KeepsTheOldValuesAndWritesThemLater()
    {
        WriteUserFile(OldFile);
        using var provider = CreateProvider();
        var save = provider.GetRequiredService<SettingsSave>();

        using (RefuseWrites(PreferencesPath))
        using (RefuseWrites(StatePath))
        {
            save.Attach();
            save.Detach();
            save.SaveAll();

            Assert.Equal(OldValues, ValuesOf(provider));
            Assert.False(File.Exists(PreferencesPath));
            Assert.False(File.Exists(StatePath));
        }

        save.SaveAll();

        Assert.Equal(OldValues, ValuesOf(provider));
        AssertTheFilesHaveTheValuesOfTheOldFile();
        Assert.Equal(OldValues, Start());
    }

    [AvaloniaFact]
    public void Attach_TheWritesOfTheMoveFailedAtTheLastStart_ReadsTheOldFileAgain()
    {
        WriteUserFile(OldFile);

        for (var start = 1; start <= 2; start++)
        {
            using (RefuseWrites(PreferencesPath))
            using (RefuseWrites(StatePath))
                Assert.Equal(OldValues, Start());

            Assert.False(File.Exists(PreferencesPath));
            Assert.False(File.Exists(StatePath));
        }

        WriteUserFile(OtherOldFile);

        Assert.Equal(OtherOldValues with { Ip = "10.0.0.6" }, Start());
        Assert.Equal(11, SavedPreferences().AutoSave.Minutes);
        Assert.Equal("Inspector", SavedState().Areas?.Choice);
    }

    [AvaloniaFact]
    public void Attach_TheMoveStoppedAfterTheConnection_MovesTheOtherTwo()
    {
        WriteUserFile(OldFile);
        Start();
        File.Delete(PreferencesPath);
        File.Delete(StatePath);

        for (var start = 2; start <= 3; start++)
        {
            Assert.Equal(OldValues, Start());
            AssertTheFilesHaveTheValuesOfTheOldFile();
        }
    }

    [AvaloniaFact]
    public void Attach_TheMoveStoppedAfterThePreferences_GivesTheDefaultAreasAndKeepsTheOldFile()
    {
        WriteUserFile(OldFile);
        File.SetLastWriteTimeUtc(OldPath, OldWriteTime);
        using (RefuseWrites(StatePath))
            Assert.Equal(OldValues, Start());

        for (var start = 2; start <= 3; start++)
        {
            Assert.Equal(OldValues with { Areas = DefaultValues.Areas, Engines = DefaultValues.Engines }, Start());
            Assert.Equal(OldFile, File.ReadAllText(OldPath));
            Assert.Equal(OldWriteTime, File.GetLastWriteTimeUtc(OldPath));
        }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Attach_ADamagedOldFileOfTheUser_GivesTheDefaultsAndMovesItAfterTheRepair(bool hasPackageConnection)
    {
        Ship(OtherOldFile);
        WriteUserFile(Damaged);
        if (hasPackageConnection)
            ShipConnection(PackageConnection);

        for (var start = 1; start <= 2; start++)
        {
            Assert.Equal(DefaultValues with { Ip = hasPackageConnection ? "10.0.0.9" : "" }, Start());
            Assert.Equal(hasPackageConnection, File.Exists(ConnectionPath));
            Assert.False(File.Exists(PreferencesPath));
            Assert.False(File.Exists(StatePath));
            Assert.Equal(Damaged, File.ReadAllText(OldPath));
        }

        WriteUserFile(OldFile);

        for (var start = 3; start <= 4; start++)
        {
            Assert.Equal(OldValues with { Ip = hasPackageConnection ? "10.0.0.9" : "10.0.0.6" }, Start());
            Assert.Equal("tr", SavedPreferences().Interface.Language);
            AssertTheStateFileHasTheValuesOfTheOldFile();
        }
    }

    [AvaloniaFact]
    public void Attach_TheOldFileIsRepairedAfterAPreferenceIsSaved_MovesNothing()
    {
        WriteUserFile(Damaged);
        using (var provider = CreateProvider())
        {
            var save = provider.GetRequiredService<SettingsSave>();
            save.Attach();
            save.Detach();
            provider.GetRequiredService<AutoSaveState>().Minutes = 9;
            save.SaveAll();
        }

        WriteUserFile(OldFile);
        var before = UserFiles();

        for (var start = 2; start <= 3; start++)
        {
            Assert.Equal(DefaultValues with { Minutes = 9 }, Start());
            Assert.Equal(before, UserFiles());
        }
    }

    [AvaloniaFact]
    public void Attach_TheStateIsRemovedAfterTheMove_GivesTheDefaultAreasAndKeepsTheRest()
    {
        WriteUserFile(OldFile);
        Start();
        File.Delete(StatePath);
        var before = UserFiles();

        for (var start = 2; start <= 3; start++)
        {
            Assert.Equal(OldValues with { Areas = DefaultValues.Areas, Engines = DefaultValues.Engines }, Start());
            Assert.Equal(before, UserFiles());
        }
    }

    [AvaloniaFact]
    public void Attach_ThePreferencesAreRemovedAfterTheMove_GivesTheDefaultsAndKeepsTheRest()
    {
        WriteUserFile(OldFile);
        Start();
        File.Delete(PreferencesPath);
        var before = UserFiles();

        for (var start = 2; start <= 3; start++)
        {
            Assert.Equal(OldValues with { Language = DefaultValues.Language, Minutes = DefaultValues.Minutes }, Start());
            Assert.Equal(before, UserFiles());
        }
    }

    [AvaloniaFact]
    public void Attach_NoFileAtAll_GivesTheDefaultsAndWritesNoFile()
    {
        for (var start = 1; start <= 2; start++)
        {
            Assert.Equal(DefaultValues, Start());
            Assert.Empty(UserFiles());
        }
    }

    [AvaloniaFact]
    public void Attach_OnlyTheConnectionOfThePackage_WritesItIntoTheUserFolderOneTime()
    {
        ShipConnection(PackageConnection);
        Assert.Equal(DefaultValues with { Ip = "10.0.0.9" }, Start());
        Assert.Equal("10.0.0.9", SavedConnectionIp());
        var before = UserFiles();
        Assert.Single(before);

        ShipConnection(NewConnection);

        for (var start = 2; start <= 3; start++)
        {
            Assert.Equal(DefaultValues with { Ip = "10.0.0.9" }, Start());
            Assert.Equal(before, UserFiles());
        }
    }

    [AvaloniaFact]
    public void Attach_AnOldFileAndTheConnectionOfThePackageInTheProgramFolder_MovesTheOldFile()
    {
        Ship(OldFile);
        ShipConnection(PackageConnection);

        for (var start = 1; start <= 2; start++)
        {
            Assert.Equal(OldValues, Start());
            AssertTheFilesHaveTheValuesOfTheOldFile();
        }
    }

    // Case 17 of the three files: another program writes them after the load.
    [AvaloniaFact]
    public void SaveAll_TheFilesAppearAfterTheLoad_KeepsThemAndCopiesEachOneBeforeAChange()
    {
        WriteUserFile(OldFile);
        using var provider = CreateProvider();
        Assert.Equal(OldValues, ValuesOf(provider));
        WriteNewFile(ConnectionSettings.FileName, NewConnection);
        WriteNewFile(PreferencesSettings.FileName, NewPreferences);
        WriteNewFile(StateSettings.FileName, NewState);
        var before = UserFiles();
        var save = provider.GetRequiredService<SettingsSave>();

        save.Attach();
        save.Detach();
        save.SaveAll();
        Assert.Equal(before, UserFiles());

        foreach (var number in new[] { 20, 21 })
        {
            provider.GetRequiredService<SettingsFile<ConnectionSettings>>().Change(settings => settings.Redis.Port = number);
            provider.GetRequiredService<AutoSaveState>().Minutes = number;
            provider.GetRequiredService<InterfaceState>().EngineListCount = number;
            save.SaveAll();

            Assert.Equal("10.0.0.6", SavedConnectionIp());
            Assert.Equal(number, SavedPreferences().AutoSave.Minutes);
            Assert.Equal(number, SavedState().EngineListCount);
            Assert.Equal(NewConnection, File.ReadAllText(ConnectionPath + SettingsFile<ConnectionSettings>.UnreadSuffix));
            Assert.Equal(NewPreferences, File.ReadAllText(PreferencesPath + SettingsFile<PreferencesSettings>.UnreadSuffix));
            Assert.Equal(NewState, File.ReadAllText(StatePath + SettingsFile<StateSettings>.UnreadSuffix));
        }
    }

    [Fact]
    public void State_ThePreferencesAreWrittenAfterTheFirstCall_GivesTheOldAreas()
    {
        WriteUserFile(OldFile);
        var first = Create();
        Assert.Equal("tr", first.Preferences()?.Interface.Language);

        WriteNewFile(PreferencesSettings.FileName, NewPreferences);

        for (var call = 1; call <= 2; call++)
        {
            Assert.Equal("Assets", first.State()?.Areas?.Choice);
            Assert.Equal("10.0.0.6", first.Connection()?.Redis.Ip);
            Assert.Equal("tr", first.Preferences()?.Interface.Language);
        }
    }

    [Fact]
    public void State_TheOldFileAppearsAfterTheFirstCall_StaysNull()
    {
        var first = Create();
        Assert.Null(first.Preferences());

        WriteUserFile(OldFile);

        for (var call = 1; call <= 2; call++)
        {
            Assert.Null(first.State());
            Assert.Null(first.Connection());
            Assert.Null(first.Preferences());
        }
    }

    [Fact]
    public void Connection_LockedOldFileOfTheUser_GivesTheConnectionOfThePackage()
    {
        Ship(OtherOldFile);
        ShipConnection(PackageConnection);
        WriteUserFile(OldFile);
        var first = Create();

        using (Lock(OldPath))
            Assert.Equal("10.0.0.9", first.Connection()?.Redis.Ip);

        Assert.Equal("10.0.0.9", first.Connection()?.Redis.Ip);
        Assert.Null(first.Preferences());
        Assert.Null(first.State());
    }

    [Fact]
    public void Connection_TheConnectionOfThePackageIsDamaged_GivesNull()
    {
        ShipConnection(Damaged);
        var first = Create();

        Assert.Null(first.Connection());
        Assert.Null(first.Connection());
    }

    [Theory]
    [InlineData(PreferencesSettings.FileName)]
    [InlineData(StateSettings.FileName)]
    public void Connection_ANewFileThatCannotBeRead_CountsAsMoved(string name)
    {
        WriteUserFile(OldFile);
        ShipConnection(PackageConnection);
        WriteNewFile(name, Damaged);

        AssertNoMove();
        using (Lock(Path.Combine(temp.PathOf("user"), name)))
            AssertNoMove();
    }

    private void AssertNoMove()
    {
        var first = Create();
        Assert.Equal("10.0.0.9", first.Connection()?.Redis.Ip);
        Assert.Null(first.Preferences());
        Assert.Null(first.State());
    }

    [Fact]
    public void Connection_TheConnectionOfThePackageCalledTwice_SharesNothing()
    {
        ShipConnection(PackageConnection);
        var first = Create();

        Assert.NotSame(first.Connection()!.Redis, first.Connection()!.Redis);
    }

    [Fact]
    public void State_EachMethodCalledTwice_SharesNothing()
    {
        WriteUserFile("{ \"Redis\": { \"Later\": 1 }, \"AutoSave\": { \"Later\": 1 }, " +
                      "\"Interface\": { \"Later\": 1, \"RecentAdds\": [\"a\"], \"Areas\": { \"Choice\": \"Assets\" } } }");
        var first = Create();

        AssertNothingShared(first.Connection()!.Redis, first.Connection()!.Redis);
        AssertNothingShared(first.Preferences()!.Interface, first.Preferences()!.Interface);
        AssertNothingShared(first.Preferences()!.AutoSave, first.Preferences()!.AutoSave);
        AssertNothingShared(first.State()!, first.State()!);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    public void IsOldFileUnread_ADamagedOldFileOfTheUser_IsTrue(string text)
    {
        Ship(OtherOldFile);
        WriteUserFile(text);

        AssertIsOldFileUnread(true, Create());
    }

    [Fact]
    public void IsOldFileUnread_OnlyADamagedShippedFile_IsTrue()
    {
        Ship(Damaged);

        AssertIsOldFileUnread(true, Create());
    }

    [Fact]
    public void IsOldFileUnread_AGoodOldFileOfTheUser_IsFalse()
    {
        Ship(Damaged);
        WriteUserFile(OldFile);

        AssertIsOldFileUnread(false, Create());
    }

    [Fact]
    public void IsOldFileUnread_NoOldFile_StaysFalseWhenADamagedOneAppears()
    {
        var first = Create();
        AssertIsOldFileUnread(false, first);

        WriteUserFile(Damaged);

        AssertIsOldFileUnread(false, first);
    }

    [Theory]
    [InlineData(PreferencesSettings.FileName)]
    [InlineData(StateSettings.FileName)]
    public void IsOldFileUnread_ADamagedOldFileAfterTheMove_IsFalse(string name)
    {
        WriteUserFile(Damaged);
        WriteNewFile(name, "{ }");

        AssertIsOldFileUnread(false, Create());
    }

    [Fact]
    public void IsOldFileUnread_ALockedOldFile_StaysTrueAfterTheLock()
    {
        WriteUserFile(OldFile);
        var first = Create();

        using (Lock(OldPath))
            AssertIsOldFileUnread(true, first);

        AssertIsOldFileUnread(true, first);
        Assert.Null(first.Preferences());
    }

    [Theory]
    [InlineData("Connection Preferences State")]
    [InlineData("Connection State Preferences")]
    [InlineData("Preferences Connection State")]
    [InlineData("Preferences State Connection")]
    [InlineData("State Connection Preferences")]
    [InlineData("State Preferences Connection")]
    public void IsOldFileUnread_EachOrderOfTheCalls_GivesTheAnswerOfTheFirstCall(string order)
    {
        WriteUserFile(Damaged);
        var first = Create();

        foreach (var name in order.Split(' '))
        {
            Assert.Null(Call(first, name));
            WriteUserFile(OldFile);
            WriteNewFile(PreferencesSettings.FileName, NewPreferences);
            AssertIsOldFileUnread(true, first);
        }
    }

    private static object? Call(FirstSettings first, string name) => name switch
    {
        "Connection" => first.Connection(),
        "Preferences" => first.Preferences(),
        "State" => first.State(),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null)
    };

    private static void AssertIsOldFileUnread(bool expected, FirstSettings first)
    {
        Assert.Equal(expected, first.IsOldFileUnread);
        Assert.Equal(expected, first.IsOldFileUnread);
    }

    // The way back that the warning names, also when connection.json comes from the package (case 18).
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Attach_TheOldFileIsRepairedAndTheThreeFilesAreRemoved_MovesAllTheValues(bool hasPackageConnection)
    {
        WriteUserFile(Damaged);
        if (hasPackageConnection)
            ShipConnection(PackageConnection);
        SaveAChangeOfEachFile();

        WriteUserFile(OldFile);
        foreach (var path in new[] { ConnectionPath, PreferencesPath, StatePath })
        {
            Assert.True(File.Exists(path));
            File.Delete(path);
        }

        for (var start = 2; start <= 3; start++)
        {
            Assert.Equal(OldValues, Start());
            AssertTheFilesHaveTheValuesOfTheOldFile();
        }
    }

    private void SaveAChangeOfEachFile()
    {
        using var provider = CreateProvider();
        provider.GetRequiredService<SettingsFile<ConnectionSettings>>().Change(settings => settings.Redis.Port = 6400);
        provider.GetRequiredService<AutoSaveState>().Minutes = 9;
        provider.GetRequiredService<InterfaceState>().EngineListCount = 13;
        provider.GetRequiredService<SettingsSave>().SaveAll();
    }

    // A text cannot change, so two objects can share it.
    private static void AssertNothingShared<T>(T one, T two) where T : class
    {
        Assert.NotSame(one, two);
        foreach (var property in typeof(T).GetProperties().Where(property => !property.PropertyType.IsValueType && property.PropertyType != typeof(string)))
        {
            var value = property.GetValue(one);
            if (value is not null)
                Assert.NotSame(value, property.GetValue(two));
        }
    }
}
