// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Nodes
{
    // The panels of a layer take the layer as their DataContext.
    public abstract class LayerGroup : TreeGroup
    {
        protected LayerGroup(Layer layer, PrefabManager manager) : base(layer, manager)
        {
            Layer = layer;
        }

        public Layer Layer { get; }
    }
}
