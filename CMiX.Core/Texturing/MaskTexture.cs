// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing
{
    public partial class MaskTexture : ControlBase, ITexture
    {
        public MaskTexture(PartFactory parts)
        {
            TextureManager = parts.Make<PrefabManager>();
            Transform2D = parts.Make<Transform2D>();
            SamplerState = parts.Make<SamplerState>();
            Invert = parts.Value<bool>();
            MaskChannel = parts.Value<MaskChannel>();
            IsEnabled = parts.Value<bool>();
        }

        public PrefabManager TextureManager { get; set; }
        public Transform2D Transform2D { get; set; }
        public SamplerState SamplerState { get; set; }
        public GenericValue<bool> IsEnabled { get; set; }
        public GenericValue<MaskChannel> MaskChannel { get; set; }
        public GenericValue<bool> Invert { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;

        [ObservableProperty]
        private bool transformIsExpanded = true;
    }
}
