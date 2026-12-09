// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class Dither : TextureFilterBase
    {
        public Dither(PrefabService prefabService,
                      ModulatableValue<float> levels,
                      ModulatableValue<float> bias,
                      ModulatableValue<float> dither,
                      ModulatableValue<float> ditherNoise,
                      ModulatableVector2 offset,
                      ModulatableValue<float> softness,
                      Blend blend,
                      Transform2D transform2D,
                      GenericValue<SampleMode> sampleMode,
                      SamplerState samplerState,
                      ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Offset = offset;
            Bindables = new List<ModulatableValue<float>> { levels, bias, dither, ditherNoise, softness, offset.X, offset.Y };
            Levels.Labeled(nameof(Levels));
            Bias.Labeled(nameof(Bias));
            DitherAmount.Labeled(nameof(DitherAmount));
            DitherNoise.Labeled(nameof(DitherNoise));
            Softness.Labeled(nameof(Softness));
            Offset.Labeled(nameof(Offset));
        }

        public ModulatableValue<float> Levels => Bindables[0];
        public ModulatableValue<float> Bias => Bindables[1];
        // The pin Dither has the name of the type, so the property carries one more word.
        public ModulatableValue<float> DitherAmount => Bindables[2];
        public ModulatableValue<float> DitherNoise => Bindables[3];
        public ModulatableValue<float> Softness => Bindables[4];
        public ModulatableVector2 Offset { get; }

        public override IControlModel ToModel()
        {
            var model = new DitherModel
            {
                Levels = (ModulatableValueModel<float>)Levels.ToModel(),
                Bias = (ModulatableValueModel<float>)Bias.ToModel(),
                Dither = (ModulatableValueModel<float>)DitherAmount.ToModel(),
                DitherNoise = (ModulatableValueModel<float>)DitherNoise.ToModel(),
                Offset = (ModulatableVector2Model)Offset.ToModel(),
                Softness = (ModulatableValueModel<float>)Softness.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (DitherModel)model;
            LoadBaseModel(m);
            Levels.FromModel(m.Levels);
            Bias.FromModel(m.Bias);
            DitherAmount.FromModel(m.Dither);
            DitherNoise.FromModel(m.DitherNoise);
            Offset.FromModel(m.Offset);
            Softness.FromModel(m.Softness);
        }
    }
}
