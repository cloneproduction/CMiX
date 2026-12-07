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
    public record EdgeModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<EdgeMethod> Method { get; set; } = new(EdgeMethod.Sobel);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 1.0f);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 0.0f);
        public ModulatableValueModel<float> Gain { get; set; } = ModulatableValueModel<float>.Of("Gain", 4.0f);
        public ModulatableValueModel<float> Threshold { get; set; } = ModulatableValueModel<float>.Of("Threshold", 0.5f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of("Softness", 0.0f);
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of("Invert", 0.0f);
        public GenericValueModel<Ramp> Ramp { get; set; } = new(Colors.Ramp.Default());
        public ModulatableValueModel<float> Cycles { get; set; } = ModulatableValueModel<float>.Of("Cycles", 1.0f);
        public ModulatableValueModel<float> Phase { get; set; } = ModulatableValueModel<float>.Of("Phase", 0.0f);
        public ModulatableValueModel<float> Desaturate { get; set; } = ModulatableValueModel<float>.Of("Desaturate", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
