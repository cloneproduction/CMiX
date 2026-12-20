// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Support;

// Gives the folder of the large sample clips, which stay outside the repository.
// Set CMIX_HAP_SAMPLES to that folder. A test that needs the clips skips when Folder() gives null.
internal static class LargeSamples
{
    public const string FolderVariable = "CMIX_HAP_SAMPLES";

    public static string? Folder()
    {
        var folder = Environment.GetEnvironmentVariable(FolderVariable);
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            return null;
        return folder;
    }
}
