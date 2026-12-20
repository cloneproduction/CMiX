// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Interactivity;

namespace CMiX.UI.Controls.Number;

// Carries the error of a committed text that is not a number and not an expression.
public class EvaluationFailedEventArgs : RoutedEventArgs
{
    public EvaluationFailedEventArgs(RoutedEvent routedEvent, string error) : base(routedEvent)
    {
        Error = error;
    }

    public string Error { get; }
}
