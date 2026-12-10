// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Undo
{
    // Sets the preset name of a filter. The undo gives back the name that the filter had before.
    public class SetPresetNameUndoCommand : IUndoCommand
    {
        private readonly IItemList _list;
        private readonly TextureFilterBase _filter;
        private readonly string _before;
        private readonly string _after;

        public SetPresetNameUndoCommand(IItemList list, TextureFilterBase filter, string after)
        {
            _list = list;
            _filter = filter;
            _before = filter.PresetName;
            _after = after;
        }

        public void Execute() => _list.SetPresetName(_filter, _after);
        public void Undo() => _list.SetPresetName(_filter, _before);
    }
}
