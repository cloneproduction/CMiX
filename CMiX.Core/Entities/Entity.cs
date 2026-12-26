// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Colors;
using CMiX.Core.Compositing;
using CMiX.Core.Materials;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Entities;

public partial class Entity : Item, IModelEntity, ITexturable, IModifiable, IDisposable
{
    public Entity(PartFactory parts)
    {
        Mesh = parts.Make<Mesh>();
        TransformSRT = parts.Make<TransformSRT>();
        
        ModifierManager = parts.Make<PrefabManager>();
        Color = parts.Make<Color>();
        Texture = parts.Make<Texture>();
        Material = parts.Make<Material>();

        Texture.DiffuseTexture.TextureManager.CanAddExistingItem =
            control => control is not IComposable worn || !ComposableLoopRules.WouldLoop(this, worn);
    }

    public PrefabManager ModifierManager { get; set; }
    public TransformSRT TransformSRT { get; set; }
    public Mesh Mesh { get; set; }
    public Color Color { get; set; }
    public Texture Texture { get; set; }
    public Material Material { get; set; }

    [ObservableProperty]
    private bool transformSRTIsExpanded = true;

    [ObservableProperty]
    private bool modifierManagerIsExpanded = true;

    [ObservableProperty]
    private bool materialIsExpanded = true;

    [ObservableProperty]
    private bool colorPaletteManagerIsExpanded = true;

    [ObservableProperty]
    private bool meshIsExpanded = true;

    public void Dispose()
    {
        ModifierManager.Dispose();
        Mesh.Dispose();
        Texture.DiffuseTexture.TextureManager.Dispose();
        Texture.MaskTexture.TextureManager.Dispose();
    }
}
