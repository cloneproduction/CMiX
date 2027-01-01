// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.Linq;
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

    // The card that the pointer or the focus is on. The view sets it.
    [ObservableProperty]
    private ProjectCard? pointedCard;

    public StartPage(ProjectFile projectFile, ProjectList projects, ProjectOpener opener)
    {
        this.projectFile = projectFile;
        Projects = projects;
        Opener = opener;
        projectFile.Replaced += Close;
        projectFile.PropertyChanged += OnProjectFileChanged;
        projects.Changed += UpdateCard;
    }

    public ProjectList Projects { get; }

    public ProjectOpener Opener { get; }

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

    // An empty list keeps the card that the page showed before, when its project is still there.
    private ProjectCard? ChooseCard()
    {
        var cards = Projects.Cards.Where(card => !card.IsMissing).ToList();
        var before = new[] { Card }.OfType<ProjectCard>().Where(card => !card.IsMissing && Projects.Choice.Contains(card.Path)).ToList();
        return cards.Find(card => card == PointedCard)
            ?? cards.Find(IsOpenProject)
            ?? before.Find(IsOpenProject)
            ?? cards.FirstOrDefault()
            ?? before.FirstOrDefault();
    }

    private void UpdateCard()
    {
        Card = ChooseCard();
        OnPropertyChanged(nameof(Card));
        OnPropertyChanged(nameof(IsCardOpenProject));
        OnPropertyChanged(nameof(OpenProjectName));
        OpenCardCommand.NotifyCanExecuteChanged();
    }
}
