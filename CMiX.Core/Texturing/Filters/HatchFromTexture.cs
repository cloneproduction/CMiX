// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public class HatchFromTexture : TextureFilterBase
    {
        public HatchFromTexture(PartFactory parts) : base(parts)
        {
            HatchSelector = parts.Make<PrefabManager>();
            Color = parts.Value<string>().Labeled(nameof(Color));
            Brightness = parts.Modulatable<float>().Labeled(nameof(Brightness));
            Size = parts.Modulatable<float>().Labeled(nameof(Size));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));

            // The order of the shader pins.
            Bindables = new() { Brightness, Size, Amount };
            Colors = new() { Color };

            RefuseLoops();
        }

        // The strokes of the dark, the middle and the light tones, Input 2 of the node.
        public PrefabManager HatchSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { HatchSelector };

        public GenericValue<string> Color { get; set; }
        public ModulatableValue<float> Brightness { get; }
        public ModulatableValue<float> Size { get; }
        public ModulatableValue<float> Amount { get; }
    }
}
