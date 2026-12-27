// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// One kind of list of an owner: what it holds.
public abstract class TreeGroup
{
    protected TreeGroup(IControl owner, PrefabManager manager)
    {
        Owner = owner;
        Manager = manager;
    }

    public IControl Owner { get; }
    public PrefabManager Manager { get; }

    public abstract TreeCategory Category { get; }

    public static IReadOnlyList<TreeGroup> GroupsOf(IControl? owner)
    {
        var groups = new List<TreeGroup>();
        if (owner is Project project)
            groups.Add(new CompositionsGroup(project, project.CompositionManager));

        if (owner is Composition composition)
            groups.Add(new LayersGroup(composition, composition.LayerManager));

        // The filters of a composition are rows of its stack.
        if (owner is ITextureModifiable filtered && filtered.TextureModifierManager is { } filters && owner is not Composition)
            groups.Add(new FiltersGroup(owner, filters));

        if (owner is Layer layer)
            groups.Add(new EntitiesGroup(layer, layer.ModelEntityManager));

        if (owner is ITexturable textured && textured.Texture?.DiffuseTexture?.TextureManager is { } textures)
            groups.Add(new TexturesGroup(owner, textures));

        if (owner is ITexturable masked && masked.Texture?.MaskTexture?.TextureManager is { } mask)
            groups.Add(new TextureInputsGroup(owner, mask, TextureRoles.Mask));

        // The maps of the mesh, in the order of the inspector.
        if (owner is Entity { Mesh: { } mesh })
        {
            groups.Add(new TextureInputsGroup(owner, mesh.ExplodeTriangleTextureManager, TextureRoles.ExplodeMap));
            groups.Add(new TextureInputsGroup(owner, mesh.DisplacementTextureManager, TextureRoles.DisplacementMap));
        }

        if (owner is TextureFilterBase filter)
            foreach (var selector in filter.TextureSelectors)
                groups.Add(new TextureInputsGroup(owner, selector, TextureRoles.OfSelector(filter, selector)));

        if (owner is Layer scene)
        {
            groups.Add(new CamerasGroup(scene, scene.CameraManager));
            groups.Add(new LightsGroup(scene, scene.LightManager));
        }

        // A texture shows no modifiers yet: the engine does not apply them to a texture.
        if (owner is IModifiable modified && modified.ModifierManager is { } modifiers && owner is not ITextureSource)
            groups.Add(new ModifiersGroup(owner, modifiers));

        return groups;
    }
}
