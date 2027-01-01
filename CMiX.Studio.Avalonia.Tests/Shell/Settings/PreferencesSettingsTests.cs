// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Settings;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

public class PreferencesSettingsTests
{
    [Fact]
    public void Load_TheSectionsAreNull_GivesTheDefaults()
    {
        using var temp = TempFolder.Create("preferencessettings");
        var path = temp.File(PreferencesSettings.FileName, "{ \"Interface\": null, \"AutoSave\": null }");

        var loaded = JsonSettingsFile.Read<PreferencesSettings>(path);

        Assert.Equal(JsonSettingsFile.Serialize(new PreferencesSettings()), JsonSettingsFile.Serialize(loaded));
    }
}
