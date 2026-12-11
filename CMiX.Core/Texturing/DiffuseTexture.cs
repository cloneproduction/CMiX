// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing
{
    public partial class DiffuseTexture : ControlBase, ITexture
    {
        public DiffuseTexture(PartFactory parts)
        {
            TextureManager = parts.Make<PrefabManager>();
            Transform2D = parts.Make<Transform2D>();
            SamplerState = parts.Make<SamplerState>();
        }

        public PrefabManager TextureManager { get; set; }
        public Transform2D Transform2D { get; set; }
        public SamplerState SamplerState { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
