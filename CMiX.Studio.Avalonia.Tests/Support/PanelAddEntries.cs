// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Views.Shell.Menus;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The entries of the Add panel for the tests: every add shows in the one flat list.
internal static class PanelAddEntries
{
    // The entry of an add, not a header with the same text. The list scrolls it into view.
    public static Control Reveal(Window window, PanelAdd panel, string text)
    {
        var list = panel.List;
        var item = list.Groups!.SelectMany(group => group.Items).First(candidate => candidate.Text == text);
        var entry = list.EntryOf(item)!;
        entry.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        return entry;
    }
}
