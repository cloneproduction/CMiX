// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.UI.Menus;

namespace CMiX.UI.Tests.Support
{
    internal static class MenuEntries
    {
        // Returns the one entry of the menu that has the id.
        public static MenuItem ById(IEnumerable entries, string id) =>
            entries.OfType<MenuItem>().Single(entry => MenuAnchor.GetId(entry) == id);

        // Clicks the entry and runs the work that the click posts.
        public static void Click(MenuItem entry)
        {
            entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
        }
    }
}
