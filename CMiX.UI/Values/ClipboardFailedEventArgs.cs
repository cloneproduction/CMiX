// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Interactivity;

namespace CMiX.UI.Values;

// Carries the error of a clipboard that fails.
public class ClipboardFailedEventArgs : RoutedEventArgs
{
    public ClipboardFailedEventArgs(RoutedEvent routedEvent, string error) : base(routedEvent)
    {
        Error = error;
    }

    public string Error { get; }
}
