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
    public class ConvertColorSpace : TextureFilterBase
    {
        public ConvertColorSpace(PrefabService prefabService,
                                 GenericValue<ConvertColorSpaceMode> mode,
                                 GenericValue<TransferCurve> curve,
                                 ModulatableValue<float> gamma,
                                 Blend blend,
                                 Transform2D transform2D,
                                 GenericValue<SampleMode> sampleMode,
                                 SamplerState samplerState,
                                 ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Mode = mode;
            Curve = curve;
            Bindables = new List<ModulatableValue<float>> { gamma };
            Integers = new() { new EnumPin<ConvertColorSpaceMode>(Mode.Labeled(nameof(Mode))), new EnumPin<TransferCurve>(Curve.Labeled(nameof(Curve))) };
            Gamma.Labeled(nameof(Gamma));
        }

        public GenericValue<ConvertColorSpaceMode> Mode { get; set; }
        public GenericValue<TransferCurve> Curve { get; set; }
        public ModulatableValue<float> Gamma => Bindables[0];

        public override IControlModel ToModel()
        {
            var model = new ConvertColorSpaceModel
            {
                Mode = (GenericValueModel<ConvertColorSpaceMode>)Mode.ToModel(),
                Curve = (GenericValueModel<TransferCurve>)Curve.ToModel(),
                Gamma = (ModulatableValueModel<float>)Gamma.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ConvertColorSpaceModel)model;
            LoadBaseModel(m);
            Mode.FromModel(m.Mode);
            Curve.FromModel(m.Curve);
            Gamma.FromModel(m.Gamma);
        }
    }
}
