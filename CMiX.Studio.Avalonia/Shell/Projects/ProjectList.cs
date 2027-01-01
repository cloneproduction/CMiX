// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// The cards of the projects that ProjectChoice gives, in its order. All its work is on the UI thread, only the files are read on other threads.
public sealed partial class ProjectList
{
    private readonly ProjectCardReader reader;
    private readonly PinnedProjects pinned;
    private readonly RecentProjects recent;
    private readonly HashSet<ProjectCard> cardsInRead = [];

    public ProjectList(ProjectChoice choice, ProjectCardReader reader, PinnedProjects pinned, RecentProjects recent)
    {
        Choice = choice;
        this.reader = reader;
        this.pinned = pinned;
        this.recent = recent;
        choice.Changed += OnChoiceChanged;
    }

    public ProjectChoice Choice { get; }

    public ObservableCollection<ProjectCard> Cards { get; } = [];

    // The list has its new cards, or the read of one card ended.
    public event Action? Changed;

    // Reads each file again: a save changes the picture, and a file can go away or come back.
    public void Refresh()
    {
        var cardsBefore = Cards.ToList();
        Choice.Refresh();
        // OnChoiceChanged reads the new cards.
        foreach (var card in cardsBefore.Where(Cards.Contains))
            _ = ReadAsync(card);
    }

    [RelayCommand]
    private void TogglePin(ProjectCard card) => pinned.Toggle(card.Path);

    // The pin goes last: until then the card keeps its place, so the list changes only once.
    [RelayCommand(CanExecute = nameof(CanRemoveFromList))]
    private void RemoveFromList(ProjectCard card)
    {
        recent.Remove(card.Path);
        pinned.Remove(card.Path);
    }

    private bool CanRemoveFromList() => Choice.Source == ProjectSource.Recent;

    private void OnChoiceChanged()
    {
        foreach (var card in UpdateCards())
            _ = ReadAsync(card);
    }

    // Gives the new cards. A card whose path stays is the same object.
    private List<ProjectCard> UpdateCards()
    {
        var paths = Choice.Paths;
        var newCards = new List<ProjectCard>();
        for (var index = 0; index < paths.Count; index++)
        {
            var card = Cards.FirstOrDefault(other => other.Path == paths[index]);
            if (card is null)
            {
                card = new ProjectCard(paths[index]);
                newCards.Add(card);
                Cards.Insert(index, card);
            }
            else if (Cards.IndexOf(card) != index)
            {
                Cards.Move(Cards.IndexOf(card), index);
            }
            card.IsPinned = pinned.Contains(card.Path);
        }

        while (Cards.Count > paths.Count)
            Cards.RemoveAt(Cards.Count - 1);
        Changed?.Invoke();
        return newCards;
    }

    private async Task ReadAsync(ProjectCard card)
    {
        if (!cardsInRead.Add(card))
            return;

        try
        {
            var file = await reader.ReadAsync(card.Path);
            if (!Cards.Contains(card))
                return;

            card.Update(file);
            Changed?.Invoke();
        }
        finally
        {
            cardsInRead.Remove(card);
        }
    }
}
