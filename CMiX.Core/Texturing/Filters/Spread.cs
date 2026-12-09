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
    [FilterCategory(FilterCategory.Blur)]
    public partial class Spread : TextureFilterBase
    {
        public Spread(PrefabService prefabService,
                      ModulatableValue<float> width,
                      ModulatableValue<int> count,
                      ModulatableValue<float> curve,
                      ModulatableValue<float> angle,
                      ModulatableValue<float> jitter,
                      ModulatableValue<int> seed,
                      GenericValue<BlendMode> tapBlend,
                      ModulatableValue<float> fade,
                      ModulatableValue<float> mip,
                      Blend blend,
                      Transform2D transform2D,
                      GenericValue<SampleMode> sampleMode,
                      SamplerState samplerState,
                      ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Count = count;
            Seed = seed;
            TapBlend = tapBlend;
            Bindables = new List<ModulatableValue<float>> { width, curve, angle, jitter, fade, mip };
            BindableIntegers = new() { Count, Seed };
            Integers = new() { new EnumPin<BlendMode>(TapBlend.Labeled(nameof(TapBlend))) };
            Width.Labeled(nameof(Width));
            Count.Labeled(nameof(Count));
            Curve.Labeled(nameof(Curve));
            Angle.Labeled(nameof(Angle));
            Jitter.Labeled(nameof(Jitter));
            Seed.Labeled(nameof(Seed));
            Fade.Labeled(nameof(Fade));
            Mip.Labeled(nameof(Mip));
        }

        public ModulatableValue<float> Width => Bindables[0];
        public ModulatableValue<int> Count { get; set; }
        public ModulatableValue<float> Curve => Bindables[1];
        public ModulatableValue<float> Angle => Bindables[2];
        public ModulatableValue<float> Jitter => Bindables[3];
        public ModulatableValue<int> Seed { get; set; }
        public GenericValue<BlendMode> TapBlend { get; set; }
        public ModulatableValue<float> Fade => Bindables[4];
        public ModulatableValue<float> Mip => Bindables[5];

        [ObservableProperty]
        private bool fineIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new SpreadModel
            {
                Width = (ModulatableValueModel<float>)Width.ToModel(),
                Count = (ModulatableValueModel<int>)Count.ToModel(),
                Curve = (ModulatableValueModel<float>)Curve.ToModel(),
                Angle = (ModulatableValueModel<float>)Angle.ToModel(),
                Jitter = (ModulatableValueModel<float>)Jitter.ToModel(),
                Seed = (ModulatableValueModel<int>)Seed.ToModel(),
                TapBlend = (GenericValueModel<BlendMode>)TapBlend.ToModel(),
                Fade = (ModulatableValueModel<float>)Fade.ToModel(),
                Mip = (ModulatableValueModel<float>)Mip.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (SpreadModel)model;
            LoadBaseModel(m);
            Width.FromModel(m.Width);
            Count.FromModel(m.Count);
            Curve.FromModel(m.Curve);
            Angle.FromModel(m.Angle);
            Jitter.FromModel(m.Jitter);
            Seed.FromModel(m.Seed);
            TapBlend.FromModel(m.TapBlend);
            Fade.FromModel(m.Fade);
            Mip.FromModel(m.Mip);
        }
    }
}
