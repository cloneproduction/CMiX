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

    private SettingsFile<PreferencesSettings> FileWith(string autoSave) =>
        new(temp.File(PreferencesSettings.FileName, $"{{ \"AutoSave\": {autoSave} }}"));

    [Fact]
    public void Load_AFileWithTheThreeKeys_ReadsTheThreeValues()
    {
        var state = new AutoSaveState(FileWith("{ \"IsEnabled\": false, \"Minutes\": 7, \"Folder\": \"D:/Copies\" }"));

        state.Load();

        Assert.False(state.IsEnabled);
        Assert.Equal(7, state.Minutes);
        Assert.Equal("D:/Copies", state.Folder);
    }

    [Fact]
    public void Load_Twice_KeepsTheCurrentSettingsOfTheFile()
    {
        var file = FileWith("{ \"Minutes\": 7 }");
        var state = new AutoSaveState(file);
        var current = file.Current;
        current.AutoSave.Minutes = 9;

        state.Load();
        state.Load();

        Assert.Same(current, file.Current);
        Assert.Equal(9, state.Minutes);
    }

    [Fact]
    public void Load_AFileWithOtherValuesThanTheDefaults_KeepsTheFileAsItIs()
    {
        var file = FileWith("{ \"IsEnabled\": false, \"Minutes\": 7, \"Folder\": \"D:/Copies\" }");
        var text = File.ReadAllText(file.FilePath);
        var state = new AutoSaveState(file);

        state.Load();
        file.SaveCurrent();
        state.Load();
        file.SaveCurrent();

        Assert.Equal(7, state.Minutes);
        Assert.Equal(text, File.ReadAllText(file.FilePath));
    }

    [Fact]
    public void Properties_Changed_RaiseChangedOfTheFile()
    {
        var file = FileWith("{ }");
        var state = new AutoSaveState(file);
        state.Load();
        var raised = 0;
        file.Changed += (_, _) => raised++;

        state.IsEnabled = false;
        Assert.Equal(1, raised);
        state.Minutes = 5;
        Assert.Equal(2, raised);
        state.Folder = "D:/Copies";
        Assert.Equal(3, raised);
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

    [Fact]
    public void FolderChoices_WithNoFolder_HoldWindowsTempSelected()
    {
        var state = new AutoSaveState();

        var choice = Assert.Single(state.FolderChoices);

        Assert.Equal(new AutoSaveFolderChoice("Windows Temp", ""), choice);
        Assert.Same(choice, state.SelectedFolderChoice);
    }

    [Fact]
    public void FolderChoices_WithAFolderInTheFile_HoldWindowsTempAndTheFolderSelected()
    {
        var state = new AutoSaveState(FileWith("{ \"Folder\": \"D:/Copies\" }"));

        state.Load();

        Assert.Equal(["Windows Temp", "D:/Copies"], state.FolderChoices.Select(choice => choice.Name));
        Assert.Same(state.FolderChoices[1], state.SelectedFolderChoice);
    }

    [Fact]
    public void ChooseFolder_TwoFolders_KeepsTheLastInTheSettingsAndInTheChoices()
    {
        var file = FileWith("{ }");
        var state = new AutoSaveState(file);
        state.Load();

        state.ChooseFolder("D:/First");
        state.ChooseFolder("D:/Second");

        Assert.Equal("D:/Second", state.Folder);
        Assert.Equal("D:/Second", file.Current.AutoSave.Folder);
        Assert.Equal(["Windows Temp", "D:/Second"], state.FolderChoices.Select(choice => choice.Name));
    }

    [Fact]
    public void SelectedFolderChoice_WindowsTemp_ClearsTheFolderAndKeepsItsChoice()
    {
        var file = FileWith("{ \"Folder\": \"D:/Copies\" }");
        var state = new AutoSaveState(file);
        state.Load();

        state.SelectedFolderChoice = state.FolderChoices[0];

        Assert.Equal("", state.Folder);
        Assert.Equal("", file.Current.AutoSave.Folder);
        Assert.Same(state.FolderChoices[0], state.SelectedFolderChoice);
        Assert.Equal(["Windows Temp", "D:/Copies"], state.FolderChoices.Select(choice => choice.Name));
    }

    [Fact]
    public void SelectedFolderChoice_Null_KeepsTheFolder()
    {
        var state = new AutoSaveState();
        state.ChooseFolder("D:/Copies");

        state.SelectedFolderChoice = null;

        Assert.Equal("D:/Copies", state.Folder);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Minutes_ChangedWithAChangeOfTheInterface_KeepsBothChanges(bool isAutoSaveFirst)
    {
        var file = FileWith("{ }");
        var autoSave = new AutoSaveState(file);
        autoSave.Load();
        var look = new InterfaceState(file, new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName)));
        look.Load();

        if (isAutoSaveFirst)
        {
            autoSave.Minutes = 7;
            file.SaveCurrent();
            look.ShowKeyHints = false;
        }
        else
        {
            look.ShowKeyHints = false;
            file.SaveCurrent();
            autoSave.Minutes = 7;
        }

        file.SaveCurrent();

        var saved = new SettingsFile<PreferencesSettings>(file.FilePath).Load();
        Assert.Equal(7, saved.AutoSave.Minutes);
        Assert.False(saved.Interface.ShowKeyHints);
    }

    private static void AssertDefaults(AutoSaveState state)
    {
        var defaults = new AutoSaveSettings();
        Assert.Equal(defaults.IsEnabled, state.IsEnabled);
        Assert.Equal(defaults.Minutes, state.Minutes);
        Assert.Equal(defaults.Folder, state.Folder);
    }
}
