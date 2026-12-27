// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// The textures that the owner reads for one use: an input of a filter, the mask of an entity or a map of its mesh.
public sealed class TextureInputsGroup : TreeGroup
{
    public TextureInputsGroup(IControl owner, PrefabManager manager, string role) : base(owner, manager)
    {
        Role = role;
    }

    // What the textures are for, in the words of the user, for example "Height Map".
    public string Role { get; }

    public override TreeCategory Category => TreeCategory.Texture;
}
