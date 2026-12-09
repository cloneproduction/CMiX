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
    public class ColorWaveShaper : TextureFilterBase
    {
        public ColorWaveShaper(PrefabService prefabService,
                               GenericValue<WaveShaperCurve> curve,
                               ModulatableVector4 frequency,
                               ModulatableVector4 phase,
                               ModulatableValue<float> grayscale,
                               ModulatableValue<float> shapeAlpha,
                               Blend blend,
                               Transform2D transform2D,
                               GenericValue<SampleMode> sampleMode,
                               SamplerState samplerState,
                               ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Curve = curve;
            Frequency = frequency;
            Phase = phase;
            Bindables = new List<ModulatableValue<float>>
            {
                grayscale, shapeAlpha,
                frequency.X, frequency.Y, frequency.Z, frequency.W,
                phase.X, phase.Y, phase.Z, phase.W
            };
            Integers = new() { new EnumPin<WaveShaperCurve>(Curve.Labeled(nameof(Curve))) };
            Frequency.Labeled(nameof(Frequency));
            Phase.Labeled(nameof(Phase));
            Grayscale.Labeled(nameof(Grayscale));
            ShapeAlpha.Labeled(nameof(ShapeAlpha));
        }

        public GenericValue<WaveShaperCurve> Curve { get; set; }
        public ModulatableVector4 Frequency { get; }
        public ModulatableVector4 Phase { get; }
        public ModulatableValue<float> Grayscale => Bindables[0];
        public ModulatableValue<float> ShapeAlpha => Bindables[1];

        public override IControlModel ToModel()
        {
            var model = new ColorWaveShaperModel
            {
                Curve = (GenericValueModel<WaveShaperCurve>)Curve.ToModel(),
                Frequency = (ModulatableVector4Model)Frequency.ToModel(),
                Phase = (ModulatableVector4Model)Phase.ToModel(),
                Grayscale = (ModulatableValueModel<float>)Grayscale.ToModel(),
                ShapeAlpha = (ModulatableValueModel<float>)ShapeAlpha.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ColorWaveShaperModel)model;
            LoadBaseModel(m);
            Curve.FromModel(m.Curve);
            Frequency.FromModel(m.Frequency);
            Phase.FromModel(m.Phase);
            Grayscale.FromModel(m.Grayscale);
            ShapeAlpha.FromModel(m.ShapeAlpha);
        }
    }
}
