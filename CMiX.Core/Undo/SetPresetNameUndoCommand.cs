// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;

namespace CMiX.Core.Undo
{
    // Sets the preset name of a shader. The undo gives back the name that the shader had before.
    public class SetPresetNameUndoCommand : IUndoCommand
    {
        private readonly IItemList _list;
        private readonly TextureShaderBase _item;
        private readonly string _before;
        private readonly string _after;

        public SetPresetNameUndoCommand(IItemList list, TextureShaderBase item, string after)
        {
            _list = list;
            _item = item;
            _before = item.PresetName;
            _after = after;
        }

        public void Execute() => _list.SetPresetName(_item, _after);
        public void Undo() => _list.SetPresetName(_item, _before);
    }
}
