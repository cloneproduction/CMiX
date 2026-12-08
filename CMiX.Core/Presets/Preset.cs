// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Presets
{
    // A named model that a filter is applied from.
    public sealed record Preset(string Name, IControlModel Model)
    {
        // Gives the preset its name and writes the name into the model.
        public static Preset Named(string name, ITextureFilterModel model)
        {
            model.PresetName = name;
            return new Preset(name, (IControlModel)model);
        }
    }
}
