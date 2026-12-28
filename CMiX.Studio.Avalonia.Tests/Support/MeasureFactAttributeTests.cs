// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

public class MeasureFactAttributeTests
{
    // The measures run on the UI thread, as this test does, so no measure reads the variable while it is changed.
    private static string? SkipWith(string? folder)
    {
        var before = Environment.GetEnvironmentVariable(MeasureFactAttribute.Variable);
        Environment.SetEnvironmentVariable(MeasureFactAttribute.Variable, folder);
        try
        {
            return new MeasureFactAttribute().Skip;
        }
        finally
        {
            Environment.SetEnvironmentVariable(MeasureFactAttribute.Variable, before);
        }
    }

    [AvaloniaFact]
    public void Skip_WithNoVariable_IsSet()
    {
        Assert.NotNull(SkipWith(null));
    }

    [AvaloniaFact]
    public void Skip_WithAFolder_IsNull()
    {
        Assert.Null(SkipWith("measures"));
    }
}
