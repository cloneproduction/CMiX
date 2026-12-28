// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Data;
using Avalonia.Markup.Xaml;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Prefabs;

// The XAML word of the name of an item on the screen: {StudioPrefabs:ItemName} for the item of the data context,
// {StudioPrefabs:ItemName Name=SelectedItem.Name.Value, Item=SelectedItem} for another item.
public sealed class ItemNameExtension : MarkupExtension
{
    // The path of the name.
    public string Name { get; set; } = "Name.Value";

    // The path of the item. An empty path is the data context.
    public string Item { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider) => new MultiBinding
    {
        Mode = BindingMode.OneWay,
        Converter = ItemNameConverter.Instance,
        Bindings =
        {
            new Binding(Name, BindingMode.OneWay),
            new Binding(Item, BindingMode.OneWay),
            UiText.TableBinding()
        }
    };
}
