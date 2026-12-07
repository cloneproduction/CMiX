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
    public record KaleidoscopeModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabManagerModel MapSelector { get; set; } = new();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<TextureSpace> MapSpace { get; set; } = new(TextureSpace.Tile);
        public ModulatableVector4Model MapFactors { get; set; } = ModulatableVector4Model.Of(-3.0f, 0.0f, 0.0f, 0.0f);
        public ModulatableVector2Model Center { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
        public ModulatableValueModel<float> Count { get; set; } = ModulatableValueModel<float>.Of("Count", 3.0f);
        public ModulatableValueModel<float> Rotation { get; set; } = ModulatableValueModel<float>.Of("Rotation", 0.0f);
        public ModulatableValueModel<float> Zoom { get; set; } = ModulatableValueModel<float>.Of("Zoom", -1.5f);
        public ModulatableValueModel<float> Iterations { get; set; } = ModulatableValueModel<float>.Of("Iterations", 5.0f);
        public ModulatableValueModel<float> IterationZoom { get; set; } = ModulatableValueModel<float>.Of("Iteration Zoom", 0.0f);
        public ModulatableValueModel<float> FoldRadius { get; set; } = ModulatableValueModel<float>.Of("Fold Radius", 0.889f);
        public ModulatableValueModel<float> CellRotation { get; set; } = ModulatableValueModel<float>.Of("Cell Rotation", 0.0f);
        public ModulatableVector2Model CellOffset { get; set; } = ModulatableVector2Model.Of(-1.778f, 1.0f);
        public ModulatableVector2Model CellScale { get; set; } = ModulatableVector2Model.Of(1.0f, 1.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
