// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// The stack of a composition: its layers and its filters.
public sealed class LayersGroup : StructureGroup
{
    public const string Title = "Layers";
    private static readonly IReadOnlyList<Type> filters = Tree.Add.AddableTypes.ForInterface(typeof(ITextureFilter));
    // The first type is the type of the Add button of the inspector.
    private static readonly Type[] addable = [typeof(Layer), .. filters];

    public LayersGroup(Composition composition, PrefabManager manager) : base(composition, manager) { }

    public override string Header => Title;
    public override string IconKey => TreeIcons.LayerKey;
    public override string AddCaption => "Add Layer";
    public override TreeCategory Category => TreeCategory.Composable;
    public override IReadOnlyList<Type> AddableTypes => addable;

    // The id of the Layer add is not the id of its type.
    public override IEnumerable<TreeAdd> Adds() =>
    [
        TreeAdd.Of(TreeAddIds.Layer, "Layer", Manager, typeof(Layer)),
        .. filters.Select(type => TreeAdd.Of(TreeAddIds.ForType(type), Tree.Add.AddableTypes.LabelOf(type), Manager, type)),
    ];
}
