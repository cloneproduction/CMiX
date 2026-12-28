// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Kinds;

public static class TreeCategories
{
    public static TreeCategory? Of(IControl item)
    {
        if (item is null)
            return null;

        return OfType(item.GetType());
    }

    public static TreeCategory? OfType(Type type)
    {
        if (TreeKinds.Of(type) is { } kind)
            return kind.Category;

        if (typeof(IModifier).IsAssignableFrom(type))
            return TreeCategory.Modifier;

        if (typeof(IModulator).IsAssignableFrom(type))
            return TreeCategory.Modulator;

        if (typeof(ITextureFilter).IsAssignableFrom(type))
            return TreeCategory.Filter;

        if (typeof(ITextureSource).IsAssignableFrom(type))
            return TreeCategory.Texture;

        return null;
    }

    public static string Label(TreeCategory category, int count) => (category, count == 1) switch
    {
        (TreeCategory.Composition, true) => "Composition|Group",
        (TreeCategory.Composition, false) => "Groups",
        (TreeCategory.Layer, true) => "Scene",
        (TreeCategory.Layer, false) => "Scenes",
        (TreeCategory.Entity, true) => "Entity",
        (TreeCategory.Entity, false) => EntitiesGroup.Title,
        (TreeCategory.Camera, true) => "Camera",
        (TreeCategory.Camera, false) => CamerasGroup.Title,
        (TreeCategory.Light, true) => "Light",
        (TreeCategory.Light, false) => LightsGroup.Title,
        (TreeCategory.Texture, true) => "Texture",
        (TreeCategory.Texture, false) => TexturesGroup.Title,
        (TreeCategory.Filter, true) => "Filter",
        (TreeCategory.Filter, false) => FiltersGroup.Title,
        (TreeCategory.Modifier, true) => "Modifier",
        (TreeCategory.Modifier, false) => ModifiersGroup.Title,
        (TreeCategory.Modulator, true) => "Modulator",
        _ => "Modulators"
    };
}
