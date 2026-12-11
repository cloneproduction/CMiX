// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class ColorEncoderLUTZ : TextureFilterBase
    {
        public ColorEncoderLUTZ(PartFactory parts) : base(parts)
        {
            LutSelector = parts.Make<PrefabManager>();
            Size = parts.Modulatable<float>().Labeled(nameof(Size));

            // The order of the shader pins.
            Bindables = new() { Size };

            RefuseLoops();
        }

        // The lookup table, Input 2 of the node.
        public PrefabManager LutSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { LutSelector };

        public ModulatableValue<float> Size { get; }
    }
}
