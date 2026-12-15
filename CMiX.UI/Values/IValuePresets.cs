// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.UI.Values
{
    // A value editor that offers preset values. ValueMenu adds one entry for each preset.
    internal interface IValuePresets
    {
        // The names of the presets, in the order of the menu.
        IReadOnlyList<string> PresetNames();

        // Replaces the value with the preset at the index of PresetNames.
        void LoadPreset(int index);
    }
}
