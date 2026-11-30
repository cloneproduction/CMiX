// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Areas;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The interface settings in studio-settings.json: a change of one key keeps the other parts of the file.
    public class InterfaceStateTests : IDisposable
    {
        private readonly TempFolder temp = new("interfacestate");

        public void Dispose() => temp.Dispose();

        [Fact]
        public void ShowKeyHints_Changed_KeepsEveryKeyOfTheRedisPart()
        {
            var path = temp.File(StudioSettings.FileName,
                "{ \"Redis\": { \"Ip\": \"10.0.0.7\", \"Port\": 6391, \"Database\": 3, \"User\": \"u\", \"Password\": \"p\", " +
                "\"KeyPrefix\": \"cmix:test\", \"PeerName\": \"Desk\", \"UseCredentialManager\": true, \"CredentialName\": \"cred\" }, " +
                "\"Interface\": { \"ShowKeyHints\": true } }");
            var file = new StudioSettingsFile(path);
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
            var file = new StudioSettingsFile(path);
            var state = new InterfaceState(file);
            state.Load();

            state.ShowKeyHints = false;
            file.SaveCurrent();

            var text = File.ReadAllText(path);
            Assert.Contains("\"Future\"", text);
            Assert.Contains("\"Zoom\": 2.5", text);
        }

        [Fact]
        public void LeftPanel_Changed_KeepsTheUnknownKeysOfTheInterfaceAndTheRoot()
        {
            var path = temp.File(StudioSettings.FileName,
                "{ \"Future\": { \"A\": 1 }, \"Interface\": { \"LeftPanel\": \"Tree\", \"Zoom\": 2.5 } }");
            var file = new StudioSettingsFile(path);
            var state = new InterfaceState(file);
            state.Load();

            state.LeftPanel = "Assets";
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
            var file = new StudioSettingsFile(path);
            var state = new InterfaceState(file);
            state.Load();

            state.ShowKeyHints = false;
            file.SaveCurrent();

            Assert.False(file.Load().Interface.ShowKeyHints);
            Assert.Contains("\"ShowKeyHints\": false", File.ReadAllText(path));
        }

        [Fact]
        public void ShowKeyHints_Changed_KeepsTheSavedSidePanels()
        {
            var path = temp.File(StudioSettings.FileName,
                "{ \"Interface\": { \"ShowKeyHints\": true, \"LeftPanel\": \"Assets\", \"RightPanel\": \"Settings\", \"LeftColumnShare\": 0.3 } }");
            var file = new StudioSettingsFile(path);
            var state = new InterfaceState(file);
            state.Load();

            state.ShowKeyHints = false;
            file.SaveCurrent();

            var saved = file.Load().Interface;
            Assert.False(saved.ShowKeyHints);
            Assert.Equal("Assets", saved.LeftPanel);
            Assert.Equal("Settings", saved.RightPanel);
            Assert.Equal(0.3, saved.LeftColumnShare);
        }

        [Fact]
        public void SidePanels_ChangedThenLoaded_RoundTripThroughTheFile()
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            var state = new InterfaceState(file);
            state.Load();

            state.LeftPanel = "Tabs";
            state.RightPanel = "Tree";
            state.LeftColumnShare = 0.62;
            file.SaveCurrent();
            var loaded = new InterfaceState(file);
            loaded.Load();

            Assert.Equal("Tabs", loaded.LeftPanel);
            Assert.Equal("Tree", loaded.RightPanel);
            Assert.Equal(0.62, loaded.LeftColumnShare);
            Assert.True(loaded.ShowKeyHints);
        }

        [Fact]
        public void Load_AFileWithNoSidePanelKeys_GivesTheDefaults()
        {
            var path = temp.File(StudioSettings.FileName, "{ \"Interface\": { \"ShowKeyHints\": false } }");
            var state = new InterfaceState(new StudioSettingsFile(path));

            state.Load();

            Assert.Equal("Tree", state.LeftPanel);
            Assert.Equal("Inspector", state.RightPanel);
            Assert.Equal(0.5, state.LeftColumnShare);
        }

        [Fact]
        public void Defaults_InterfaceStateAndInterfaceSettings_AreTheSame()
        {
            var state = new InterfaceState();
            var settings = new InterfaceSettings();

            Assert.Equal(settings.ShowKeyHints, state.ShowKeyHints);
            Assert.Equal(settings.LeftPanel, state.LeftPanel);
            Assert.Equal(settings.RightPanel, state.RightPanel);
            Assert.Equal(settings.LeftColumnShare, state.LeftColumnShare);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(-0.2)]
        [InlineData(7)]
        public void Load_AShareThatIsNotBetweenZeroAndOne_GivesTheDefaultShare(double share)
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            file.Save(new StudioSettings { Interface = new InterfaceSettings { LeftColumnShare = share } });
            var state = new InterfaceState(file);

            state.Load();

            Assert.Equal(0.5, state.LeftColumnShare);
        }

        private InterfaceState LoadFrom(string json)
        {
            var path = temp.File(StudioSettings.FileName, json);
            var state = new InterfaceState(new StudioSettingsFile(path));
            state.Load();
            return state;
        }

        private static void AssertLeaf(string key, AreaNode node) => Assert.Equal(key, Assert.IsType<AreaLeaf>(node).Key);

        [Fact]
        public void Load_AFileWithNoAreas_GivesTheTreeOfTheSidePanels()
        {
            var state = LoadFrom("{ \"Interface\": { \"LeftPanel\": \"Assets\", \"RightPanel\": \"Settings\", \"LeftColumnShare\": 0.3 } }");

            var split = Assert.IsType<AreaSplit>(state.Areas.Root);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Equal(0.3, split.Ratio);
            AssertLeaf("Assets", split.First);
            AssertLeaf("Settings", split.Second);
        }

        [Fact]
        public void Load_AFileWithNothing_GivesTheTreeAndTheInspectorAtHalf()
        {
            var state = LoadFrom("{ }");

            var split = Assert.IsType<AreaSplit>(state.Areas.Root);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Equal(0.5, split.Ratio);
            AssertLeaf("Tree", split.First);
            AssertLeaf("Inspector", split.Second);
        }

        [Fact]
        public void Load_AFileWithAreas_GivesThatTree()
        {
            var state = LoadFrom("{ \"Interface\": { \"LeftPanel\": \"Assets\", \"Areas\": { \"Direction\": \"Horizontal\", \"Ratio\": 0.25, " +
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
        public void Load_AnInvalidNode_GivesTheFallbackLeaf()
        {
            var state = LoadFrom("{ \"Interface\": { \"Areas\": { \"Direction\": \"Diagonal\", \"Ratio\": 0.5, " +
                "\"First\": { \"Choice\": \"Assets\" }, \"Second\": { \"Choice\": \"Inspector\" } } } }");

            AssertLeaf("Tree", state.Areas.Root);
        }

        [Fact]
        public void SplitArea_ThroughTheTree_WritesTheNewShape()
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            var state = new InterfaceState(file);
            state.Load();
            var right = (AreaLeaf)((AreaSplit)state.Areas.Root).Second;

            state.Areas.SplitArea(right, SplitDirection.Vertical);
            file.SaveCurrent();

            var loaded = new InterfaceState(file);
            loaded.Load();
            var nested = Assert.IsType<AreaSplit>(((AreaSplit)loaded.Areas.Root).Second);
            Assert.Equal(SplitDirection.Vertical, nested.Direction);
            AssertLeaf("Inspector", nested.First);
            AssertLeaf("Inspector", nested.Second);
        }

        [Fact]
        public void SplitArea_OfTheRoot_WritesTheNewShape()
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            file.Save(new StudioSettings { Interface = new InterfaceSettings { Areas = new AreaSettings { Choice = "Tabs" } } });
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
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            var state = new InterfaceState(file);
            state.Load();
            var split = (AreaSplit)state.Areas.Root;
            state.Areas.SplitArea((AreaLeaf)split.First, SplitDirection.Vertical);
            var nested = (AreaSplit)split.First;

            ((AreaLeaf)nested.Second).Key = "Assets";

            Assert.Equal("Assets", file.Current.Interface.Areas!.First!.Second!.Choice);
        }

        [Fact]
        public void Ratio_Changed_WritesTheTree()
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            var state = new InterfaceState(file);
            state.Load();

            ((AreaSplit)state.Areas.Root).Ratio = 0.7;

            Assert.Equal(0.7, file.Current.Interface.Areas!.Ratio);
        }

        [Fact]
        public void MaximizeArea_ALeaf_DoesNotWrite()
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            var state = new InterfaceState(file);
            state.Load();

            state.Areas.MaximizeArea((AreaLeaf)((AreaSplit)state.Areas.Root).First);

            Assert.Null(file.Current.Interface.Areas);
        }

        [Fact]
        public void Key_OfALeafThatLeftTheTree_DoesNotWrite()
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            var state = new InterfaceState(file);
            state.Load();
            var split = (AreaSplit)state.Areas.Root;
            var right = (AreaLeaf)split.Second;
            state.Areas.JoinArea(split, AreaSide.First);
            file.Current.Interface.Areas = null;

            right.Key = "Assets";

            Assert.Null(file.Current.Interface.Areas);
        }
    }
}
