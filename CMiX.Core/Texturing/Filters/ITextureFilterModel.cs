// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Filters
{
    // The fields that every filter model shares, so TextureFilterBase reads and writes them.
    public interface ITextureFilterModel
    {
        Guid ID { get; set; }
        PrefabServiceModel PrefabService { get; set; }
        BlendModel Blend { get; set; }
        // The name of the preset that the filter was applied from. Null when there is none.
        string PresetName { get; set; }
        PrefabManagerModel ModulatorManager { get; set; }
    }
}
