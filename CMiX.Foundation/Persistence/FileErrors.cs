// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Persistence;

public static class FileErrors
{
    // True for the errors of a file that can not be read or written, for example a locked file or a bad path.
    public static bool IsFileError(Exception ex) => ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException;
}
