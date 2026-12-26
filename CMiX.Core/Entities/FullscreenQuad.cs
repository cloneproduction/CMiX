// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Colors;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Entities;

public class FullscreenQuad : Item, ITexturable, IModelEntity, IDisposable
{
    public FullscreenQuad(PartFactory parts)
    {
        Color = parts.Make<Color>();
        Texture = parts.Make<Texture>();
        TransformTexture = parts.Make<Transform2D>();

        Texture.DiffuseTexture.TextureManager.CanAddExistingItem =
            control => control is not IComposable worn || !ComposableLoopRules.WouldLoop(this, worn);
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
