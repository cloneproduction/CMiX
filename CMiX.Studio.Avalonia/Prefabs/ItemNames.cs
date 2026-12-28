// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Text.RegularExpressions;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Prefabs;

// The name of an item on the screen. The project keeps the English name.
// Only the default name of the type of the item is translated. A name that a user typed stays as it is.
public static class ItemNames
{
    // The numbers of the copies: ".001", ".1" and ".001.001". A name with no number passes too.
    private static readonly Regex CopyNumbers = new(@"^(\.[0-9]+)*\z", RegexOptions.Compiled);

    // For a message. Empty when the item has no name.
    public static string Of(IControl? item) => Of((item as IPrefab)?.Name.Value, item) ?? string.Empty;

    public static string? Of(string? name, object? item)
    {
        if (string.IsNullOrEmpty(name) || DefaultNameOf(item) is not { } defaultName)
            return name;

        if (!name.StartsWith(defaultName, StringComparison.Ordinal))
            return name;

        var numbers = name[defaultName.Length..];
        if (!CopyNumbers.IsMatch(numbers))
            return name;

        return UiText.Of(TextKeyOf(defaultName, item)) + numbers;
    }

    // The kind of the item is the context: Composition|Group is the item, Group is the action.
    private static string TextKeyOf(string defaultName, object? item)
    {
        if (item is IControl control && TreeCategories.Of(control) is { } category)
            return category + "|" + defaultName;

        return defaultName;
    }

    private static string? DefaultNameOf(object? item) => item switch
    {
        OutputMapping output => OutputMappingManager.DefaultNameOf((int)output.TexcoordSemantic.Value),
        IPrefab => TypeDisplayName.DefaultNameOf(item.GetType()),
        _ => null
    };
}
