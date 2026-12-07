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
    public record ColorMatrixModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<ColorSpace> Space { get; set; } = new(ColorSpace.RGB);
        public ModulatableVector4Model Row0 { get; set; } = ModulatableVector4Model.Of(1.0f, 0.0f, 0.0f, 0.0f);
        public ModulatableVector4Model Row1 { get; set; } = ModulatableVector4Model.Of(0.0f, 1.0f, 0.0f, 0.0f);
        public ModulatableVector4Model Row2 { get; set; } = ModulatableVector4Model.Of(0.0f, 0.0f, 1.0f, 0.0f);
        public ModulatableVector4Model Row3 { get; set; } = ModulatableVector4Model.Of(0.0f, 0.0f, 0.0f, 1.0f);
        public ModulatableVector4Model Offset { get; set; } = ModulatableVector4Model.Of(0.0f, 0.0f, 0.0f, 0.0f);
        public ModulatableValueModel<float> Clip { get; set; } = ModulatableValueModel<float>.Of("Clip", 1.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
