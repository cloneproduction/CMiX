// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Undo
{
    // Sets the preset name of a filter. The undo gives back the name that the filter had before.
    public class SetPresetNameUndoCommand : IUndoCommand
    {
        private readonly TextureFilterBase _filter;
        private readonly string _before;
        private readonly string _after;

        public SetPresetNameUndoCommand(TextureFilterBase filter, string after)
        {
            _filter = filter;
            _before = filter.PresetName;
            _after = after;
        }

        public void Execute() => _filter.PresetName = _after;
        public void Undo() => _filter.PresetName = _before;
    }
}
