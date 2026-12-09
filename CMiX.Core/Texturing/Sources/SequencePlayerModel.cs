// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Sources
{
    public record SequencePlayerModel : IPrefabModel, ITextureSourceModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public ModulatableValueModel<bool> DoSeek { get; set; } = ModulatableValueModel<bool>.Of(false);
        public PrefabServiceModel PrefabService { get; set; } = new();
        public ModulatableValueModel<int> SeekTarget { get; set; } = ModulatableValueModel<int>.Of(0);
        public ModulatableValueModel<bool> Playing { get; set; } = ModulatableValueModel<bool>.Of(true);
        public GenericValueModel<float> FPS { get; set; } = new(60f);
        public ModulatableValueModel<bool> Looping { get; set; } = ModulatableValueModel<bool>.Of(true);
        public AssetSelectorModel AssetSelector { get; set; } = new();
        public Integer2Model Resolution { get; set; } = new(1920, 1080);
        public GenericValueModel<bool> UseCompositionResolution { get; set; } = new(false);
        public PrefabManagerModel TextureModifierManager { get; set; } = new();
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
