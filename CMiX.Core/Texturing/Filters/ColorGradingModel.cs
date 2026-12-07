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
    public record ColorGradingModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Exposure { get; set; } = ModulatableValueModel<float>.Of("Exposure", 0.0f);
        public ModulatableValueModel<float> InLow { get; set; } = ModulatableValueModel<float>.Of("In Low", 0.0f);
        public ModulatableValueModel<float> InHigh { get; set; } = ModulatableValueModel<float>.Of("In High", 1.0f);
        public ModulatableValueModel<float> OutLow { get; set; } = ModulatableValueModel<float>.Of("Out Low", 0.0f);
        public ModulatableValueModel<float> OutHigh { get; set; } = ModulatableValueModel<float>.Of("Out High", 1.0f);
        public GenericValueModel<string> Lift { get; set; } = new("#FF808080");
        public GenericValueModel<string> Gamma { get; set; } = new("#FF808080");
        public GenericValueModel<string> Gain { get; set; } = new("#FF808080");
        public ModulatableValueModel<float> Contrast { get; set; } = ModulatableValueModel<float>.Of("Contrast", 0.0f);
        public ModulatableValueModel<float> Pivot { get; set; } = ModulatableValueModel<float>.Of("Pivot", 0.5f);
        public ModulatableValueModel<float> Saturation { get; set; } = ModulatableValueModel<float>.Of("Saturation", 1.0f);
        public GenericValueModel<string> Vibrance { get; set; } = new("#FF808080");
        public ModulatableValueModel<float> Hue { get; set; } = ModulatableValueModel<float>.Of("Hue", 0.0f);
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of("Invert", 0.0f);
        public ModulatableValueModel<float> Clip { get; set; } = ModulatableValueModel<float>.Of("Clip", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
