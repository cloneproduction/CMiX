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
    public record MetallicaModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FF99FCF5");
        public GenericValueModel<string> ColorB { get; set; } = new("#FF916912");
        public ModulatableVector2Model Angle { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableVector2Model BumpAmount { get; set; } = ModulatableVector2Model.Of(1.0f, 1.0f);
        public ModulatableVector2Model BumpGamma { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableVector2Model Brightness { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Emboss { get; set; } = ModulatableValueModel<float>.Of("Emboss", 1.0f);
        public ModulatableValueModel<float> Shape { get; set; } = ModulatableValueModel<float>.Of("Shape", 0.0f);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 10.9f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
