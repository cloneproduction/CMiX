// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record ThresholdModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public GenericValueModel<Read> Read { get; set; } = new(Shaders.Read.Luma);
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Low { get; set; } = ModulatableValueModel<float>.Of("Low", 0.5f);
        public ModulatableValueModel<float> High { get; set; } = ModulatableValueModel<float>.Of("High", 2.0f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of("Softness", 0.02f);
        public ModulatableValueModel<float> Blur { get; set; } = ModulatableValueModel<float>.Of("Blur", 0.0f);
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of("Invert", 0.0f);
        public GenericValueModel<Ramp> Ramp { get; set; } = new(Colors.Ramp.Default());
        public ModulatableValueModel<float> Cycles { get; set; } = ModulatableValueModel<float>.Of("Cycles", 1.0f);
        public ModulatableValueModel<float> Phase { get; set; } = ModulatableValueModel<float>.Of("Phase", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
