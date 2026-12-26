// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Kinds;

// The brush of an entry of the tree for a role (a ToneRole name as the parameter): the fill behind an entry, or the color of a count
// square, for the state of the entry. The value is a tree node, the new scene of a drop, a count of a kind, an item of a list or a tree category. An entry of an unknown kind
// gets a clear brush, so the entry still takes the pointer.
public sealed class CategoryToneConverter : IValueConverter
{
    private CategoryPalette? palette;

    // One brush for each kind, depth and role. The palette of an instance does not change, so the brushes stay valid.
    private readonly Dictionary<(TreeCategory Category, int ComposableDepth, int KindDepth, ToneRole Role), IBrush> brushes = [];

    // The number of brushes made. A test reads it.
    internal int BrushesMade => brushes.Count;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var (category, composableDepth, kindDepth) = value switch
        {
            TreeNode node => (node.Category, node.ComposableDepth, node.KindDepth),
            TreeNewScene scene => (TreeCategory.Composable, scene.ComposableDepth, scene.KindDepth),
            KindCount count => (count.Category, 0, 0),
            IControl item => (TreeCategories.Of(item), 0, 0),
            TreeCategory kind => (kind, 0, 0),
            _ => ((TreeCategory?)null, 0, 0)
        };

        if (category is null || parameter is not string name || !Enum.TryParse<ToneRole>(name, out var role))
            return Brushes.Transparent;

        var key = (category.Value, composableDepth, kindDepth, role);
        if (brushes.TryGetValue(key, out var brush))
            return brush;

        palette ??= CategoryPalette.FromApplication();
        brush = new ImmutableSolidColorBrush(palette.For(category.Value, composableDepth, kindDepth).Of(role));
        brushes[key] = brush;
        return brush;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
