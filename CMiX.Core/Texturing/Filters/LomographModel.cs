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
    public record LomographModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<LomographKind> Kind { get; set; } = new(LomographKind.Shape1);
        public ModulatableValueModel<float> Effect { get; set; } = ModulatableValueModel<float>.Of("Effect", 1.0f);
        public ModulatableValueModel<float> Color { get; set; } = ModulatableValueModel<float>.Of("Color", 0.6f);
        public ModulatableValueModel<float> Contrast { get; set; } = ModulatableValueModel<float>.Of("Contrast", 0.5f);
        public ModulatableValueModel<float> Level { get; set; } = ModulatableValueModel<float>.Of("Level", 0.5f);
        public ModulatableValueModel<float> VignetteStart { get; set; } = ModulatableValueModel<float>.Of("Vignette Start", 0.1f);
        public ModulatableValueModel<float> VignetteAmount { get; set; } = ModulatableValueModel<float>.Of("Vignette Amount", 0.25f);
        public ModulatableValueModel<float> VignetteDodge { get; set; } = ModulatableValueModel<float>.Of("Vignette Dodge", 0.1f);
        public GenericValueModel<int> Iterations { get; set; } = new(4);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
