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

// The interface settings in studio-settings.json: a change of one key keeps the other parts of the file.
public class InterfaceStateTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("interfacestate");

    public void Dispose() => temp.Dispose();

    [Fact]
    public void ShowKeyHints_Changed_KeepsEveryKeyOfTheRedisPart()
    {
        var path = temp.File(StudioSettings.FileName,
            "{ \"Redis\": { \"Ip\": \"10.0.0.7\", \"Port\": 6391, \"Database\": 3, \"User\": \"u\", \"Password\": \"p\", " +
            "\"KeyPrefix\": \"cmix:test\", \"PeerName\": \"Desk\", \"UseCredentialManager\": true, \"CredentialName\": \"cred\" }, " +
            "\"Interface\": { \"ShowKeyHints\": true } }");
        var file = new SettingsFile<StudioSettings>(path);
        var state = new InterfaceState(file);
        state.Load();

        state.ShowKeyHints = false;
        file.SaveCurrent();

        var saved = file.Load();
        Assert.False(saved.Interface.ShowKeyHints);
        Assert.Equal("10.0.0.7", saved.Redis.Ip);
        Assert.Equal(6391, saved.Redis.Port);
        Assert.Equal(3, saved.Redis.Database);
        Assert.Equal("u", saved.Redis.User);
        Assert.Equal("p", saved.Redis.Password);
        Assert.Equal("cmix:test", saved.Redis.KeyPrefix);
        Assert.Equal("Desk", saved.Redis.PeerName);
        Assert.True(saved.Redis.UseCredentialManager);
        Assert.Equal("cred", saved.Redis.CredentialName);
    }

    [Fact]
    public void ShowKeyHints_Changed_KeepsTheUnknownKeysOfTheInterfaceAndTheRoot()
    {
        var path = temp.File(StudioSettings.FileName,
            "{ \"Future\": { \"A\": 1 }, \"Interface\": { \"ShowKeyHints\": true, \"Zoom\": 2.5 } }");
        var file = new SettingsFile<StudioSettings>(path);
        var state = new InterfaceState(file);
        state.Load();

        state.ShowKeyHints = false;
        file.SaveCurrent();

        var text = File.ReadAllText(path);
        Assert.Contains("\"Future\"", text);
        Assert.Contains("\"Zoom\": 2.5", text);
    }

    [Fact]
    public void Key_Changed_KeepsTheUnknownKeysOfTheInterfaceAndTheRoot()
    {
        var path = temp.File(StudioSettings.FileName,
            "{ \"Future\": { \"A\": 1 }, \"Interface\": { \"Zoom\": 2.5 } }");
        var file = new SettingsFile<StudioSettings>(path);
        var state = new InterfaceState(file);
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
        var path = temp.File(StudioSettings.FileName, "{ \"Redis\": { \"Ip\": \"10.0.0.7\" }, \"Interface\": null }");
        var file = new SettingsFile<StudioSettings>(path);
        var state = new InterfaceState(file);
        state.Load();

        state.ShowKeyHints = false;
        file.SaveCurrent();

        Assert.False(file.Load().Interface.ShowKeyHints);
        Assert.Contains("\"ShowKeyHints\": false", File.ReadAllText(path));
    }

    [Fact]
    public void Properties_Changed_RaiseChangedOfTheFile()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();
        var raised = 0;
        file.Changed += (_, _) => raised++;

        state.ShowKeyHints = false;
        Assert.Equal(1, raised);
        state.LogRenderList = true;
        Assert.Equal(2, raised);
        state.EngineListCount = 12;
        Assert.Equal(3, raised);
        state.Language = LanguageChoice.Chinese;
        Assert.Equal(4, raised);
        ((AreaSplit)state.Areas.Root).Ratio = 0.7;
        Assert.Equal(5, raised);
        state.ShowStartPage = false;
        Assert.Equal(6, raised);
    }

    [Fact]
    public void Load_AFileWithOtherValuesThanTheDefaults_KeepsTheFileAsItIs()
    {
        const string text = "{ \"Interface\": { \"ShowKeyHints\": false, \"LogRenderList\": true, \"EngineListCount\": 12, " +
            "\"Language\": \"tr\", \"Areas\": { \"Choice\": \"Assets\" } } }";
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, text));
        var state = new InterfaceState(file);

        state.Load();
        file.SaveCurrent();
        state.Load();
        file.SaveCurrent();

        Assert.False(state.ShowKeyHints);
        Assert.Equal(text, File.ReadAllText(file.FilePath));
    }

    [Fact]
    public void Defaults_InterfaceStateAndInterfaceSettings_AreTheSame()
    {
        var state = new InterfaceState();
        var settings = new StudioInterfaceSettings();

        Assert.Equal(settings.ShowKeyHints, state.ShowKeyHints);
        Assert.Equal(settings.ShowStartPage, state.ShowStartPage);
        Assert.Equal(settings.LogRenderList, state.LogRenderList);
        Assert.Equal(settings.EngineListCount, state.EngineListCount);
    }

    [Fact]
    public void EngineListCount_Change_IsSaved()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();

        state.EngineListCount = 12;
        file.SaveCurrent();

        var loaded = new InterfaceState(file);
        loaded.Load();
        Assert.Equal(12, loaded.EngineListCount);
    }

    [Fact]
    public void Load_AFileWithNoEngineListCount_GivesTen()
    {
        var state = LoadFrom("{ \"Interface\": { \"ShowKeyHints\": true } }");

        Assert.Equal(10, state.EngineListCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Load_AnEngineListCountBelowOne_GivesTen(int count)
    {
        var state = LoadFrom("{ \"Interface\": { \"EngineListCount\": " + count + " } }");

        Assert.Equal(10, state.EngineListCount);
    }

    [Fact]
    public void Load_AFileWithNoShowStartPage_GivesTrue()
    {
        var state = LoadFrom("{ \"Interface\": { \"ShowKeyHints\": false } }");

        Assert.True(state.ShowStartPage);
    }

    [Fact]
    public void ShowStartPage_Change_IsSaved()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();

        state.ShowStartPage = false;
        file.SaveCurrent();

        var loaded = new InterfaceState(new SettingsFile<StudioSettings>(file.FilePath));
        loaded.Load();
        Assert.False(loaded.ShowStartPage);
    }

    [Fact]
    public void LogRenderList_Default_IsOff()
    {
        var state = LoadFrom("{ }");

        Assert.False(state.LogRenderList);
    }

    [Fact]
    public void LogRenderList_Change_IsSaved()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();

        state.LogRenderList = true;
        file.SaveCurrent();

        var loaded = new InterfaceState(file);
        loaded.Load();
        Assert.True(loaded.LogRenderList);
    }

    private InterfaceState LoadFrom(string json)
    {
        var path = temp.File(StudioSettings.FileName, json);
        var state = new InterfaceState(new SettingsFile<StudioSettings>(path));
        state.Load();
        return state;
    }

    private static void AssertLeaf(string key, AreaNode node) => Assert.Equal(key, Assert.IsType<AreaLeaf>(node).Key);

    // The split of the two side panels, under the Tempo area of the default tree.
    private static AreaSplit SidePanelsOf(InterfaceState state) => Assert.IsType<AreaSplit>(((AreaSplit)state.Areas.Root).Second);

    [Fact]
    public void Load_AFileWithTheOldSidePanelKeysAndNoAreas_GivesTheDefaultTree()
    {
        var state = LoadFrom("{ \"Interface\": { \"LeftPanel\": \"Assets\", \"RightPanel\": \"Settings\", \"LeftColumnShare\": 0.3 } }");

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
        var state = LoadFrom("{ \"Interface\": { \"Areas\": { \"Direction\": \"Horizontal\", \"Ratio\": 0.25, " +
            "\"First\": { \"Choice\": \"Tree\" }, \"Second\": { \"Direction\": \"Vertical\", \"Ratio\": 0.6, " +
            "\"First\": { \"Choice\": \"Inspector\" }, \"Second\": { \"Choice\": \"Assets\" } } } } }");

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
        var state = LoadFrom("{ \"Interface\": { \"Areas\": { \"Choice\": \"Settings\" } } }");

        var choice = PanelChoice.OfAreaKey(Assert.IsType<AreaLeaf>(state.Areas.Root).Key);
        Assert.Same(PanelChoice.Settings, choice);
        Assert.Equal("Project", choice.Name);
    }

    [Fact]
    public void Load_AnInvalidNode_GivesTheFallbackLeaf()
    {
        var state = LoadFrom("{ \"Interface\": { \"Areas\": { \"Direction\": \"Diagonal\", \"Ratio\": 0.5, " +
            "\"First\": { \"Choice\": \"Assets\" }, \"Second\": { \"Choice\": \"Inspector\" } } } }");

        AssertLeaf("Tree", state.Areas.Root);
    }

    [Fact]
    public void SplitArea_ThroughTheTree_WritesTheNewShape()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();
        var right = (AreaLeaf)SidePanelsOf(state).Second;

        state.Areas.SplitArea(right, SplitDirection.Vertical);
        file.SaveCurrent();

        var loaded = new InterfaceState(file);
        loaded.Load();
        var nested = Assert.IsType<AreaSplit>(SidePanelsOf(loaded).Second);
        Assert.Equal(SplitDirection.Vertical, nested.Direction);
        AssertLeaf("Inspector", nested.First);
        AssertLeaf("Inspector", nested.Second);
    }

    [Fact]
    public void SplitArea_OfTheRoot_WritesTheNewShape()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        file.Save(new StudioSettings { Interface = new StudioInterfaceSettings { Areas = new AreaSettings { Choice = "Tabs" } } });
        var state = new InterfaceState(file);
        state.Load();

        state.Areas.SplitArea((AreaLeaf)state.Areas.Root, SplitDirection.Horizontal);

        var areas = file.Current.Interface.Areas!;
        Assert.Equal("Horizontal", areas.Direction);
        Assert.Equal("Tabs", areas.First!.Choice);
        Assert.Equal("Tabs", areas.Second!.Choice);
    }

    [Fact]
    public void Key_Changed_WritesTheTree()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();
        var split = SidePanelsOf(state);
        state.Areas.SplitArea((AreaLeaf)split.First, SplitDirection.Vertical);
        var nested = (AreaSplit)split.First;

        ((AreaLeaf)nested.Second).Key = "Assets";

        Assert.Equal("Assets", file.Current.Interface.Areas!.Second!.First!.Second!.Choice);
    }

    [Fact]
    public void Source_Changed_WritesTheTree()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();

        ((AreaLeaf)SidePanelsOf(state).First).Source = "Output 1";

        Assert.Equal("Output 1", file.Current.Interface.Areas!.Second!.First!.Source);
    }

    [Fact]
    public void PanelSettings_Changed_WritesTheTree()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();

        ((AreaLeaf)SidePanelsOf(state).First).PanelSettings = "{}";

        Assert.Equal("{}", file.Current.Interface.Areas!.Second!.First!.PanelSettings);
    }

    [Fact]
    public void Ratio_Changed_WritesTheTree()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();

        ((AreaSplit)state.Areas.Root).Ratio = 0.7;

        Assert.Equal(0.7, file.Current.Interface.Areas!.Ratio);
    }

    [Fact]
    public void Ratio_ChangedBeforeLoad_WritesNothingAndAfterLoadWritesTheTree()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);

        ((AreaSplit)state.Areas.Root).Ratio = 0.7;

        Assert.Null(file.Current.Interface.Areas);

        state.Load();
        ((AreaSplit)state.Areas.Root).Ratio = 0.7;

        Assert.Equal(0.7, file.Current.Interface.Areas!.Ratio);
    }

    [Fact]
    public void MaximizeArea_ALeaf_DoesNotWrite()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();

        state.Areas.MaximizeArea((AreaLeaf)((AreaSplit)state.Areas.Root).First);

        Assert.Null(file.Current.Interface.Areas);
    }

    [Fact]
    public void Key_OfALeafThatLeftTheTree_DoesNotWrite()
    {
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var state = new InterfaceState(file);
        state.Load();
        var split = SidePanelsOf(state);
        var right = (AreaLeaf)split.Second;
        state.Areas.JoinArea(split, AreaSide.First);
        file.Current.Interface.Areas = null;

        right.Key = "Assets";

        Assert.Null(file.Current.Interface.Areas);
    }

    private (InterfaceState State, SettingsFile<StudioSettings> File) LoadLanguage(string interfaceJson)
    {
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, $"{{ \"Interface\": {interfaceJson} }}"));
        var state = new InterfaceState(file);
        state.Load();
        return (state, file);
    }

    [Fact]
    public void Load_ChineseCode_GivesChinese()
    {
        var (state, _) = LoadLanguage("{ \"Language\": \"zh-Hans\" }");

        Assert.Same(LanguageChoice.Chinese, state.Language);
        Assert.Same(LanguageChoice.All, state.Languages);
    }

    [Fact]
    public void Load_NoLanguageKey_GivesEnglishAndWritesNoKey()
    {
        var (state, file) = LoadLanguage("{ }");

        Assert.Same(LanguageChoice.English, state.Language);
        Assert.Null(file.Current.Interface.Language);

        state.ShowKeyHints = !state.ShowKeyHints;
        file.SaveCurrent();

        Assert.DoesNotContain("Language", File.ReadAllText(file.FilePath));
    }

    [Fact]
    public void Language_Changed_WritesTheCode()
    {
        var (state, file) = LoadLanguage("{ }");

        state.Language = LanguageChoice.Chinese;
        file.SaveCurrent();
        Assert.Equal("zh-Hans", new SettingsFile<StudioSettings>(file.FilePath).Load().Interface.Language);

        state.Language = LanguageChoice.English;
        file.SaveCurrent();
        Assert.Equal("en", new SettingsFile<StudioSettings>(file.FilePath).Load().Interface.Language);
    }

    [Fact]
    public void Load_UnknownCode_GivesEnglishAndKeepsTheCodeUntilAPick()
    {
        var (state, file) = LoadLanguage("{ \"Language\": \"xx\" }");

        Assert.Same(LanguageChoice.English, state.Language);
        Assert.Equal("xx", file.Current.Interface.Language);

        state.Language = LanguageChoice.Chinese;
        Assert.Equal("zh-Hans", file.Current.Interface.Language);

        state.Language = LanguageChoice.English;
        Assert.Equal("en", file.Current.Interface.Language);
    }

    [Fact]
    public void Load_UnknownCodeAfterChinese_GivesEnglishAndKeepsTheCode()
    {
        var (state, file) = LoadLanguage("{ \"Language\": \"zh-Hans\" }");
        File.WriteAllText(file.FilePath, "{ \"Interface\": { \"Language\": \"xx\" } }");
        var changes = new List<string?>();
        state.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        file.Load();
        state.Load();

        Assert.Same(LanguageChoice.English, state.Language);
        Assert.Contains(nameof(InterfaceState.Language), changes);
        Assert.Equal("xx", file.Current.Interface.Language);
    }
}
