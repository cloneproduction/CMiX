// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Settings;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

public class AutoSaveStateTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("autosavestate");

    public void Dispose() => temp.Dispose();

    private StudioSettingsFile FileWith(string autoSave) =>
        new(temp.File(StudioSettings.FileName, $"{{ \"AutoSave\": {autoSave} }}"));

    [Fact]
    public void Load_AFileWithTheThreeKeys_ReadsTheThreeValues()
    {
        var state = new AutoSaveState(FileWith("{ \"IsEnabled\": false, \"Minutes\": 7, \"Folder\": \"D:/Copies\" }"));

        state.Load();

        Assert.False(state.IsEnabled);
        Assert.Equal(7, state.Minutes);
        Assert.Equal("D:/Copies", state.Folder);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{ \"Folder\": null }")]
    public void Load_ANullInTheFile_GivesTheDefaults(string autoSave)
    {
        var state = new AutoSaveState(FileWith(autoSave));

        state.Load();

        AssertDefaults(state);
    }

    [Fact]
    public void Load_ZeroMinutes_GivesOneMinute()
    {
        var file = FileWith("{ \"Minutes\": 0 }");
        var state = new AutoSaveState(file);

        state.Load();

        Assert.Equal(AutoSaveState.MinMinutes, state.Minutes);
        Assert.Equal(AutoSaveState.MinMinutes, file.Current.AutoSave.Minutes);
    }

    [Fact]
    public void Load_TooManyMinutes_GivesSixtyMinutes()
    {
        var file = FileWith("{ \"Minutes\": 100000 }");
        var state = new AutoSaveState(file);

        state.Load();

        Assert.Equal(AutoSaveState.MaxMinutes, state.Minutes);
        Assert.Equal(AutoSaveState.MaxMinutes, file.Current.AutoSave.Minutes);
    }

    [Fact]
    public void Properties_Changed_WriteIntoTheCurrentSettings()
    {
        var file = FileWith("{ }");
        var state = new AutoSaveState(file);
        state.Load();

        state.IsEnabled = false;
        state.Minutes = 5;
        state.Folder = "D:/Copies";

        Assert.False(file.Current.AutoSave.IsEnabled);
        Assert.Equal(5, file.Current.AutoSave.Minutes);
        Assert.Equal("D:/Copies", file.Current.AutoSave.Folder);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Minutes_BelowOne_BecomesOne(int minutes)
    {
        var file = FileWith("{ }");
        var state = new AutoSaveState(file);
        state.Load();

        state.Minutes = minutes;

        Assert.Equal(1, state.Minutes);
        Assert.Equal(1, file.Current.AutoSave.Minutes);
    }

    [Theory]
    [InlineData(61)]
    [InlineData(int.MaxValue)]
    public void Minutes_AboveSixty_BecomesSixty(int minutes)
    {
        var file = FileWith("{ }");
        var state = new AutoSaveState(file);
        state.Load();

        state.Minutes = minutes;

        Assert.Equal(60, state.Minutes);
        Assert.Equal(60, file.Current.AutoSave.Minutes);
    }

    [Fact]
    public void Load_WithNoFile_KeepsTheDefaults()
    {
        var state = new AutoSaveState();

        state.Load();

        AssertDefaults(state);
    }

    private static void AssertDefaults(AutoSaveState state)
    {
        var defaults = new AutoSaveSettings();
        Assert.Equal(defaults.IsEnabled, state.IsEnabled);
        Assert.Equal(defaults.Minutes, state.Minutes);
        Assert.Equal(defaults.Folder, state.Folder);
    }
}
