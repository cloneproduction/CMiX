// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Filters;
using CMiX.Shaders;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Filters;

public class SetAlphaModelTests
{
    [Fact]
    public void Read_NewModel_IsAlpha()
    {
        Assert.Equal(Read.Alpha, new SetAlphaModel().Read.Value);
    }
}
