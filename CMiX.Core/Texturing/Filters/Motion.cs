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
    [FilterCategory(FilterCategory.Blur)]
    public partial class Motion : TextureFilterBase
    {
        public Motion(PrefabService prefabService,
                      ModulatableValue<float> length,
                      ModulatableValue<float> angle,
                      ModulatableValue<float> zoom,
                      ModulatableValue<float> spin,
                      ModulatableValue<float> flow,
                      PrefabManager flowMapSelector,
                      GenericValue<TextureSpace> flowSpace,
                      ModulatableValue<float> flowNeutral,
                      ModulatableVector2 center,
                      ModulatableValue<int> samples,
                      ModulatableValue<float> mip,
                      ModulatableValue<float> spread,
                      ModulatableValue<float> softness,
                      Blend blend,
                      Transform2D transform2D,
                      GenericValue<SampleMode> sampleMode,
                      SamplerState samplerState,
                      ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            FlowMapSelector = flowMapSelector;
            FlowSpace = flowSpace;
            Center = center;
            Samples = samples;
            Bindables = new List<ModulatableValue<float>> { length, angle, zoom, spin, flow, flowNeutral, mip, spread, softness, center.X, center.Y };
            BindableIntegers = new() { Samples };
            Integers = new() { new EnumPin<TextureSpace>(FlowSpace.Labeled(nameof(FlowSpace))) };
            RefuseLoops();
            Length.Labeled(nameof(Length));
            Angle.Labeled(nameof(Angle));
            Zoom.Labeled(nameof(Zoom));
            Spin.Labeled(nameof(Spin));
            Flow.Labeled(nameof(Flow));
            FlowNeutral.Labeled(nameof(FlowNeutral));
            Center.Labeled(nameof(Center));
            Samples.Labeled(nameof(Samples));
            Mip.Labeled(nameof(Mip));
            Spread.Labeled(nameof(Spread));
            Softness.Labeled(nameof(Softness));
        }

        public ModulatableValue<float> Length => Bindables[0];
        public ModulatableValue<float> Angle => Bindables[1];
        public ModulatableValue<float> Zoom => Bindables[2];
        public ModulatableValue<float> Spin => Bindables[3];
        public ModulatableValue<float> Flow => Bindables[4];

        // The flow map, Input 2 of the node.
        public PrefabManager FlowMapSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { FlowMapSelector };

        public GenericValue<TextureSpace> FlowSpace { get; set; }
        public ModulatableValue<float> FlowNeutral => Bindables[5];
        public ModulatableVector2 Center { get; }
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Mip => Bindables[6];
        public ModulatableValue<float> Spread => Bindables[7];
        public ModulatableValue<float> Softness => Bindables[8];

        [ObservableProperty]
        private bool flowIsExpanded;

        [ObservableProperty]
        private bool fineIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new MotionModel
            {
                FlowMapSelector = (PrefabManagerModel)FlowMapSelector.ToModel(),
                Length = (ModulatableValueModel<float>)Length.ToModel(),
                Angle = (ModulatableValueModel<float>)Angle.ToModel(),
                Zoom = (ModulatableValueModel<float>)Zoom.ToModel(),
                Spin = (ModulatableValueModel<float>)Spin.ToModel(),
                Flow = (ModulatableValueModel<float>)Flow.ToModel(),
                FlowSpace = (GenericValueModel<TextureSpace>)FlowSpace.ToModel(),
                FlowNeutral = (ModulatableValueModel<float>)FlowNeutral.ToModel(),
                Center = (ModulatableVector2Model)Center.ToModel(),
                Samples = (ModulatableValueModel<int>)Samples.ToModel(),
                Mip = (ModulatableValueModel<float>)Mip.ToModel(),
                Spread = (ModulatableValueModel<float>)Spread.ToModel(),
                Softness = (ModulatableValueModel<float>)Softness.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (MotionModel)model;
            LoadBaseModel(m);
            Length.FromModel(m.Length);
            Angle.FromModel(m.Angle);
            Zoom.FromModel(m.Zoom);
            Spin.FromModel(m.Spin);
            Flow.FromModel(m.Flow);
            FlowSpace.FromModel(m.FlowSpace);
            FlowNeutral.FromModel(m.FlowNeutral);
            Center.FromModel(m.Center);
            Samples.FromModel(m.Samples);
            Mip.FromModel(m.Mip);
            Spread.FromModel(m.Spread);
            Softness.FromModel(m.Softness);

            FlowMapSelector.LoadFrom(m.FlowMapSelector);
        }
    }
}
