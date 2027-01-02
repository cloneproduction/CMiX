// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Views.Shell.Networking;

// The text of SyncPeer.ErrorMessage. A sentence of CMiX is translated. The detail of another error stays as it is, after a translated sentence.
// The table of words, the last value, refreshes the text on a change of the language.
public sealed class PeerErrorToTextConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values[0] is not string message || message.Length == 0)
            return null;

        if (message is SyncPhaseText.OlderStoreOfWriter or SyncPhaseText.ShowWithoutStore or StoreBehindException.Text)
            return UiText.Of(message);

        return UiText.Format("Sync error: {0}", message);
    }
}
