// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The interface settings in studio-settings.json: a save of one key keeps the other parts of the file.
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
        public void ShowKeyHints_ChangedWithNoInterfacePart_WritesTheInterfacePart()
        {
            var path = temp.File(StudioSettings.FileName, "{ \"Redis\": { \"Ip\": \"10.0.0.7\" }, \"Interface\": null }");
            var file = new StudioSettingsFile(path);
            var state = new InterfaceState(file);
            state.Load();

            state.ShowKeyHints = false;

            Assert.False(file.Load().Interface.ShowKeyHints);
            Assert.Contains("\"ShowKeyHints\": false", File.ReadAllText(path));
        }
    }
}
