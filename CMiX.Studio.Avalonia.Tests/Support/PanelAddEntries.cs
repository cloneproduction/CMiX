// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.Controls.Pickers;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // The entries of the Add panel for the tests: an add is at the top level, or in the card of its group.
    internal static class PanelAddEntries
    {
        // The name of a group at the top level: its header, or the text of its one add when it has no header.
        public static string NameOf(PickerGroup group)
        {
            if (group.HasHeader)
                return group.Header;

            return group.Items.Single().Text;
        }

        // The entry of an add. A click on the entry of its group opens the card first, when the add is in a submenu.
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

            var group = list.Groups!.First(candidate => candidate.HasHeader && candidate.Items.Any(item => item.Text == text));
            window.Click(list.EntryOf(group)!);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var items = list.Card.Group!.Items.ToList();
            return list.Card.EntryVisuals[items.FindIndex(item => item.Text == text)];
        }
    }
}
