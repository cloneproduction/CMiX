// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Views.Menus;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // The entries of the Add panel for the tests: an add is at the top level, or in the cards of its groups.
    internal static class PanelAddEntries
    {
        // The entry of an add. A click on the entry of its group opens the card first, when the add is in a submenu, at any depth.
        public static Control Reveal(Window window, PanelAdd panel, string text)
        {
            var list = panel.List;
            var texts = list.VisibleTexts;
            var visuals = list.EntryVisuals;
            for (var index = 0; index < texts.Count; index++)
            {
                if (texts[index] == text && !visuals[index].Classes.Contains("opens"))
                    return visuals[index];
            }

            var group = list.Groups!.First(candidate => candidate.HasHeader && candidate.Leaves.Any(item => item.Text == text));
            Click(window, list.EntryOf(group)!);

            var card = list.Card;
            while (true)
            {
                var items = card.Group!.Items.ToList();
                var index = items.FindIndex(item => item.Text == text && item.Group == null);
                if (index >= 0)
                    return card.EntryVisuals[index];

                var holder = items.FindIndex(item => item.Group?.Leaves.Any(leaf => leaf.Text == text) == true);
                Click(window, card.EntryVisuals[holder]);
                card = card.Next!;
            }
        }

        private static void Click(Window window, Control entry)
        {
            window.Click(entry);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
    }
}
