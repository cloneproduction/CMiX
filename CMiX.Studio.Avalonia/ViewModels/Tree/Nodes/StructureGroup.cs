// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Nodes
{
    public abstract class StructureGroup : TreeGroup
    {
        protected StructureGroup(IControl owner, PrefabManager manager) : base(owner, manager) { }

        // The text of the button that adds an item to the group.
        public abstract string AddCaption { get; }
    }
}
