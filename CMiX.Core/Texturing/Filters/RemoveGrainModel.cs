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
    public record RemoveGrainModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 2.636f);
        public ModulatableValueModel<float> EdgeMip { get; set; } = ModulatableValueModel<float>.Of("Edge Mip", 1.0f);
        public ModulatableValueModel<float> Falloff { get; set; } = ModulatableValueModel<float>.Of("Falloff", 1.0f);
        public ModulatableValueModel<float> SharpEdges { get; set; } = ModulatableValueModel<float>.Of("Sharp Edges", 0.25f);
        public ModulatableValueModel<float> Balance { get; set; } = ModulatableValueModel<float>.Of("Balance", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
