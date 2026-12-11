// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blur)]
    public partial class Motion : TextureFilterBase
    {
        public Motion(PartFactory parts) : base(parts)
        {
            Length = parts.Modulatable<float>().Labeled(nameof(Length));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));
            Zoom = parts.Modulatable<float>().Labeled(nameof(Zoom));
            Spin = parts.Modulatable<float>().Labeled(nameof(Spin));
            Flow = parts.Modulatable<float>().Labeled(nameof(Flow));
            FlowMapSelector = parts.Make<PrefabManager>();
            FlowSpace = parts.Value<TextureSpace>().Labeled(nameof(FlowSpace));
            FlowNeutral = parts.Modulatable<float>().Labeled(nameof(FlowNeutral));
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Samples = parts.Modulatable<int>().Labeled(nameof(Samples));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));
            Spread = parts.Modulatable<float>().Labeled(nameof(Spread));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));

            // The order of the shader pins.
            Bindables = new() { Length, Angle, Zoom, Spin, Flow, FlowNeutral, Mip, Spread, Softness, Center.X, Center.Y };
            BindableIntegers = new() { Samples };

            RefuseLoops();
        }

        public ModulatableValue<float> Length { get; }
        public ModulatableValue<float> Angle { get; }
        public ModulatableValue<float> Zoom { get; }
        public ModulatableValue<float> Spin { get; }
        public ModulatableValue<float> Flow { get; }

        // The flow map, Input 2 of the node.
        public PrefabManager FlowMapSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { FlowMapSelector };

        public GenericValue<TextureSpace> FlowSpace { get; set; }
        public ModulatableValue<float> FlowNeutral { get; }
        public ModulatableVector2 Center { get; }
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Mip { get; }
        public ModulatableValue<float> Spread { get; }
        public ModulatableValue<float> Softness { get; }

        [ObservableProperty]
        private bool flowIsExpanded;

        [ObservableProperty]
        private bool fineIsExpanded;
    }
}
