// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Data.Converters;
using CMiX.Core.Modulation.Modulators;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Views.Modulation;

// Gives the tooltip of the assign button: the modulator and the output as the menu names them ("Random Value"), or the title of the menu.
// The values are the bound modulator and the name of the bound output. The name of the modulator and the table of words
// only refresh the tooltip, on a rename and on a change of the language.
public sealed class ModulatorToToolTipConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2 || values[0] is not IModulator modulator || values[1] is not string outputName || outputName.Length == 0)
            return UiText.Of("Assign Modulator");

        var output = modulator.Outputs.FirstOrDefault(candidate => candidate.Name == outputName);
        return ModulatorOutputChoice.LabelOf(modulator, output);
    }
}
