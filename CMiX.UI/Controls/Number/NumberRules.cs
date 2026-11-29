// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.UI.Controls.Number
{
    // The rules of a number that an integer field takes from a text or a paste.
    public static class NumberRules
    {
        // The nearest whole number. A half goes away from zero: 2.5 gives 3 and -2.5 gives -3.
        public static double ToInteger(double value) => Math.Round(value, MidpointRounding.AwayFromZero);
    }
}
