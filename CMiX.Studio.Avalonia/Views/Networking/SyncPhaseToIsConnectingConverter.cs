// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using CMiX.Core.Networking.Status;

namespace CMiX.Studio.Avalonia.Views.Networking
{
    // True while SyncPeer.Phase is a connect attempt. The status indicator uses it for its
    // .connecting class, because SyncPeer has no boolean for this state.
    public sealed class SyncPhaseToIsConnectingConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is SyncPhase.Connecting or SyncPhase.Reconnecting;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return BindingOperations.DoNothing;
        }
    }
}
