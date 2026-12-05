// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Presets
{
    // Builds the model that replaces a filter when the user applies a preset.
    public static class ApplyPresetRules
    {
        // A preset carries the pins, the Blend and the modulators. The filter keeps its name, its visibility and its solo (D2).
        public static IControlModel ModelFor(IControl control, Preset preset)
        {
            var clone = ControlCloner.CloneWithNewGuids(preset.Model);
            if (clone is ITextureFilterModel filterModel && control is TextureFilterBase filter)
            {
                var service = filter.PrefabService;
                filterModel.PrefabService = new PrefabServiceModel
                {
                    Name = new GenericValueModel<string>(service.Name.Value),
                    Visibility = new GenericValueModel<bool>(service.Visibility.Value),
                    Solo = new GenericValueModel<bool>(service.Solo.Value),
                };
            }
            return clone;
        }
    }
}
