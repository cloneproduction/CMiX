// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing;
using CMiX.Core.Transformation;

namespace CMiX.Core.Compositing
{
    public class FullscreenQuad : Item, ITexturable, IModelEntity, IHasCompositionID, IDisposable
    {
        public FullscreenQuad(Color color,
                              Texture texture,
                              Transform2D transformTexture)
        {
            Color = color;
            Texture = texture;
            TransformTexture = transformTexture;
        }

        public Color Color { get; set; }
        public Texture Texture { get; set; }
        public Transform2D TransformTexture { get; set; }

        private Guid _compositionID;
        public Guid CompositionID
        {
            get => _compositionID;
            set
            {
                _compositionID = value;
                Texture.CompositionID = value;
            }
        }

        public void Dispose()
        {
            Texture.DiffuseTexture.TextureManager.Dispose();
            Texture.MaskTexture.TextureManager.Dispose();
        }
    }
}
