// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public class SequencePlayer : TextureSourceBase, IAssetTextureSource
    {
        public SequencePlayer(PartFactory parts) : base(parts)
        {
            Resolution = parts.Make<Integer2>();
            SeekTarget = parts.Modulatable<int>().Labeled(nameof(SeekTarget));
            Playing = parts.Modulatable<bool>().Labeled(nameof(Playing));
            FPS = parts.Value<float>();
            Looping = parts.Modulatable<bool>().Labeled(nameof(Looping));
            DoSeek = parts.Modulatable<bool>().Labeled(nameof(DoSeek));
            DoSeek.IsMomentary = true;
            AssetSelector = parts.Make<AssetSelector>();

            Modulators.Add(Playing, Looping, SeekTarget, DoSeek);
        }

        public ModulatableValue<bool> DoSeek { get; set; }
        public ModulatableValue<int> SeekTarget { get; set; }
        public ModulatableValue<bool> Playing { get; set; }
        public GenericValue<float> FPS { get; set; }
        public ModulatableValue<bool> Looping { get; set; }
        public AssetSelector AssetSelector { get; set; }
        public Integer2 Resolution { get; set; }
    }
}
