// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia.Input;

namespace CMiX.UI.Controls.Curves
{
    // The default keys of the curve editor. EditorCurve uses them when nothing binds its gestures.
    public static class CurveGestureDefaults
    {
        public static readonly KeyGesture Remove = new KeyGesture(Key.Delete);
        public static readonly KeyGesture NudgeLeft = new KeyGesture(Key.Left);
        public static readonly KeyGesture NudgeRight = new KeyGesture(Key.Right);
        public static readonly KeyGesture NudgeUp = new KeyGesture(Key.Up);
        public static readonly KeyGesture NudgeDown = new KeyGesture(Key.Down);
        public static readonly KeyGesture Copy = new KeyGesture(Key.C, KeyModifiers.Control);
        public static readonly KeyGesture Paste = new KeyGesture(Key.V, KeyModifiers.Control);
        public static readonly KeyGesture GridFiner = new KeyGesture(Key.OemPeriod);
        public static readonly KeyGesture GridCoarser = new KeyGesture(Key.OemComma);
        public static readonly KeyGesture Snap = new KeyGesture(Key.S);

        public static IReadOnlyList<CurveGestureDefault> All { get; } = new[]
        {
            new CurveGestureDefault(nameof(Remove), Remove),
            new CurveGestureDefault(nameof(NudgeLeft), NudgeLeft),
            new CurveGestureDefault(nameof(NudgeRight), NudgeRight),
            new CurveGestureDefault(nameof(NudgeUp), NudgeUp),
            new CurveGestureDefault(nameof(NudgeDown), NudgeDown),
            new CurveGestureDefault(nameof(Copy), Copy),
            new CurveGestureDefault(nameof(Paste), Paste),
            new CurveGestureDefault(nameof(GridFiner), GridFiner),
            new CurveGestureDefault(nameof(GridCoarser), GridCoarser),
            new CurveGestureDefault(nameof(Snap), Snap),
        };
    }
}
