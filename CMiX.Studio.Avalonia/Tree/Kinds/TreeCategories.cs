// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Kinds
{
    public static class TreeCategories
    {
        public static TreeCategory? Of(IControl item)
        {
            if (item is not null && TreeKinds.Of(item.GetType()) is { } kind)
                return kind.Category;

            return item switch
            {
                IModifier => TreeCategory.Modifier,
                IModulator => TreeCategory.Modulator,
                ITextureFilter => TreeCategory.Filter,
                ITextureSource => TreeCategory.Texture,
                _ => null
            };
        }

        public static string Label(TreeCategory category, int count) => (category, count == 1) switch
        {
            (TreeCategory.Composable, true) => "Composable",
            (TreeCategory.Composable, false) => "Composables",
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
}
