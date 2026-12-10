// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class PhotoFilm : TextureFilterBase
    {
        public PhotoFilm(PrefabService prefabService,
                         GenericValue<string> colorA,
                         GenericValue<string> colorB,
                         ModulatableValue<float> brightness,
                         ModulatableValue<float> chroma,
                         ModulatableValue<float> chromaGamma,
                         ModulatableValue<float> gamma,
                         Blend blend,
                         Transform2D transform2D,
                         GenericValue<SampleMode> sampleMode,
                         SamplerState samplerState,
                         ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            ColorA = colorA;
            ColorB = colorB;
            Bindables = new List<ModulatableValue<float>> { brightness, chroma, chromaGamma, gamma };
            Colors = new() { ColorA.Labeled(nameof(ColorA)), ColorB.Labeled(nameof(ColorB)) };
            Brightness.Labeled(nameof(Brightness));
            Chroma.Labeled(nameof(Chroma));
            ChromaGamma.Labeled(nameof(ChromaGamma));
            Gamma.Labeled(nameof(Gamma));
        }

        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
        public ModulatableValue<float> Brightness => Bindables[0];
        public ModulatableValue<float> Chroma => Bindables[1];
        public ModulatableValue<float> ChromaGamma => Bindables[2];
        public ModulatableValue<float> Gamma => Bindables[3];

        [ObservableProperty]
        private bool chromaIsExpanded;
    }
}
