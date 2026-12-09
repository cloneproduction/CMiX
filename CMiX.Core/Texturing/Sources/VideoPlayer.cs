// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Sources
{
    public class VideoPlayer : TextureSourceBase, IAssetTextureSource
    {
        public VideoPlayer(PrefabService prefabService,
                           PrefabManager textureModifierManager,
                           ModulatorHost modulators,
                           Integer2 resolution,
                           GenericValue<bool> useCompositionResolution,
                           ModulatableValue<int> seekTarget,
                           ModulatableValue<bool> playing,
                           ModulatableValue<bool> doSeek,
                           AssetSelector assetSelector)
            : base(prefabService, textureModifierManager, modulators, useCompositionResolution)
        {
            Resolution = resolution;
            SeekTarget = seekTarget;
            Playing = playing;
            DoSeek = doSeek;
            DoSeek.IsMomentary = true;
            AssetSelector = assetSelector;

            Modulators.Add(Playing, SeekTarget, DoSeek);
            DoSeek.Labeled(nameof(DoSeek));
            SeekTarget.Labeled(nameof(SeekTarget));
            Playing.Labeled(nameof(Playing));
        }

        public ModulatableValue<bool> DoSeek { get; set; }
        public ModulatableValue<int> SeekTarget { get; set; }
        public ModulatableValue<bool> Playing { get; set; }
        public AssetSelector AssetSelector { get; set; }
        public Integer2 Resolution { get; set; }

        public override IControlModel ToModel()
        {
            var model = new VideoPlayerModel
            {
                DoSeek = (ModulatableValueModel<bool>)DoSeek.ToModel(),
                SeekTarget = (ModulatableValueModel<int>)SeekTarget.ToModel(),
                Playing = (ModulatableValueModel<bool>)Playing.ToModel(),
                AssetSelector = (AssetSelectorModel)AssetSelector.ToModel(),
                Resolution = (Integer2Model)Resolution.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (VideoPlayerModel)model;
            LoadBaseModel(m);
            DoSeek.FromModel(m.DoSeek);
            SeekTarget.FromModel(m.SeekTarget);
            Playing.FromModel(m.Playing);
            AssetSelector.FromModel(m.AssetSelector);
            Resolution.FromModel(m.Resolution);
        }
    }
}
