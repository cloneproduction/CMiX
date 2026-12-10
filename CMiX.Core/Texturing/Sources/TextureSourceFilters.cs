// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Texturing.Sources
{
    internal static class TextureSourceFilters
    {
        public static IEnumerable<TextureFilterBase> Of(ITextureSource texture) =>
            texture.TextureModifierManager?.ManagerData.Items.OfType<TextureFilterBase>() ?? Enumerable.Empty<TextureFilterBase>();
    }
}
