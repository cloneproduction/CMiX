// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;

namespace CMiX.Core.Presets
{
    // Builds the model that a filter applies when the user picks a preset.
    public static class ApplyPresetRules
    {
        // The model of the preset with the ids and the modulator assignments of the live filter, so each value of the filter takes its preset value.
        public static IControlModel ModelFor(IControl control, Preset preset) =>
            ControlCloner.CloneForLive(preset.Model, control.ToModel());
    }
}
