// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Settings.Theme
{
    // Gives the roles of a part of theme.json. It holds no state.
    public static class ThemeRoles
    {
        // Gives the roles that have a color, in the given order.
        public static IEnumerable<KeyValuePair<string, string>> Named(params KeyValuePair<string, string?>[] roles)
        {
            foreach (var role in roles)
                if (!string.IsNullOrEmpty(role.Value))
                    yield return new(role.Key, role.Value);
        }
    }
}
