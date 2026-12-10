// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing
{
    public partial class DiffuseTexture : ControlBase, ITexture, IHasCompositionID
    {
        public DiffuseTexture(PrefabManager prefabManager,
                              Transform2D transform2D,
                              SamplerState samplerState)
        {
            TextureManager = prefabManager;
            Transform2D = transform2D;
            SamplerState = samplerState;
        }

        public PrefabManager TextureManager { get; set; }
        public Transform2D Transform2D { get; set; }
        public SamplerState SamplerState { get; set; }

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

        // The engine patch names the TextureFilterManager, so the model keeps an empty one.
        public override IControlModel ToModel() => (DiffuseTextureModel)base.ToModel() with
        {
            TextureFilterManager = PrefabManagerModel.Placeholder(ID, nameof(DiffuseTextureModel.TextureFilterManager))
        };
    }
}
