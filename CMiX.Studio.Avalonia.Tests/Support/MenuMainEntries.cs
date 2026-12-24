// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.VisualTree;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Finds the items of the main menu of a window by their header.
public static class MenuMainEntries
{
    public static MenuItem TopItem(Window window, string header) =>
        window.GetVisualDescendants().OfType<Menu>().First().Items.OfType<MenuItem>().Single(item => (string?)item.Header == header);

    // Opens the top item and returns its entries, the separators too.
    public static List<MenuItem> EntriesOf(Window window, string top)
    {
        var item = TopItem(window, top);
        item.Open();
        TestServiceProviderFactory.Pump();
        return item.Items.OfType<MenuItem>().ToList();
    }

    // Opens the top item and returns one of its entries.
    public static MenuItem OpenEntry(Window window, string top, string entry) =>
        EntriesOf(window, top).Single(menuItem => (string?)menuItem.Header == entry);

    // Opens the top item and the submenu of one of its entries, and returns the entries of the submenu.
    public static List<MenuItem> OpenSubmenu(Window window, string top, string entry)
    {
        var item = OpenEntry(window, top, entry);
        item.Open();
        TestServiceProviderFactory.Pump();
        return item.Items.OfType<MenuItem>().ToList();
    }
}
