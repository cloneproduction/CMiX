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
    public class BackgroundSubtraction : TextureFilterBase
    {
        public BackgroundSubtraction(PartFactory parts) : base(parts)
        {
            BackgroundSelector = parts.Make<PrefabManager>();
            BackgroundSpace = parts.Value<TextureSpace>().Labeled(nameof(BackgroundSpace));
            Threshold = parts.Modulatable<float>().Labeled(nameof(Threshold));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));
            Invert = parts.Modulatable<float>().Labeled(nameof(Invert));

            // The order of the shader pins.
            Bindables = new() { Threshold, Softness, Invert };

            RefuseLoops();
        }

        // The empty scene, Input 2 of the node.
        public PrefabManager BackgroundSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { BackgroundSelector };

        public GenericValue<TextureSpace> BackgroundSpace { get; set; }
        public ModulatableValue<float> Threshold { get; }
        public ModulatableValue<float> Softness { get; }
        public ModulatableValue<float> Invert { get; }
    }
}
