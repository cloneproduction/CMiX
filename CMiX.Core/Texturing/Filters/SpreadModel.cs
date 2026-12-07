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
    public record SpreadModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Width { get; set; } = ModulatableValueModel<float>.Of("Width", 0.0f);
        public GenericValueModel<int> Count { get; set; } = new(1);
        public ModulatableValueModel<float> Curve { get; set; } = ModulatableValueModel<float>.Of("Curve", 1.0f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of("Angle", 0.0f);
        public ModulatableValueModel<float> Jitter { get; set; } = ModulatableValueModel<float>.Of("Jitter", 0.0f);
        public GenericValueModel<int> Seed { get; set; } = new(0);
        public GenericValueModel<BlendMode> TapBlend { get; set; } = new(Shaders.BlendMode.Normal);
        public ModulatableValueModel<float> Fade { get; set; } = ModulatableValueModel<float>.Of("Fade", 0.0f);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
