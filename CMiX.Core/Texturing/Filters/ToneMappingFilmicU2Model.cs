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
    public record ToneMappingFilmicU2Model : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Exposure { get; set; } = ModulatableValueModel<float>.Of("Exposure", 1.0f);
        public ModulatableValueModel<float> KeyValue { get; set; } = ModulatableValueModel<float>.Of("Key Value", 1.0f);
        public ModulatableValueModel<float> AverageLuminance { get; set; } = ModulatableValueModel<float>.Of("Average Luminance", 1.0f);
        public ModulatableValueModel<float> ShoulderStrength { get; set; } = ModulatableValueModel<float>.Of("Shoulder Strength", 0.15f);
        public ModulatableValueModel<float> LinearStrength { get; set; } = ModulatableValueModel<float>.Of("Linear Strength", 0.5f);
        public ModulatableValueModel<float> LinearAngle { get; set; } = ModulatableValueModel<float>.Of("Linear Angle", 0.1f);
        public ModulatableValueModel<float> ToeStrength { get; set; } = ModulatableValueModel<float>.Of("Toe Strength", 0.2f);
        public ModulatableValueModel<float> ToeNumerator { get; set; } = ModulatableValueModel<float>.Of("Toe Numerator", 0.02f);
        public ModulatableValueModel<float> ToeDenominator { get; set; } = ModulatableValueModel<float>.Of("Toe Denominator", 0.3f);
        public ModulatableValueModel<float> LinearWhite { get; set; } = ModulatableValueModel<float>.Of("Linear White", 11.2f);
        public ModulatableValueModel<float> MaxValue { get; set; } = ModulatableValueModel<float>.Of("Max Value", 1.25f);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
