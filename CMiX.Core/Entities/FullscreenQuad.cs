// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing;
using CMiX.Core.Transformation;

namespace CMiX.Core.Entities
{
    public class FullscreenQuad : Item, ITexturable, IModelEntity, IDisposable
    {
        public FullscreenQuad(PartFactory parts)
        {
            Color = parts.Make<Color>();
            Texture = parts.Make<Texture>();
            TransformTexture = parts.Make<Transform2D>();
        }

        public Color Color { get; set; }
        public Texture Texture { get; set; }
        public Transform2D TransformTexture { get; set; }

        public void Dispose()
        {
            Texture.DiffuseTexture.TextureManager.Dispose();
            Texture.MaskTexture.TextureManager.Dispose();
        }
    }
}
