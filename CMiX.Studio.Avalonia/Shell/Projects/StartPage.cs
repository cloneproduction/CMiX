// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// The start page: open or closed, and the card of its large picture.
public sealed partial class StartPage : ObservableObject
{
    private readonly ProjectFile projectFile;
    private bool isOpen;

    // The card of the large picture while no card is pointed at. The search can hide it from the list.
    private ProjectCard? cardAtRest;

    // The card that the pointer or the focus is on. The view sets it.
    [ObservableProperty]
    private ProjectCard? pointedCard;

    public StartPage(ProjectFile projectFile, ProjectList projects, ProjectOpener opener, RunningShow runningShow, NewerCopy newerCopy)
    {
        this.projectFile = projectFile;
        Projects = projects;
        Opener = opener;
        RunningShow = runningShow;
        NewerCopy = newerCopy;
        projectFile.Replaced += Close;
        projectFile.PropertyChanged += OnProjectFileChanged;
        projects.Changed += UpdateCard;
    }

    public ProjectList Projects { get; }

    public ProjectOpener Opener { get; }

    public RunningShow RunningShow { get; }

    public NewerCopy NewerCopy { get; }

    public bool IsOpen
    {
        get => isOpen;
        private set => SetProperty(ref isOpen, value);
    }

    // Null: the page says Welcome.
    public ProjectCard? Card { get; private set; }

    public bool IsCardOpenProject => Card is { } card && IsOpenProject(card);

    // Null: the open project has no file.
    public string? OpenProjectName => System.IO.Path.GetFileNameWithoutExtension(projectFile.ProjectPath);

    public void Open()
    {
        Projects.Choice.SearchText = "";
        IsOpen = true;
        Projects.Refresh();
    }

    [RelayCommand]
    private void Toggle()
    {
        if (IsOpen)
            Close();
        else
            Open();
    }

    // The open project loads nothing. The command stays enabled while a card opens, and ProjectOpener drops the click.
    [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanOpenCard))]
    private async Task OpenCard(ProjectCard card)
    {
        if (IsOpenProject(card) && Opener.OpeningCard is null)
            Close();
        else
            await Opener.OpenCardAsync(card);
    }

    private bool CanOpenCard(ProjectCard? card) => card is not null && (!card.IsMissing || IsOpenProject(card));

    private void Close() => IsOpen = false;

    private bool IsOpenProject(ProjectCard card) => StringComparer.OrdinalIgnoreCase.Equals(card.Path, projectFile.ProjectPath);

    partial void OnPointedCardChanged(ProjectCard? value) => UpdateCard();

    private void OnProjectFileChanged(object? sender, PropertyChangedEventArgs e) => UpdateCard();

    private void UpdateCard()
    {
        if (cardAtRest is not null && !Projects.Choice.Contains(cardAtRest.Path))
            cardAtRest = null;
        cardAtRest = StartPageCardRules.Choose(Projects.Cards, null, cardAtRest, IsOpenProject);
        Card = StartPageCardRules.Choose(Projects.Cards, PointedCard, cardAtRest, IsOpenProject);
        OnPropertyChanged(nameof(Card));
        OnPropertyChanged(nameof(IsCardOpenProject));
        OnPropertyChanged(nameof(OpenProjectName));
        OpenCardCommand.NotifyCanExecuteChanged();
    }
}
