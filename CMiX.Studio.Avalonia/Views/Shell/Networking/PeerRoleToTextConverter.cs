// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Views.Shell.Networking;

// The text of PeerInfo.Role. A role that CMiX does not know stays as it is.
// The table of words, the last value, refreshes the text on a change of the language.
public sealed class PeerRoleToTextConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        switch (values[0])
        {
            case "studio":
                return UiText.Of("PeerRole|studio");
            case "engine":
                return UiText.Of("PeerRole|engine");
            case string role:
                return role;
            default:
                return null;
        }
    }
}
