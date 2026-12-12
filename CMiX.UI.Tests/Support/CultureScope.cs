// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;

namespace CMiX.UI.Tests.Support
{
    // Runs an action in a culture, then puts the culture of the thread back.
    internal static class CultureScope
    {
        public static void Run(string name, Action action)
        {
            var before = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
            try
            {
                action();
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }
    }
}
