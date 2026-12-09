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
    public class ConvertColor : TextureFilterBase
    {
        public ConvertColor(PrefabService prefabService,
                            GenericValue<ColorSpace> from,
                            GenericValue<ColorSpace> to,
                            Blend blend,
                            Transform2D transform2D,
                            GenericValue<SampleMode> sampleMode,
                            SamplerState samplerState,
                            ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            From = from;
            To = to;
            Integers = new() { new EnumPin<ColorSpace>(From.Labeled(nameof(From))), new EnumPin<ColorSpace>(To.Labeled(nameof(To))) };
        }

        public GenericValue<ColorSpace> From { get; set; }
        public GenericValue<ColorSpace> To { get; set; }

        public override IControlModel ToModel()
        {
            var model = new ConvertColorModel
            {
                From = (GenericValueModel<ColorSpace>)From.ToModel(),
                To = (GenericValueModel<ColorSpace>)To.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ConvertColorModel)model;
            LoadBaseModel(m);
            From.FromModel(m.From);
            To.FromModel(m.To);
        }
    }
}
