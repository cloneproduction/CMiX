// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections;
using System.Linq;

namespace CMiX.UI.Values;

// The text of an item of a list, for Copy and Paste. An enum, a string and a number have a text. Other items have no text that names them.
internal static class ItemText
{
    public static bool IsNamed(object? item) => item is Enum or string || item?.GetType().IsPrimitive == true;

    // The first item with the text, in capitals or not. Null when no item has it.
    public static object? Find(IEnumerable? items, string? text)
    {
        if (items is null || string.IsNullOrWhiteSpace(text))
            return null;

        var name = text.Trim();
        return items.Cast<object?>().FirstOrDefault(item => IsNamed(item) && string.Equals(item!.ToString(), name, StringComparison.OrdinalIgnoreCase));
    }
}
