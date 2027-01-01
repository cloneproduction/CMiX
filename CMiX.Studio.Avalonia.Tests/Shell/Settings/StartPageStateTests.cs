// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

public class StartPageStateTests : IDisposable
{
    private const string WithAFolder = "{ \"ProjectsFolder\": \"D:/Shows\" }";

    private readonly TempFolder temp = TempFolder.Create("startpagestate");

    public void Dispose() => temp.Dispose();

    private SettingsFile<StartPageSettings> FileWith(string json) => new(temp.File(StartPageSettings.FileName, json));

    private static StartPageState Loaded(SettingsFile<StartPageSettings> file)
    {
        var state = new StartPageState(file);
        state.Load();
        return state;
    }

    private static IEnumerable<string> NamesOf(StartPageState state) => state.FolderChoices.Select(choice => choice.Name);

    [Fact]
    public void ChooseFolder_ThenSaveAndLoad_GivesTheFolder()
    {
        var file = FileWith("{ }");

        Loaded(file).ChooseFolder("D:/Shows");
        file.SaveCurrent();

        Assert.Equal("D:/Shows", Loaded(new SettingsFile<StartPageSettings>(file.FilePath)).ProjectsFolder);
    }

    [Theory]
    [InlineData("{ }")]
    [InlineData("{ \"ProjectsFolder\": null }")]
    public void Load_NoFolderInTheFile_GivesAnEmptyText(string json)
    {
        var state = Loaded(FileWith(json));

        Assert.Equal("", state.ProjectsFolder);
        Assert.Same(state.FolderChoices[0], state.SelectedFolderChoice);
    }

    [Theory]
    [InlineData(WithAFolder)]
    [InlineData("{ \"ProjectsFolder\": null }")]
    public void Load_ThenSaveCurrent_DoesNotWriteTheFile(string json)
    {
        var file = FileWith(json);
        var writes = 0;
        file.Saved += (_, _) => writes++;

        Loaded(file);
        file.SaveCurrent();

        Assert.Equal(0, writes);
        Assert.Equal(json, File.ReadAllText(file.FilePath));
    }

    [Fact]
    public void ChooseFolder_WithRecentProjects_KeepsThem()
    {
        var file = FileWith("{ \"RecentProjects\": [ { \"Path\": \"D:/Shows/First.cmix\" } ] }");

        Loaded(file).ChooseFolder("D:/Shows");
        file.SaveCurrent();

        var saved = new SettingsFile<StartPageSettings>(file.FilePath).Load();
        Assert.Equal("D:/Shows/First.cmix", Assert.Single(saved.RecentProjects).Path);
        Assert.Equal("D:/Shows", saved.ProjectsFolder);
    }

    [Fact]
    public void ResetProjectsFolderCommand_WithAFolder_EmptiesIt()
    {
        var file = FileWith(WithAFolder);
        var state = Loaded(file);

        state.ResetProjectsFolderCommand.Execute(null);

        Assert.Equal("", state.ProjectsFolder);
        Assert.Equal("", file.Current.ProjectsFolder);
    }

    [Fact]
    public void FolderChoices_WithNoFolder_HoldNoneSelected()
    {
        var state = Loaded(FileWith("{ }"));

        var choice = Assert.Single(state.FolderChoices);

        Assert.Equal(new ProjectsFolderChoice("None", ""), choice);
        Assert.Same(choice, state.SelectedFolderChoice);
    }

    [Fact]
    public void FolderChoices_WithAFolderInTheFile_HoldNoneAndTheFolderSelected()
    {
        var state = Loaded(FileWith(WithAFolder));

        Assert.Equal(["None", "D:/Shows"], NamesOf(state));
        Assert.Same(state.FolderChoices[1], state.SelectedFolderChoice);
    }

    [Fact]
    public void ChooseFolder_TwoFolders_KeepsTheLastInTheSettingsAndInTheChoices()
    {
        var file = FileWith("{ }");
        var state = Loaded(file);

        state.ChooseFolder("D:/First");
        state.ChooseFolder("D:/Second");

        Assert.Equal("D:/Second", file.Current.ProjectsFolder);
        Assert.Equal(["None", "D:/Second"], NamesOf(state));
        Assert.Same(state.FolderChoices[1], state.SelectedFolderChoice);
    }

    [Fact]
    public void SelectedFolderChoice_None_ClearsTheFolderAndKeepsItsChoice()
    {
        var file = FileWith(WithAFolder);
        var state = Loaded(file);

        state.SelectedFolderChoice = state.FolderChoices[0];

        Assert.Equal("", file.Current.ProjectsFolder);
        Assert.Same(state.FolderChoices[0], state.SelectedFolderChoice);
        Assert.Equal(["None", "D:/Shows"], NamesOf(state));
    }

    [Fact]
    public void SelectedFolderChoice_Null_KeepsTheFolder()
    {
        var state = Loaded(FileWith(WithAFolder));

        state.SelectedFolderChoice = null;

        Assert.Equal("D:/Shows", state.ProjectsFolder);
    }

    [Fact]
    public void Provider_WithAFolderInTheFile_GivesTheLoadedState()
    {
        var file = FileWith(WithAFolder);
        var provider = TestServiceProviderFactory.Create(services => services.AddSingleton(_ => file));

        Assert.Equal("D:/Shows", provider.GetRequiredService<StartPageState>().ProjectsFolder);
    }
}
