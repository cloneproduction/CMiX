// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Add;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    // The panels of a layer take the layer as their DataContext.
    public abstract class LayerGroup : TreeGroup
    {
        protected LayerGroup(Layer layer, PrefabManager manager) : base(layer, manager)
        {
            Layer = layer;
        }

        public Layer Layer { get; }

        public override IEnumerable<TreeAdd> Adds() => AddableTypes.Select(type => TreeAdd.Content(this, type));

        public override IEnumerable<TreeAdd> ContentChoices() => AddableTypes.Select(type => TreeAdd.Content(this, type));

        public override IEnumerable<TreeAdd> KindChoices() => Enumerable.Empty<TreeAdd>();

        public override IEnumerable<TreeAdd> GroupChoices() => AddableTypes.Select(type => TreeAdd.ContentWithAdd(this, type));
    }
}
