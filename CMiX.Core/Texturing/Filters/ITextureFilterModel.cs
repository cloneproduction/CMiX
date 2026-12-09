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
    // The fields that every filter model shares, so TextureFilterBase reads and writes them.
    public interface ITextureFilterModel
    {
        Guid ID { get; set; }
        PrefabServiceModel PrefabService { get; set; }
        BlendModel Blend { get; set; }
        Transform2DModel Transform2D { get; set; }
        GenericValueModel<SampleMode> SampleMode { get; set; }
        SamplerStateModel SamplerState { get; set; }
        // The name of the preset that the filter was applied from. Null when there is none.
        string PresetName { get; set; }
        PrefabManagerModel ModulatorManager { get; set; }

        // The models of the texture selectors, in the order of TextureFilterBase.TextureSelectors. A method, so JSON and MessagePack do not write it.
        IEnumerable<PrefabManagerModel> TextureSelectors();
    }
}
