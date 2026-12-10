// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing
{
    public partial class MaskTexture : ControlBase, ITexture, IHasCompositionID, IMaskable
    {
        public MaskTexture(PrefabManager prefabManager,
                           Transform2D transform2D,
                           SamplerState samplerState,
                           GenericValue<bool> invert,
                           GenericValue<MaskChannel> maskChannel,
                           GenericValue<bool> isEnabled)
        {
            TextureManager = prefabManager;
            Transform2D = transform2D;
            SamplerState = samplerState;
            Invert = invert;
            MaskChannel = maskChannel;
            IsEnabled = isEnabled;
        }

        public PrefabManager TextureManager { get; set; }
        public Transform2D Transform2D { get; set; }
        public SamplerState SamplerState { get; set; }
        public GenericValue<bool> IsEnabled { get; set; }
        public GenericValue<MaskChannel> MaskChannel { get; set; }
        public GenericValue<bool> Invert { get; set; }

        private Guid _compositionID;
        public Guid CompositionID
        {
            get => _compositionID;
            set
            {
                _compositionID = value;
                TextureManager.CompositionID = value;
            }
        }

        [ObservableProperty]
        private bool isExpanded = true;

        [ObservableProperty]
        private bool transformIsExpanded = true;
    }
}
