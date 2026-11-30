// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace CMiX.UI.Menus
{
    // The rows that the handlers add at the end of a menu of ContextMenuTitled when it opens.
    public sealed class MenuRowsRequestedEventArgs : RoutedEventArgs
    {
        private readonly List<MenuItem> rows = new();

        public MenuRowsRequestedEventArgs(RoutedEvent routedEvent)
            : base(routedEvent)
        {
        }

        internal IReadOnlyList<MenuItem> Rows => rows;

        public void AddLine() => rows.Add(new MenuItem { Header = ContextMenuTitled.LineHeader });

        public void AddRow(MenuItem row) => rows.Add(row);
    }
}
