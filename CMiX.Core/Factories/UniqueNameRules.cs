// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Factories
{
    public static class UniqueNameRules
    {
        // The first name of the form "Base.001", "Base.002" that is not used, as in Blender.
        public static string FirstFree(string baseName, Func<string, bool> isUsed)
        {
            for (var number = 1; ; number++)
            {
                var candidate = $"{baseName}.{number:000}";
                if (!isUsed(candidate))
                    return candidate;
            }
        }
    }
}
