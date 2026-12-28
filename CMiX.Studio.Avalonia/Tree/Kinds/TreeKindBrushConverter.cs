// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Kinds;

// The kind colour of a node of the tree for a tint or an outline, the name of a TreeKindColors member as the parameter.
public sealed class TreeKindBrushConverter : IValueConverter
{
    public const string DropOutline = nameof(TreeKindColors.DropOutline);
    public const string Inspected = nameof(TreeKindColors.Inspected);
    public const string InspectedHover = nameof(TreeKindColors.InspectedHover);

    private CategoryPalette? palette;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not TreeNode { Category: { } category } node)
            return Brushes.Transparent;

        var colors = ColorsOf(category, node.ComposableDepth);
        return parameter switch
        {
            DropOutline => new ImmutableSolidColorBrush(colors.DropOutline),
            Inspected => new ImmutableSolidColorBrush(colors.Inspected),
            InspectedHover => new ImmutableSolidColorBrush(colors.InspectedHover),
            _ => Brushes.Transparent
        };
    }

    // The colour of a row that does not exist yet.
    public IBrush DropOutlineOf(TreeCategory category, int composableDepth) =>
        new ImmutableSolidColorBrush(ColorsOf(category, composableDepth).DropOutline);

    private TreeKindColors ColorsOf(TreeCategory category, int composableDepth)
    {
        palette ??= CategoryPalette.FromApplication();
        return palette.ForListTree(category, composableDepth);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
