// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Core;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    public sealed class FiltersGroup : TreeGroup
    {
        public const string Title = "Filters";

        public FiltersGroup(IControl owner, PrefabManager manager) : base(owner, manager) { }

        public override string Header => Title;
        public override string IconKey => TreeIcons.FilterKey;
        public override TreeCategory Category => TreeCategory.Filter;
        public override IReadOnlyList<Type> AddableTypes => Tree.Add.AddableTypes.ForInterface(typeof(ITextureFilter));
    }
}
