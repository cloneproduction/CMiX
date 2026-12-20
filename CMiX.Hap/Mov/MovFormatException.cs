// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// The error of a file that the MOV reader refuses. The message tells the user what is wrong.
internal sealed class MovFormatException : Exception
{
    public MovFormatException(string message)
        : base(message)
    {
    }
}
