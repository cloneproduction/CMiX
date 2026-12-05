// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;

namespace CMiX.Core.Tests.Support
{
    // Reads the Core names that VL patches hold in the attribute LastCategoryFullName.
    internal static class PatchNames
    {
        private static readonly Regex CoreName = new(@"LastCategoryFullName=""(CMiX\.Core[\w.]*)""", RegexOptions.Compiled);

        // Gives every distinct Core name of the files, in order.
        public static IReadOnlyList<string> Of(IEnumerable<string> patchFiles)
        {
            var names = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var file in patchFiles)
            {
                foreach (Match match in CoreName.Matches(File.ReadAllText(file)))
                    names.Add(match.Groups[1].Value);
            }

            return names.ToList();
        }
    }
}
