// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// The cards of the recent projects, the newest first. All its work is on the UI thread, only the files are read on other threads.
public sealed class ProjectList
{
    private readonly RecentProjects recent;
    private readonly ProjectCardReader reader;
    private readonly HashSet<ProjectCard> cardsInRead = [];

    public ProjectList(RecentProjects recent, ProjectCardReader reader)
    {
        this.recent = recent;
        this.reader = reader;
        recent.Changed += OnRecentChanged;
    }

    public ObservableCollection<ProjectCard> Cards { get; } = [];

    // The list has its new cards, or the read of one card ended.
    public event Action? Changed;

    // Reads each file again: a save changes the picture, and a file can go away or come back.
    public void Refresh()
    {
        UpdateCards();
        foreach (var card in Cards)
            _ = ReadAsync(card);
    }

    private void OnRecentChanged()
    {
        foreach (var card in UpdateCards())
            _ = ReadAsync(card);
    }

    // Gives the new cards. A card whose path stays is the same object.
    private List<ProjectCard> UpdateCards()
    {
        var paths = RecentPaths();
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
        }

        while (Cards.Count > paths.Count)
            Cards.RemoveAt(Cards.Count - 1);
        Changed?.Invoke();
        return newCards;
    }

    // The user can edit the file, so an entry can be null, have no path or be there two times.
    private List<string> RecentPaths() =>
        recent.Items.Select(project => project?.Path)
            .OfType<string>()
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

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
