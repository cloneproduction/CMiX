// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace CMiX.UI.Popups.Input
{
    // The popup that opened or closed in a window (see PopupSessions).
    internal sealed class PopupEventArgs : RoutedEventArgs
    {
        public PopupEventArgs(RoutedEvent routedEvent, Popup popup) : base(routedEvent)
        {
            Popup = popup;
        }

        public Popup Popup { get; }
    }
}
