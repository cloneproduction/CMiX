// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace CMiX.UI.Menus
{
    // The entries that the handlers add at the end of a menu of ContextMenuTitled when it opens.
    public sealed class MenuEntriesRequestedEventArgs : RoutedEventArgs
    {
        private readonly List<MenuItem> entries = new();

        public MenuEntriesRequestedEventArgs(RoutedEvent routedEvent)
            : base(routedEvent)
        {
        }

        internal IReadOnlyList<MenuItem> Entries => entries;

        public void AddLine() => entries.Add(new MenuItem { Header = ContextMenuTitled.LineHeader });

        public void Add(MenuItem item) => entries.Add(item);
    }
}
