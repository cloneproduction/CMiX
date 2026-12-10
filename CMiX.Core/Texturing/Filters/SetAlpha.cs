// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class SetAlpha : TextureFilterBase
    {
        public SetAlpha(PrefabService prefabService,
                        PrefabManager textureSelector,
                        GenericValue<TextureSpace> alphaFromSpace,
                        GenericValue<Read> read,
                        ModulatableValue<float> invert,
                        ModulatableValue<float> opacity,
                        GenericValue<AlphaBlend> alphaBlend,
                        ModulatableValue<float> premultiply,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            TextureSelector = textureSelector;
            AlphaFromSpace = alphaFromSpace;
            Read = read;
            AlphaBlend = alphaBlend;
            Bindables = new List<ModulatableValue<float>> { invert, opacity, premultiply };
            AlphaFromSpace.Labeled(nameof(AlphaFromSpace));
            Read.Labeled(nameof(Read));
            AlphaBlend.Labeled(nameof(AlphaBlend));
            RefuseLoops();
            Invert.Labeled(nameof(Invert));
            Opacity.Labeled(nameof(Opacity));
            Premultiply.Labeled(nameof(Premultiply));
        }

        // The texture the alpha is read from, Input 2 of the node.
        public PrefabManager TextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { TextureSelector };

        public GenericValue<TextureSpace> AlphaFromSpace { get; set; }
        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Invert => Bindables[0];
        public ModulatableValue<float> Opacity => Bindables[1];
        public GenericValue<AlphaBlend> AlphaBlend { get; set; }
        public ModulatableValue<float> Premultiply => Bindables[2];

        [ObservableProperty]
        private bool alphaFromIsExpanded;
    }
}
