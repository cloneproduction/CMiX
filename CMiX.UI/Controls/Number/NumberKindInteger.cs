// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.UI.Drag;
using CMiX.UI.Values;
using CMiX.UI.Wheel;

namespace CMiX.UI.Controls.Number;

internal sealed class NumberKindInteger : NumberKind
{
    public override double SnapStep => DragStepRules.SnapStepInteger;

    public override ValueKeyHintKind KeyHintKind => ValueKeyHintKind.Integer;

    public override double Round(double value) => NumberRules.ToInteger(value);

    public override string DisplayText(double value) => ValueText.FormatDisplayInteger(value);

    public override double DragFactorOf(KeyModifiers modifiers) => 1;

    public override double WheelStepOf(PointerWheelEventArgs e, double wheelChange) => WheelStepRules.SignedWholeStep(e);
}
