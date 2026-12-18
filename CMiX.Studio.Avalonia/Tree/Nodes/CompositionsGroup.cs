// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    public sealed class CompositionsGroup : StructureGroup
    {
        public const string Title = "Compositions";
        private static readonly Type[] addable = { typeof(Composition) };

        public CompositionsGroup(Project project, PrefabManager manager) : base(project, manager) { }

        public override string Header => Title;
        public override string IconKey => TreeIcons.CompositionKey;
        public override string AddCaption => "Add Composition";
        public override TreeCategory Category => TreeCategory.Composable;
        public override IReadOnlyList<Type> AddableTypes => addable;

        public override IEnumerable<TreeAdd> Adds() => Enumerable.Empty<TreeAdd>();

        public override IEnumerable<TreeAdd> GroupChoices() => new[] { TreeAdd.Of(TreeAddIds.Composition, AddCaption, Manager, typeof(Composition)) };
    }
}
