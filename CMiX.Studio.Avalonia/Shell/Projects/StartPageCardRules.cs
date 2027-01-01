// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// The rules of the card of the large picture. A card of a file that is gone is never taken.
public static class StartPageCardRules
{
    // The first rule that gives a card wins. The card before is the one that the page showed with no pointed card, and it can be out of the list.
    public static ProjectCard? Choose(IEnumerable<ProjectCard> listed, ProjectCard? pointed, ProjectCard? before, Predicate<ProjectCard> isOpenProject)
    {
        var cards = listed.Where(card => !card.IsMissing).ToList();
        var kept = new[] { before }.OfType<ProjectCard>().Where(card => !card.IsMissing).ToList();
        return cards.Find(card => card == pointed)
            ?? cards.Find(isOpenProject)
            ?? kept.Find(isOpenProject)
            ?? cards.FirstOrDefault()
            ?? kept.FirstOrDefault();
    }
}
