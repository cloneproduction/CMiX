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
    public record MosaicModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> CellWidth { get; set; } = ModulatableValueModel<float>.Of("Cell Width", 32.0f);
        public ModulatableValueModel<float> CellHeight { get; set; } = ModulatableValueModel<float>.Of("Cell Height", 32.0f);
        public ModulatableValueModel<float> Stagger { get; set; } = ModulatableValueModel<float>.Of("Stagger", 0.0f);
        public ModulatableValueModel<float> GridAngle { get; set; } = ModulatableValueModel<float>.Of("Grid Angle", 0.0f);
        public ModulatableValueModel<float> Sides { get; set; } = ModulatableValueModel<float>.Of("Sides", 4.0f);
        public ModulatableValueModel<float> Roundness { get; set; } = ModulatableValueModel<float>.Of("Roundness", 0.0f);
        public ModulatableValueModel<float> Star { get; set; } = ModulatableValueModel<float>.Of("Star", 0.0f);
        public ModulatableValueModel<float> ShapeStretch { get; set; } = ModulatableValueModel<float>.Of("Shape Stretch", 0.0f);
        public ModulatableValueModel<float> ShapeAngle { get; set; } = ModulatableValueModel<float>.Of("Shape Angle", 0.0f);
        public ModulatableValueModel<float> ShapeSize { get; set; } = ModulatableValueModel<float>.Of("Shape Size", 1.0f);
        public ModulatableValueModel<float> Edge { get; set; } = ModulatableValueModel<float>.Of("Edge", 1.0f);
        public ModulatableValueModel<float> EdgeGlow { get; set; } = ModulatableValueModel<float>.Of("Edge Glow", 0.0f);
        public GenericValueModel<Read> SizeBy { get; set; } = new(Shaders.Read.Luma);
        public ModulatableValueModel<float> SizeResponse { get; set; } = ModulatableValueModel<float>.Of("Size Response", 0.0f);
        public GenericValueModel<string> Background { get; set; } = new("#00000000");
        public ModulatableValueModel<float> Flatten { get; set; } = ModulatableValueModel<float>.Of("Flatten", 1.0f);
        public ModulatableValueModel<float> Jitter { get; set; } = ModulatableValueModel<float>.Of("Jitter", 0.0f);
        public ModulatableValueModel<float> Repeat { get; set; } = ModulatableValueModel<float>.Of("Repeat", 0.0f);
        public ModulatableValueModel<float> Mirror { get; set; } = ModulatableValueModel<float>.Of("Mirror", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
