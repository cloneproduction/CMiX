// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Core;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    public sealed class TexturesGroup : TreeGroup
    {
        public const string Title = "Textures";

        public TexturesGroup(IControl owner, PrefabManager manager) : base(owner, manager) { }

        public override string Header => Title;
        public override string IconKey => TreeIcons.TextureKey;
        public override TreeCategory Category => TreeCategory.Texture;
        public override IReadOnlyList<Type> AddableTypes => Tree.Add.AddableTypes.ForInterface(typeof(ITextureSource));
    }
}
