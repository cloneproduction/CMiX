// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Filters
{
    public record HSCBModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Hue { get; set; } = ModulatableValueModel<float>.Of("Hue", 0.0f);
        public ModulatableValueModel<float> Saturation { get; set; } = ModulatableValueModel<float>.Of("Saturation", 1.0f);
        public ModulatableValueModel<float> Contrast { get; set; } = ModulatableValueModel<float>.Of("Contrast", 0.0f);
        public ModulatableValueModel<float> Brightness { get; set; } = ModulatableValueModel<float>.Of("Brightness", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
