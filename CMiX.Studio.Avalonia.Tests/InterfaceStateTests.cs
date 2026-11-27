// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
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
    }
}
