// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.UI.Drag;
using CMiX.UI.Values;
using CMiX.UI.Wheel;

namespace CMiX.UI.Controls.Number;

internal sealed class NumberKindDecimal : NumberKind
{
    public override double SnapStep => DragStepRules.SnapStepDecimal;

    public override ValueKeyHintKind KeyHintKind => ValueKeyHintKind.Decimal;

    public override double Round(double value) => value;

    public override string DisplayText(double value) => ValueText.FormatDisplay(value);

    public override double DragFactorOf(KeyModifiers modifiers) => DragStepRules.FineFactorOf(modifiers);

    public override double WheelStepOf(PointerWheelEventArgs e, double wheelChange) => WheelStepRules.SignedStep(e, wheelChange);
}
