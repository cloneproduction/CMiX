// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using System.Linq;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Settings.Theme;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Settings.Theme
{
    public class ThemeSettingsTests
    {
        [Fact]
        public void SaveThenLoad_FullFile_KeepsEveryValue()
        {
            using var temp = TempFolder.Create("themesettings");
            var file = new ThemeSettingsFile(temp.PathOf(ThemeSettings.FileName));
            var settings = new ThemeSettings
            {
                Surface = new ThemeSurfaces { Window = "#101010", Side = "#111111", Panel = "#121212", Card = "#131313", Toolbar = "#131414", Raised = "#141414", Input = "#151515", Popup = "#161616", SubBand = "#18000000", On = "#171717", Open = "#181818", Selected = "#1FFFFFFF" },
                Outline = new ThemeOutlines { Widget = "#212121", Input = "#222222", Popup = "#232323", Tooltip = "#242424", Panel = "#11FFFFFF", Separator = "#252525" },
                Text = new ThemeTexts { Normal = "#313131", Quiet = "#323232", Muted = "#333333", On = "#343434" },
                Accent = new ThemeAccents { On = "#414141", Muted = "#424242" },
                Slider = new ThemeSlider { Fill = "#515151" }
            };

            JsonSettingsFile.Save(file.FilePath, settings);
            var loaded = file.Load();

            Assert.Equal(settings.Roles().ToList(), loaded.Roles().ToList());
            Assert.Equal(25, loaded.Roles().Count());
        }

        [Fact]
        public void Roles_AFileWithOneKey_GivesOneRole()
        {
            using var temp = TempFolder.Create("themesettings");
            var file = new ThemeSettingsFile(temp.PathOf(ThemeSettings.FileName));
            File.WriteAllText(file.FilePath, "{ \"Outline\": { \"Tooltip\": \"#FF242424\" } }");

            var role = Assert.Single(file.Load().Roles());

            Assert.Equal("OutlineTooltip", role.Key);
            Assert.Equal("#FF242424", role.Value);
        }

        [Fact]
        public void Roles_AnOutlineSeparator_GivesTheSeparatorRole()
        {
            using var temp = TempFolder.Create("themesettings");
            var file = new ThemeSettingsFile(temp.PathOf(ThemeSettings.FileName));
            File.WriteAllText(file.FilePath, "{ \"Outline\": { \"Separator\": \"#FF414144\" } }");

            var role = Assert.Single(file.Load().Roles());

            Assert.Equal("Separator", role.Key);
            Assert.Equal("#FF414144", role.Value);
        }

        [Fact]
        public void Roles_ANullSection_GivesTheRolesOfTheOtherSections()
        {
            using var temp = TempFolder.Create("themesettings");
            var file = new ThemeSettingsFile(temp.PathOf(ThemeSettings.FileName));
            File.WriteAllText(file.FilePath, "{ \"Surface\": null, \"Slider\": { \"Fill\": \"#FF555555\" } }");

            var role = Assert.Single(file.Load().Roles());

            Assert.Equal("SliderFill", role.Key);
            Assert.Equal("#FF555555", role.Value);
        }

        [Fact]
        public void Roles_AMissingFile_GivesNoRole()
        {
            using var temp = TempFolder.Create("themesettings");
            var file = new ThemeSettingsFile(temp.PathOf(ThemeSettings.FileName));

            Assert.Empty(file.Load().Roles());
        }

        [Fact]
        public void SaveThenLoad_AnUnknownKey_SurvivesTheRoundTrip()
        {
            using var temp = TempFolder.Create("themesettings");
            var file = new ThemeSettingsFile(temp.PathOf(ThemeSettings.FileName));
            File.WriteAllText(file.FilePath, "{ \"Glow\": { \"Edge\": \"#FF00FF\" }, \"Slider\": { \"Fill\": \"#555555\" } }");

            JsonSettingsFile.Save(file.FilePath, file.Load());
            var loaded = file.Load();

            Assert.Equal("#FF00FF", loaded.ExtensionData!["Glow"].GetProperty("Edge").GetString());
            Assert.Equal("#555555", loaded.Slider.Fill);
        }
    }
}
