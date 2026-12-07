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
    public record UndistortOpenCVModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableVector2Model FocalLength { get; set; } = ModulatableVector2Model.Of(1920.0f, 1920.0f);
        public ModulatableVector2Model OpticalCenter { get; set; } = ModulatableVector2Model.Of(960.0f, 540.0f);
        public ModulatableVector3Model RadialCoefficients { get; set; } = ModulatableVector3Model.Of(0.0f, 0.0f, 0.0f);
        public ModulatableVector2Model TangentialCoefficients { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public GenericValueModel<PixelCenter> PixelCenter { get; set; } = new(Shaders.PixelCenter.Integer);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
