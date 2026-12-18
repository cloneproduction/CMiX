// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    public sealed class LayersGroup : StructureGroup
    {
        public const string Title = "Layers";
        private static readonly Type[] addable = { typeof(Layer) };

        public LayersGroup(Composition composition, PrefabManager manager) : base(composition, manager) { }

        public override string Header => Title;
        public override string IconKey => TreeIcons.LayerKey;
        public override string AddCaption => "Add Layer";
        public override TreeCategory Category => TreeCategory.Composable;
        public override IReadOnlyList<Type> AddableTypes => addable;

        // The id of the Layer add is not the id of its type.
        public override IEnumerable<TreeAdd> Adds() => new[] { TreeAdd.Of(TreeAddIds.Layer, "Layer", Manager, typeof(Layer)) };

        public override IEnumerable<TreeAdd> ContentChoices() => new[] { LayerChoice() };

        public override IEnumerable<TreeAdd> GroupChoices() => new[] { LayerChoice() };

        private TreeAdd LayerChoice() => TreeAdd.Of(TreeAddIds.Layer, AddCaption, Manager, typeof(Layer));
    }
}
