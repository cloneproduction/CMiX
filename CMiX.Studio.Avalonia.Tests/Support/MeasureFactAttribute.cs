// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

// A fact that runs only when the variable CMIX_MEASURE holds the folder of the result file. Else it is skipped.
public sealed class MeasureFactAttribute : FactAttribute
{
    public const string Variable = "CMIX_MEASURE";

    public MeasureFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
            Skip = $"{Variable} is not set";
    }
}
