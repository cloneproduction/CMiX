// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.UI.Controls.Curves
{
    // The default key of one action of the curve editor. The name is the name of the action in the shortcut scope Curve.
    public sealed record CurveGestureDefault(string Name, KeyGesture Gesture);
}
