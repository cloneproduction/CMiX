// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Colors;
using CMiX.Core.Compositing;
using CMiX.Core.Materials;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Entities;

public partial class Entity : ItemModifiable, IModelEntity, ITexturable
{
    public Entity(PartFactory parts) : base(parts)
    {
        Mesh = parts.Make<Mesh>();
        TransformSRT = parts.Make<TransformSRT>();
        Color = parts.Make<Color>();
        Texture = parts.Make<Texture>();
        Material = parts.Make<Material>();

        Texture.DiffuseTexture.TextureManager.CanAddExistingItem =
            control => control is not IComposable worn || !ComposableLoopRules.WouldLoop(this, worn);
    }

    public TransformSRT TransformSRT { get; set; }
    public Mesh Mesh { get; set; }
    public Color Color { get; set; }
    public Texture Texture { get; set; }
    public Material Material { get; set; }

    [ObservableProperty]
    private bool transformSRTIsExpanded = true;

    [ObservableProperty]
    private bool materialIsExpanded = true;

    [ObservableProperty]
    private bool meshIsExpanded = true;

    public override void Dispose()
    {
        base.Dispose();
        Mesh.Dispose();
        Texture.DiffuseTexture.TextureManager.Dispose();
        Texture.MaskTexture.TextureManager.Dispose();
    }
}
