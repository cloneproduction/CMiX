// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Core;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;

namespace CMiX.Studio.Avalonia.Tree.Kinds
{
    public static class TreeIcons
    {
        public const string CompositionKey = "Composition";
        public const string LayerKey = "LayerScene";
        public const string EntityKey = "Geometry";
        public const string FullscreenQuadKey = "FullscreenQuad";
        public const string TextEntityKey = "TextIcon";
        public const string CameraKey = "Camera";
        public const string LightKey = "MeshLight";
        public const string TextureKey = "Texture";
        public const string FilterKey = "Filter";
        public const string ModifierKey = "Modifier";
        public const string ModulatorKey = "Modulator";

        // A filter, a modifier or a texture has only the icon of its kind, so the Add panel shows no icon for it.
        public static string? OfType(Type type) => TreeKinds.Of(type)?.IconKey;

        public static string OfItem(IControl? item)
        {
            if (item is not null && OfType(item.GetType()) is { } key)
                return key;

            return item switch
            {
                IModifier => ModifierKey,
                IModulator => ModulatorKey,
                ITextureFilter => FilterKey,
                ITextureSource => TextureKey,
                _ => EntityKey
            };
        }

        public static string OfCategory(TreeCategory category) => category switch
        {
            TreeCategory.Composable => CompositionKey,
            TreeCategory.Light => LightKey,
            _ => category.ToString()
        };
    }
}
