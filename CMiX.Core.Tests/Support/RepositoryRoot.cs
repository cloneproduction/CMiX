// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Tests.Support
{
    // Finds the folder of the repository: the first folder above the test output that holds CMiX.sln.
    internal static class RepositoryRoot
    {
        private const string SolutionFile = "CMiX.sln";

        public static string Find()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            {
                if (File.Exists(Path.Combine(dir.FullName, SolutionFile)))
                    return dir.FullName;
            }

            throw new DirectoryNotFoundException($"Could not find {SolutionFile} above {AppContext.BaseDirectory}");
        }
    }
}
