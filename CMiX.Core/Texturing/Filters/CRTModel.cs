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
    public record CRTModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of("Size", 21.6f);
        public ModulatableValueModel<float> PixelSharpness { get; set; } = ModulatableValueModel<float>.Of("Pixel Sharpness", 3.0f);
        public ModulatableValueModel<float> LineSharpness { get; set; } = ModulatableValueModel<float>.Of("Line Sharpness", 8.0f);
        public ModulatableValueModel<float> MaskDark { get; set; } = ModulatableValueModel<float>.Of("Mask Dark", 0.5f);
        public ModulatableValueModel<float> MaskLight { get; set; } = ModulatableValueModel<float>.Of("Mask Light", 1.5f);
        public ModulatableVector2Model Warp { get; set; } = ModulatableVector2Model.Of(0.1f, 0.1f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
