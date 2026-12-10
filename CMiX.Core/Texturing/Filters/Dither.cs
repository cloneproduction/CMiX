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
    public class Dither : TextureFilterBase, IHasParts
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

        IEnumerable<ControlPart> IHasParts.Parts => new[] { new ControlPart(nameof(DitherModel.Dither), DitherAmount) };

        public override IControlModel ToModel() => (DitherModel)base.ToModel() with
        {
            Dither = (ModulatableValueModel<float>)DitherAmount.ToModel()
        };

        public override void FromModel(IControlModel model)
        {
            base.FromModel(model);
            LoadDither(model);
        }

        public override void ApplyFrom(IControlModel model)
        {
            base.ApplyFrom(model);
            LoadDither(model);
        }

        private void LoadDither(IControlModel model) => DitherAmount.FromModel(((DitherModel)model).Dither);
    }
}
