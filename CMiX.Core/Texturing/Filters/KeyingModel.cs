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
    public record KeyingModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<string> KeyColor { get; set; } = new("#FF40D169");
        public ModulatableValueModel<float> LumaWeight { get; set; } = ModulatableValueModel<float>.Of("Luma Weight", 0.0f);
        public ModulatableValueModel<float> Low { get; set; } = ModulatableValueModel<float>.Of("Low", 0.0f);
        public ModulatableValueModel<float> High { get; set; } = ModulatableValueModel<float>.Of("High", 0.003f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of("Softness", 0.057f);
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of("Invert", 0.0f);
        public ModulatableValueModel<float> Despill { get; set; } = ModulatableValueModel<float>.Of("Despill", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
