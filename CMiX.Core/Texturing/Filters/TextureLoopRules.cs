// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Sources;

namespace CMiX.Core.Texturing.Filters
{
    public static class TextureLoopRules
    {
        // True when the texture, or a texture that one of its filters reads, has the filter. Taking it would
        // make the filter read itself.
        public static bool WouldLoop(TextureFilterBase filter, ITextureSource texture) => Reaches(filter, texture, new HashSet<ITextureSource>());

        private static bool Reaches(TextureFilterBase filter, ITextureSource texture, HashSet<ITextureSource> visited)
        {
            if (!visited.Add(texture))
                return false;

            var filters = texture.TextureModifierManager?.ManagerData.Items.OfType<TextureFilterBase>();
            if (filters == null)
                return false;

            foreach (var candidate in filters)
            {
                if (ReferenceEquals(candidate, filter))
                    return true;

                var sources = candidate.TextureSelectors.SelectMany(selector => selector.ManagerData.Items.OfType<ITextureSource>());
                if (sources.Any(source => Reaches(filter, source, visited)))
                    return true;
            }

            return false;
        }
    }
}
