// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// What the inspector shows for a group entry. Each kind is its own type, so a data template picks its panel.
public abstract class TreeGroup
{
    protected TreeGroup(IControl owner, PrefabManager manager)
    {
        Owner = owner;
        Manager = manager;
    }

    public IControl Owner { get; }
    public PrefabManager Manager { get; }

    public Type OwnerType => Owner.GetType();

    public abstract string Header { get; }

    public abstract string IconKey { get; }

    public abstract TreeCategory Category { get; }

    public abstract IReadOnlyList<Type> AddableTypes { get; }

    // The adds of the Add panel for this group.
    public virtual IEnumerable<TreeAdd> Adds() =>
        AddableTypes.Select(type => TreeAdd.Of(TreeAddIds.ForType(type), Add.AddableTypes.LabelOf(type), Manager, type));

    public static IReadOnlyList<TreeGroup> GroupsOf(IControl? owner)
    {
        var groups = new List<TreeGroup>();
        if (owner is Project project)
            groups.Add(new CompositionsGroup(project, project.CompositionManager));

        if (owner is Composition composition)
            groups.Add(new LayersGroup(composition, composition.LayerManager));

        if (owner is Layer entityLayer)
            groups.Add(new EntitiesGroup(entityLayer, entityLayer.ModelEntityManager));

        if (owner is ITexturable textured && textured.Texture?.DiffuseTexture?.TextureManager is { } textures)
            groups.Add(new TexturesGroup(owner, textures));

        if (owner is ITextureModifiable filtered && filtered.TextureModifierManager is { } filters)
            groups.Add(new FiltersGroup(owner, filters));

        // A texture shows no modifiers yet: the engine does not apply them to a texture.
        if (owner is IModifiable modified && modified.ModifierManager is { } modifiers && !IsTexture(owner))
            groups.Add(new ModifiersGroup(owner, modifiers));

        if (owner is Layer layer)
        {
            groups.Add(new CamerasGroup(layer, layer.CameraManager));
            groups.Add(new LightsGroup(layer, layer.LightManager));
        }

        return groups;
    }

    private static bool IsTexture(object owner)
    {
        return owner is TextureSourceBase || owner is TextureSourceShaderBase;
    }

    public static TreeGroup? For(IControl? owner, PrefabManager? list) =>
        list is null ? null : GroupsOf(owner).FirstOrDefault(group => ReferenceEquals(group.Manager, list));
}
