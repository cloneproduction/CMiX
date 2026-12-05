// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Filters
{
    public record DisplaceModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabManagerModel TextureSelector { get; set; } = new();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableVector2Model Offset { get; set; } = ModulatableVector2Model.Of(0.5f, 0.5f);
        public ModulatableVector2Model OffsetScale { get; set; } = ModulatableVector2Model.Of(0.1f, 0.1f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
