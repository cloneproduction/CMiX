// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Texturing
{
    public class Texture : ControlBase, IHasCompositionID
    {
        public Texture(DiffuseTexture diffuseTexture, 
                       MaskTexture maskTexture)
        {
            DiffuseTexture = diffuseTexture;
            MaskTexture = maskTexture;
        }

        public DiffuseTexture DiffuseTexture { get; set; }
        public MaskTexture MaskTexture { get; set; }

        private Guid _compositionID;
        public Guid CompositionID
        {
            get => _compositionID;
            set
            {
                _compositionID = value;
                DiffuseTexture.CompositionID = value;
                MaskTexture.CompositionID = value;
            }
        }
    }
}
