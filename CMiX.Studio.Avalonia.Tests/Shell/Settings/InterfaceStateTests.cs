// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Areas.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

// The preferences in preferences.json, the areas and the engine count in state.json.
// A change of one key keeps the other parts of its file.
public class InterfaceStateTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("interfacestate");
    private readonly SettingsFile<PreferencesSettings> preferences;
    private readonly SettingsFile<StateSettings> file;

    public InterfaceStateTests()
    {
        preferences = new SettingsFile<PreferencesSettings>(temp.PathOf(PreferencesSettings.FileName));
        file = new SettingsFile<StateSettings>(temp.PathOf(StateSettings.FileName));
    }

    public void Dispose() => temp.Dispose();

    [Fact]
    public void EngineListCount_Changed_KeepsTheAreasAndTheLastAddedTypes()
    {
        temp.File(StateSettings.FileName,
            "{ \"EngineListCount\": 3, \"Areas\": { \"Choice\": \"Assets\" }, \"RecentAdds\": [\"a\", \"b\"] }");
        var state = new InterfaceState(preferences, file);
        state.Load();

        state.EngineListCount = 12;
        file.SaveCurrent();

        var saved = file.Load();
        Assert.Equal(12, saved.EngineListCount);
        Assert.Equal("Assets", saved.Areas?.Choice);
        Assert.Equal(["a", "b"], saved.RecentAdds);
    }

    [Fact]
    public void ShowKeyHints_Changed_KeepsTheUnknownKeysOfTheInterfaceAndTheRoot()
    {
        var path = temp.File(PreferencesSettings.FileName,
            "{ \"Future\": { \"A\": 1 }, \"Interface\": { \"ShowKeyHints\": true, \"Zoom\": 2.5 } }");
        var state = new InterfaceState(preferences, file);
        state.Load();

        state.ShowKeyHints = false;
        preferences.SaveCurrent();

        var text = File.ReadAllText(path);
        Assert.Contains("\"Future\"", text);
        Assert.Contains("\"Zoom\": 2.5", text);
    }

    [Fact]
    public void Key_Changed_KeepsTheUnknownKeys()
    {
        var path = temp.File(StateSettings.FileName, "{ \"Future\": { \"A\": 1 }, \"Zoom\": 2.5 }");
        var state = new InterfaceState(preferences, file);
        state.Load();

        state.Areas.Leaves()[0].Key = "Assets";
        file.SaveCurrent();

        var text = File.ReadAllText(path);
        Assert.Contains("\"Future\"", text);
        Assert.Contains("\"Zoom\": 2.5", text);
        Assert.Contains("\"Assets\"", text);
    }

    [Fact]
    public void ShowKeyHints_ChangedWithNoInterfacePart_WritesTheInterfacePart()
    {
        var path = temp.File(PreferencesSettings.FileName, "{ \"AutoSave\": { \"Minutes\": 7 }, \"Interface\": null }");
        var state = new InterfaceState(preferences, file);
        state.Load();

        state.ShowKeyHints = false;
        preferences.SaveCurrent();

        Assert.False(preferences.Load().Interface.ShowKeyHints);
        Assert.Contains("\"ShowKeyHints\": false", File.ReadAllText(path));
    }

    [Fact]
    public void Properties_Changed_RaiseChangedOfTheirFile()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();
        var preferencesRaised = 0;
        var fileRaised = 0;
        preferences.Changed += (_, _) => preferencesRaised++;
        file.Changed += (_, _) => fileRaised++;

        state.ShowKeyHints = false;
        Assert.Equal(1, preferencesRaised);
        state.LogRenderList = true;
        Assert.Equal(2, preferencesRaised);
        state.Language = LanguageChoice.Chinese;
        Assert.Equal(3, preferencesRaised);
        state.ShowStartPage = false;
        Assert.Equal(4, preferencesRaised);
        Assert.Equal(0, fileRaised);

        state.EngineListCount = 12;
        Assert.Equal(1, fileRaised);
        ((AreaSplit)state.Areas.Root).Ratio = 0.7;
        Assert.Equal(2, fileRaised);
        Assert.Equal(4, preferencesRaised);
    }

    [Fact]
    public void Load_FilesWithOtherValuesThanTheDefaults_KeepsTheFilesAsTheyAre()
    {
        const string preferencesText = "{ \"Interface\": { \"ShowKeyHints\": false, \"LogRenderList\": true, \"Language\": \"tr\" } }";
        const string fileText = "{ \"EngineListCount\": 12, \"Areas\": { \"Choice\": \"Assets\" } }";
        temp.File(PreferencesSettings.FileName, preferencesText);
        temp.File(StateSettings.FileName, fileText);
        var state = new InterfaceState(preferences, file);

        state.Load();
        SaveBoth();
        state.Load();
        SaveBoth();

        Assert.False(state.ShowKeyHints);
        Assert.Equal(12, state.EngineListCount);
        Assert.Equal(preferencesText, File.ReadAllText(preferences.FilePath));
        Assert.Equal(fileText, File.ReadAllText(file.FilePath));
    }

    // Each save tries both files, as SettingsSave does.
    private void SaveBoth()
    {
        preferences.SaveCurrent();
        file.SaveCurrent();
    }

    [Fact]
    public void Language_ChangedTwice_WritesOnlyThePreferences()
    {
        const string fileText = "{ \"EngineListCount\": 12 }";
        temp.File(StateSettings.FileName, fileText);
        var state = new InterfaceState(preferences, file);
        state.Load();

        foreach (var language in new[] { LanguageChoice.Chinese, LanguageChoice.English })
        {
            state.Language = language;
            SaveBoth();

            Assert.Equal(language.Code, new SettingsFile<PreferencesSettings>(preferences.FilePath).Load().Interface.Language);
            Assert.Equal(fileText, File.ReadAllText(file.FilePath));
        }
    }

    [Fact]
    public void Ratio_ChangedTwice_WritesOnlyTheState()
    {
        const string preferencesText = "{ \"Interface\": { \"Language\": \"tr\" } }";
        temp.File(PreferencesSettings.FileName, preferencesText);
        var state = new InterfaceState(preferences, file);
        state.Load();

        foreach (var ratio in new[] { 0.3, 0.7 })
        {
            ((AreaSplit)state.Areas.Root).Ratio = ratio;
            SaveBoth();

            Assert.Equal(ratio, new SettingsFile<StateSettings>(file.FilePath).Load().Areas!.Ratio);
            Assert.Equal(preferencesText, File.ReadAllText(preferences.FilePath));
        }
    }

    [Fact]
    public void Defaults_InterfaceStateAndTheSettings_AreTheSame()
    {
        var state = new InterfaceState();
        var settings = new InterfaceSettings();
        var stateSettings = new StateSettings();

        Assert.Equal(settings.ShowKeyHints, state.ShowKeyHints);
        Assert.Equal(settings.ShowStartPage, state.ShowStartPage);
        Assert.Equal(settings.LogRenderList, state.LogRenderList);
        Assert.Equal(stateSettings.EngineListCount, state.EngineListCount);
        Assert.Null(stateSettings.Areas);
    }

    [Fact]
    public void EngineListCount_Change_IsSaved()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();

        state.EngineListCount = 12;
        file.SaveCurrent();

        var loaded = new InterfaceState(preferences, file);
        loaded.Load();
        Assert.Equal(12, loaded.EngineListCount);
    }

    [Fact]
    public void Load_AFileWithNoEngineListCount_GivesTen()
    {
        var state = LoadFrom("{ \"RecentAdds\": [\"a\"] }");

        Assert.Equal(10, state.EngineListCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Load_AnEngineListCountBelowOne_GivesTen(int count)
    {
        var state = LoadFrom("{ \"EngineListCount\": " + count + " }");

        Assert.Equal(10, state.EngineListCount);
    }

    [Fact]
    public void Load_AFileWithNoShowStartPage_GivesTrue()
    {
        var state = LoadPreferencesFrom("{ \"Interface\": { \"ShowKeyHints\": false } }");

        Assert.True(state.ShowStartPage);
    }

    [Fact]
    public void ShowStartPage_Change_IsSaved()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();

        state.ShowStartPage = false;
        preferences.SaveCurrent();

        var loaded = new InterfaceState(new SettingsFile<PreferencesSettings>(preferences.FilePath), file);
        loaded.Load();
        Assert.False(loaded.ShowStartPage);
    }

    [Fact]
    public void LogRenderList_Default_IsOff()
    {
        var state = LoadPreferencesFrom("{ }");

        Assert.False(state.LogRenderList);
    }

    [Fact]
    public void LogRenderList_Change_IsSaved()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();

        state.LogRenderList = true;
        preferences.SaveCurrent();

        var loaded = new InterfaceState(preferences, file);
        loaded.Load();
        Assert.True(loaded.LogRenderList);
    }

    private InterfaceState LoadFrom(string json)
    {
        temp.File(StateSettings.FileName, json);
        var state = new InterfaceState(preferences, file);
        state.Load();
        return state;
    }

    private InterfaceState LoadPreferencesFrom(string json)
    {
        temp.File(PreferencesSettings.FileName, json);
        var state = new InterfaceState(preferences, file);
        state.Load();
        return state;
    }

    private static void AssertLeaf(string key, AreaNode node) => Assert.Equal(key, Assert.IsType<AreaLeaf>(node).Key);

    // The split of the two side panels, under the Tempo area of the default tree.
    private static AreaSplit SidePanelsOf(InterfaceState state) => Assert.IsType<AreaSplit>(((AreaSplit)state.Areas.Root).Second);

    [Fact]
    public void Load_AFileWithUnknownKeysAndNoAreas_GivesTheDefaultTree()
    {
        var state = LoadFrom("{ \"LeftPanel\": \"Assets\", \"RightPanel\": \"Settings\", \"LeftColumnShare\": 0.3 }");

        var split = SidePanelsOf(state);
        Assert.Equal(0.5, split.Ratio);
        AssertLeaf("Tree", split.First);
        AssertLeaf("Inspector", split.Second);
    }

    [Fact]
    public void Load_AFileWithNothing_GivesTheTempoOnTopAndTheTreeAndTheInspectorBelow()
    {
        var state = LoadFrom("{ }");

        var root = Assert.IsType<AreaSplit>(state.Areas.Root);
        Assert.Equal(SplitDirection.Vertical, root.Direction);
        AssertLeaf("Tempo", root.First);
        var split = SidePanelsOf(state);
        Assert.Equal(SplitDirection.Horizontal, split.Direction);
        Assert.Equal(0.5, split.Ratio);
        AssertLeaf("Tree", split.First);
        AssertLeaf("Inspector", split.Second);
    }

    [Fact]
    public void Load_AFileWithAreas_GivesThatTree()
    {
        var state = LoadFrom("{ \"Areas\": { \"Direction\": \"Horizontal\", \"Ratio\": 0.25, " +
            "\"First\": { \"Choice\": \"Tree\" }, \"Second\": { \"Direction\": \"Vertical\", \"Ratio\": 0.6, " +
            "\"First\": { \"Choice\": \"Inspector\" }, \"Second\": { \"Choice\": \"Assets\" } } } }");

        var split = Assert.IsType<AreaSplit>(state.Areas.Root);
        Assert.Equal(0.25, split.Ratio);
        AssertLeaf("Tree", split.First);
        var nested = Assert.IsType<AreaSplit>(split.Second);
        Assert.Equal(SplitDirection.Vertical, nested.Direction);
        Assert.Equal(0.6, nested.Ratio);
        AssertLeaf("Inspector", nested.First);
        AssertLeaf("Assets", nested.Second);
    }

    [Fact]
    public void Load_ASavedSettingsKey_GivesThePanelChoiceSettings()
    {
        var state = LoadFrom("{ \"Areas\": { \"Choice\": \"Settings\" } }");

        var choice = PanelChoice.OfAreaKey(Assert.IsType<AreaLeaf>(state.Areas.Root).Key);
        Assert.Same(PanelChoice.Settings, choice);
        Assert.Equal("Project", choice.Name);
    }

    [Fact]
    public void Load_AnInvalidNode_GivesTheFallbackLeaf()
    {
        var state = LoadFrom("{ \"Areas\": { \"Direction\": \"Diagonal\", \"Ratio\": 0.5, " +
            "\"First\": { \"Choice\": \"Assets\" }, \"Second\": { \"Choice\": \"Inspector\" } } }");

        AssertLeaf("Tree", state.Areas.Root);
    }

    [Fact]
    public void SplitArea_ThroughTheTree_WritesTheNewShape()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();
        var right = (AreaLeaf)SidePanelsOf(state).Second;

        state.Areas.SplitArea(right, SplitDirection.Vertical);
        file.SaveCurrent();

        var loaded = new InterfaceState(preferences, file);
        loaded.Load();
        var nested = Assert.IsType<AreaSplit>(SidePanelsOf(loaded).Second);
        Assert.Equal(SplitDirection.Vertical, nested.Direction);
        AssertLeaf("Inspector", nested.First);
        AssertLeaf("Inspector", nested.Second);
    }

    [Fact]
    public void SplitArea_OfTheRoot_WritesTheNewShape()
    {
        file.Save(new StateSettings { Areas = new AreaSettings { Choice = "Tabs" } });
        var state = new InterfaceState(preferences, file);
        state.Load();

        state.Areas.SplitArea((AreaLeaf)state.Areas.Root, SplitDirection.Horizontal);

        var areas = file.Current.Areas!;
        Assert.Equal("Horizontal", areas.Direction);
        Assert.Equal("Tabs", areas.First!.Choice);
        Assert.Equal("Tabs", areas.Second!.Choice);
    }

    [Fact]
    public void Key_Changed_WritesTheTree()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();
        var split = SidePanelsOf(state);
        state.Areas.SplitArea((AreaLeaf)split.First, SplitDirection.Vertical);
        var nested = (AreaSplit)split.First;

        ((AreaLeaf)nested.Second).Key = "Assets";

        Assert.Equal("Assets", file.Current.Areas!.Second!.First!.Second!.Choice);
    }

    [Fact]
    public void Source_Changed_WritesTheTree()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();

        ((AreaLeaf)SidePanelsOf(state).First).Source = "Output 1";

        Assert.Equal("Output 1", file.Current.Areas!.Second!.First!.Source);
    }

    [Fact]
    public void PanelSettings_Changed_WritesTheTree()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();

        ((AreaLeaf)SidePanelsOf(state).First).PanelSettings = "{}";

        Assert.Equal("{}", file.Current.Areas!.Second!.First!.PanelSettings);
    }

    [Fact]
    public void Ratio_Changed_WritesTheTree()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();

        ((AreaSplit)state.Areas.Root).Ratio = 0.7;

        Assert.Equal(0.7, file.Current.Areas!.Ratio);
    }

    [Fact]
    public void Ratio_ChangedBeforeLoad_WritesNothingAndAfterLoadWritesTheTree()
    {
        var state = new InterfaceState(preferences, file);

        ((AreaSplit)state.Areas.Root).Ratio = 0.7;

        Assert.Null(file.Current.Areas);

        state.Load();
        ((AreaSplit)state.Areas.Root).Ratio = 0.7;

        Assert.Equal(0.7, file.Current.Areas!.Ratio);
    }

    [Fact]
    public void MaximizeArea_ALeaf_DoesNotWrite()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();

        state.Areas.MaximizeArea((AreaLeaf)((AreaSplit)state.Areas.Root).First);

        Assert.Null(file.Current.Areas);
    }

    [Fact]
    public void Key_OfALeafThatLeftTheTree_DoesNotWrite()
    {
        var state = new InterfaceState(preferences, file);
        state.Load();
        var split = SidePanelsOf(state);
        var right = (AreaLeaf)split.Second;
        state.Areas.JoinArea(split, AreaSide.First);
        file.Current.Areas = null;

        right.Key = "Assets";

        Assert.Null(file.Current.Areas);
    }

    private InterfaceState LoadLanguage(string interfaceJson) => LoadPreferencesFrom($"{{ \"Interface\": {interfaceJson} }}");

    [Fact]
    public void Load_ChineseCode_GivesChinese()
    {
        var state = LoadLanguage("{ \"Language\": \"zh-Hans\" }");

        Assert.Same(LanguageChoice.Chinese, state.Language);
        Assert.Same(LanguageChoice.All, state.Languages);
    }

    [Fact]
    public void Load_NoLanguageKey_GivesEnglishAndWritesNoKey()
    {
        var state = LoadLanguage("{ }");

        Assert.Same(LanguageChoice.English, state.Language);
        Assert.Null(preferences.Current.Interface.Language);

        state.ShowKeyHints = !state.ShowKeyHints;
        preferences.SaveCurrent();

        Assert.DoesNotContain("Language", File.ReadAllText(preferences.FilePath));
    }

    [Fact]
    public void Language_Changed_WritesTheCode()
    {
        var state = LoadLanguage("{ }");

        state.Language = LanguageChoice.Chinese;
        preferences.SaveCurrent();
        Assert.Equal("zh-Hans", new SettingsFile<PreferencesSettings>(preferences.FilePath).Load().Interface.Language);

        state.Language = LanguageChoice.English;
        preferences.SaveCurrent();
        Assert.Equal("en", new SettingsFile<PreferencesSettings>(preferences.FilePath).Load().Interface.Language);
    }

    [Fact]
    public void Load_UnknownCode_GivesEnglishAndKeepsTheCodeUntilAPick()
    {
        var state = LoadLanguage("{ \"Language\": \"xx\" }");

        Assert.Same(LanguageChoice.English, state.Language);
        Assert.Equal("xx", preferences.Current.Interface.Language);

        state.Language = LanguageChoice.Chinese;
        Assert.Equal("zh-Hans", preferences.Current.Interface.Language);

        state.Language = LanguageChoice.English;
        Assert.Equal("en", preferences.Current.Interface.Language);
    }

    [Fact]
    public void Load_UnknownCodeAfterChinese_GivesEnglishAndKeepsTheCode()
    {
        var state = LoadLanguage("{ \"Language\": \"zh-Hans\" }");
        File.WriteAllText(preferences.FilePath, "{ \"Interface\": { \"Language\": \"xx\" } }");
        var changes = new List<string?>();
        state.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        preferences.Load();
        state.Load();

        Assert.Same(LanguageChoice.English, state.Language);
        Assert.Contains(nameof(InterfaceState.Language), changes);
        Assert.Equal("xx", preferences.Current.Interface.Language);
    }
}
