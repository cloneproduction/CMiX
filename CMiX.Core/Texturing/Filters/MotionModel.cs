// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record MotionModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabManagerModel FlowMapSelector { get; set; } = new();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Length { get; set; } = ModulatableValueModel<float>.Of("Length", 0.2222f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of("Angle", 0.0f);
        public ModulatableValueModel<float> Zoom { get; set; } = ModulatableValueModel<float>.Of("Zoom", 0.0f);
        public ModulatableValueModel<float> Spin { get; set; } = ModulatableValueModel<float>.Of("Spin", 0.0f);
        public ModulatableValueModel<float> Flow { get; set; } = ModulatableValueModel<float>.Of("Flow", 0.0f);
        public GenericValueModel<TextureSpace> FlowSpace { get; set; } = new(TextureSpace.Tile);
        public ModulatableValueModel<float> FlowNeutral { get; set; } = ModulatableValueModel<float>.Of("Flow Neutral", 0.50196f);
        public ModulatableVector2Model Center { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public GenericValueModel<int> Samples { get; set; } = new(16);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 0.0f);
        public ModulatableValueModel<float> Spread { get; set; } = ModulatableValueModel<float>.Of("Spread", 0.21875f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of("Softness", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
