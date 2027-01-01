// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using CMiX.UI.Search;

namespace CMiX.UI.Controls.Pickers;

// The entries of a ListGroupedSearch, and the ones that show. An entry is made once. A search only shows, hides and moves it.
internal sealed class ListGroupedSearchFilter
{
    private readonly Panel panel;
    private readonly List<PickerEntry> all = [];
    private readonly List<PickerEntry> shown = [];

    public ListGroupedSearchFilter(Panel panel)
    {
        this.panel = panel;
    }

    public IReadOnlyList<PickerEntry> All => all;

    // The entries that show, in order. The keys and the highlight use their index.
    public IReadOnlyList<PickerEntry> Shown => shown;

    public int IndexOf(PickerEntry entry) => shown.IndexOf(entry);

    public int IndexOf(PickerItem item) => shown.FindIndex(entry => ReferenceEquals(entry.Item, item));

    public void Clear()
    {
        panel.Children.Clear();
        all.Clear();
    }

    public void Add(PickerEntry entry)
    {
        all.Add(entry);
        panel.Children.Add(entry.Visual);
    }

    public void ShowAll() => Show(all);

    // The matches in one level, with no header, the best rank first. The order of the list holds inside one rank.
    // An item of two groups shows once, at its place in the last one. So the Recent group does not change the order.
    public void ShowMatches(string text)
    {
        var shownItems = new HashSet<PickerItem>(ReferenceEqualityComparer.Instance);
        var places = PlacesOfItems();
        var ranked = all
            .Where(entry => entry.Item is not null)
            .Select(entry => (Entry: entry, Rank: RankOf(text, entry.Item!)))
            .Where(match => match.Rank != SearchRank.None)
            .OrderBy(match => match.Rank)
            .ThenBy(match => places[match.Entry.Item!])
            .Select(match => match.Entry)
            .Where(entry => shownItems.Add(entry.Item!))
            .ToList();

        Show(ranked);
    }

    private void Show(IReadOnlyList<PickerEntry> entries)
    {
        shown.Clear();
        shown.AddRange(entries);
        var visible = new HashSet<PickerEntry>(shown, ReferenceEqualityComparer.Instance);
        foreach (var entry in all)
            entry.Visual.IsVisible = visible.Contains(entry);

        OrderVisuals(shown);
    }

    private Dictionary<PickerItem, int> PlacesOfItems()
    {
        var places = new Dictionary<PickerItem, int>(ReferenceEqualityComparer.Instance);
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Item is { } item)
                places[item] = i;
        }

        return places;
    }

    private static SearchRank RankOf(string text, PickerItem item) => SearchRules.RankOf(text, item.Text, item.EnglishText, item.Path);

    // Puts the visuals of these entries first in the panel, then the other visuals in the order of the list.
    // A move keeps the handlers and the classes of a visual. It drops the pointer over state.
    private void OrderVisuals(IReadOnlyList<PickerEntry> first)
    {
        var children = panel.Children;
        var placed = new HashSet<PickerEntry>(ReferenceEqualityComparer.Instance);
        var index = 0;
        foreach (var entry in first.Concat(all))
        {
            if (!placed.Add(entry))
                continue;

            var current = children.IndexOf(entry.Visual);
            if (current != index)
                children.Move(current, index);

            index++;
        }
    }
}
