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
    [FilterCategory(FilterCategory.Rendering)]
    public partial class Shadow : TextureFilterBase
    {
        public Shadow(PrefabService prefabService,
                      ModulatableValue<float> opacity,
                      GenericValue<string> color,
                      ModulatableValue<float> offset,
                      ModulatableValue<float> angle,
                      ModulatableValue<float> radius,
                      ModulatableValue<int> samples,
                      ModulatableValue<float> mip,
                      ModulatableValue<float> extension,
                      Blend blend,
                      Transform2D transform2D,
                      GenericValue<SampleMode> sampleMode,
                      SamplerState samplerState,
                      ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Color = color;
            Samples = samples;
            Bindables = new List<ModulatableValue<float>> { opacity, offset, angle, radius, mip, extension };
            BindableIntegers = new() { Samples };
            Colors = new() { Color.Labeled(nameof(Color)) };
            Opacity.Labeled(nameof(Opacity));
            Offset.Labeled(nameof(Offset));
            Angle.Labeled(nameof(Angle));
            Radius.Labeled(nameof(Radius));
            Samples.Labeled(nameof(Samples));
            Mip.Labeled(nameof(Mip));
            Extension.Labeled(nameof(Extension));
        }

        public ModulatableValue<float> Opacity => Bindables[0];
        public GenericValue<string> Color { get; set; }
        public ModulatableValue<float> Offset => Bindables[1];
        public ModulatableValue<float> Angle => Bindables[2];
        public ModulatableValue<float> Radius => Bindables[3];
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Mip => Bindables[4];
        public ModulatableValue<float> Extension => Bindables[5];

        [ObservableProperty]
        private bool blurIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new ShadowModel
            {
                Opacity = (ModulatableValueModel<float>)Opacity.ToModel(),
                Color = (GenericValueModel<string>)Color.ToModel(),
                Offset = (ModulatableValueModel<float>)Offset.ToModel(),
                Angle = (ModulatableValueModel<float>)Angle.ToModel(),
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Samples = (ModulatableValueModel<int>)Samples.ToModel(),
                Mip = (ModulatableValueModel<float>)Mip.ToModel(),
                Extension = (ModulatableValueModel<float>)Extension.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ShadowModel)model;
            LoadBaseModel(m);
            Opacity.FromModel(m.Opacity);
            Color.FromModel(m.Color);
            Offset.FromModel(m.Offset);
            Angle.FromModel(m.Angle);
            Radius.FromModel(m.Radius);
            Samples.FromModel(m.Samples);
            Mip.FromModel(m.Mip);
            Extension.FromModel(m.Extension);
        }
    }
}
