// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.MarkupExtensions;

namespace CMiX.Studio.Avalonia.Prefabs;

// The XAML word of a command of a list: {StudioPrefabs:ListCommand RemoveItem} for the list of the data context,
// {StudioPrefabs:ListCommand RemoveItem, List=LayerManager} for another list.
public sealed class ListCommandExtension(ListAction action) : MarkupExtension
{
    // The path of the list. An empty path is the data context.
    public string List { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider) => new Binding(List, BindingMode.OneWay)
    {
        Converter = (IValueConverter?)new StaticResourceExtension("PrefabManagerToListCommand").ProvideValue(serviceProvider),
        ConverterParameter = action
    };
}
