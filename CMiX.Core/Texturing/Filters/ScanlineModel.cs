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
    public record ScanlineModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
        public ModulatableValueModel<float> Brightness { get; set; } = ModulatableValueModel<float>.Of("Brightness", 1.0f);
        public ModulatableVector2Model Frequency { get; set; } = ModulatableVector2Model.Of(8.95f, 15.9f);
        public ModulatableVector2Model RedShift { get; set; } = ModulatableVector2Model.Of(-0.25f, -0.25f);
        public ModulatableVector2Model GreenShift { get; set; } = ModulatableVector2Model.Of(-0.25f, -0.25f);
        public ModulatableVector2Model BlueShift { get; set; } = ModulatableVector2Model.Of(-0.25f, -0.25f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
