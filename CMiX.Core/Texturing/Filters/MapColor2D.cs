// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class MapColor2D : TextureFilterBase
    {
        public MapColor2D(PartFactory parts) : base(parts)
        {
            MapTextureSelector = parts.Make<PrefabManager>();
            Mode = parts.Value<MapColor2DMode>().Labeled(nameof(Mode));
            Start = parts.Make<ModulatableVector2>().Labeled(nameof(Start));
            End = parts.Make<ModulatableVector2>().Labeled(nameof(End));
            Soften = parts.Modulatable<float>().Labeled(nameof(Soften));

            // The order of the shader pins.
            Bindables = new() { Soften, Start.X, Start.Y, End.X, End.Y };

            RefuseLoops();
        }

        // The color map, Input 2 of the node.
        public PrefabManager MapTextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { MapTextureSelector };

        public GenericValue<MapColor2DMode> Mode { get; set; }
        public ModulatableVector2 Start { get; }
        public ModulatableVector2 End { get; }
        public ModulatableValue<float> Soften { get; }
    }
}
