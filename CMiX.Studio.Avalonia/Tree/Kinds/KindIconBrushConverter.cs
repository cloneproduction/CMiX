// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Themes;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Kinds
{
    // The brush of the icon of an entry, or of its name with the parameter Text. The values: the node, IsCursor, IsSelected and the item count.
    // A selected entry and the cursor entry are white. Another entry has the colour of its kind (TextQuiet for the name). An empty group is grey.
    // The colour is a local value, because the style of the name (TextBoxEditable) wins over a style of the tree.
    public sealed class KindIconBrushConverter : IMultiValueConverter
    {
        private readonly CategoryToneConverter tone = new();

        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            var isCursor = values.Count > 1 && values[1] is true;
            var isSelected = values.Count > 2 && values[2] is true;
            var isEmptyGroup = values[0] is TreeNode { Item: null } && values.Count > 3 && values[3] is 0;
            if (isSelected || isCursor)
                return Resource("ActiveForegroundBrush");
            if (isEmptyGroup)
                return Resource("IconMutedBrush");
            if (parameter is "Text")
                return Resource("TextQuietBrush");
            return tone.Convert(values[0], targetType, nameof(ToneRole.KindSelected), culture);
        }

        private static object? Resource(string key) =>
            Application.Current != null && Application.Current.TryFindResource(key, out var value) ? value : Brushes.Transparent;
    }
}
