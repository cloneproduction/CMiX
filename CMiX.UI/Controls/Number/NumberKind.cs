// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Number;

// The rules that differ between a decimal number and a whole number.
public abstract class NumberKind
{
    public static readonly NumberKind Decimal = new NumberKindDecimal();
    public static readonly NumberKind Integer = new NumberKindInteger();

    private protected NumberKind()
    {
    }

    // Ctrl snaps the value of a drag to this step.
    public abstract double SnapStep { get; }

    public abstract ValueKeyHintKind KeyHintKind { get; }

    public abstract double Round(double value);

    // The text that the control shows and that the edit box starts with.
    public abstract string DisplayText(double value);

    // The factor of a move in a drag.
    public abstract double DragFactorOf(KeyModifiers modifiers);

    // The signed step of one wheel event. A whole number does not use the wheel change.
    public abstract double WheelStepOf(PointerWheelEventArgs e, double wheelChange);
}
