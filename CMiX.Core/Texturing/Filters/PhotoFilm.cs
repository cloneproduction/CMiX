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

        public override IControlModel ToModel()
        {
            var model = new PhotoFilmModel
            {
                ColorA = (GenericValueModel<string>)ColorA.ToModel(),
                ColorB = (GenericValueModel<string>)ColorB.ToModel(),
                Brightness = (ModulatableValueModel<float>)Brightness.ToModel(),
                Chroma = (ModulatableValueModel<float>)Chroma.ToModel(),
                ChromaGamma = (ModulatableValueModel<float>)ChromaGamma.ToModel(),
                Gamma = (ModulatableValueModel<float>)Gamma.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (PhotoFilmModel)model;
            LoadBaseModel(m);
            ColorA.FromModel(m.ColorA);
            ColorB.FromModel(m.ColorB);
            Brightness.FromModel(m.Brightness);
            Chroma.FromModel(m.Chroma);
            ChromaGamma.FromModel(m.ChromaGamma);
            Gamma.FromModel(m.Gamma);
        }
    }
}
