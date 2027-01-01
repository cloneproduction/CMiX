// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// Opens a project from the start page, after the questions. The question about the running show is the last one.
public sealed partial class ProjectOpener : ObservableObject
{
    private readonly ProjectFile projectFile;
    private readonly ProjectRecovery recovery;
    private readonly RunningShowQuestion runningShow;
    private ProjectCard? openingCard;

    public ProjectOpener(ProjectFile projectFile, ProjectRecovery recovery, RunningShowQuestion runningShow)
    {
        this.projectFile = projectFile;
        this.recovery = recovery;
        this.runningShow = runningShow;
    }

    // One card opens at a time. Null: no card opens.
    public ProjectCard? OpeningCard
    {
        get => openingCard;
        private set => SetProperty(ref openingCard, value);
    }

    public async Task OpenCardAsync(ProjectCard card)
    {
        if (card.IsMissing || OpeningCard is not null)
            return;

        OpeningCard = card;
        try
        {
            if (await projectFile.ConfirmDiscardAsync() && await ConfirmOpenAsync(card.Path))
                await projectFile.OpenProjectFromPath(card.Path);
        }
        finally
        {
            OpeningCard = null;
        }
    }

    [RelayCommand]
    private async Task NewProject()
    {
        if (await projectFile.ConfirmDiscardAsync()
            && await runningShow.ConfirmAsync(UiText.Of("The engines show this project. A new project makes the wall empty."), UiText.Of("New")))
            projectFile.ClearProject();
    }

    [RelayCommand]
    private async Task OpenProject()
    {
        if (await projectFile.AskForFileAsync() is { } path && await ConfirmOpenAsync(path))
            await projectFile.OpenProjectFromPath(path);
    }

    [RelayCommand]
    private async Task RecoverLastSession()
    {
        if (await recovery.AskForLastSessionAsync() is { } path)
            await RecoverAsync(path, UiText.Of("The engines show this project. Recover the last session on the wall?"));
    }

    [RelayCommand]
    private async Task RecoverCopy(FoundProject copy)
    {
        if (await projectFile.ConfirmDiscardAsync())
            await RecoverAsync(copy.Path, OpenQuestionOf(copy.Path));
    }

    private async Task RecoverAsync(string path, string question)
    {
        if (await runningShow.ConfirmAsync(question, UiText.Of("Recover")))
            await projectFile.RecoverProjectFromPath(path);
    }

    private Task<bool> ConfirmOpenAsync(string path) =>
        runningShow.ConfirmAsync(OpenQuestionOf(path), UiText.Of("Open"));

    private static string OpenQuestionOf(string path) =>
        UiText.Format("The engines show this project. Open {0} on the wall?", Path.GetFileNameWithoutExtension(path));
}
