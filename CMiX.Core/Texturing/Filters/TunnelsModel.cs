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
    public record TunnelsModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<TunnelKind> Kind { get; set; } = new(TunnelKind.Square);
        public ModulatableVector2Model Center { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of("Angle", 0.0f);
        public ModulatableValueModel<float> Distance { get; set; } = ModulatableValueModel<float>.Of("Distance", 0.5f);
        public ModulatableValueModel<float> Phase { get; set; } = ModulatableValueModel<float>.Of("Phase", 0.5f);
        public ModulatableValueModel<float> Offset { get; set; } = ModulatableValueModel<float>.Of("Offset", 0.0f);
        public ModulatableValueModel<float> FogDistance { get; set; } = ModulatableValueModel<float>.Of("Fog Distance", 0.5f);
        public GenericValueModel<string> FogColor { get; set; } = new("#00000000");
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
