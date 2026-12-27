// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Values;

public class ModulatableVector3Tests
{
    [Fact]
    public void Bindables_OfAVector3_AreXYZInOrder()
    {
        var vector = TestServiceProviderFactory.Create().GetRequiredService<ModulatableVector3>();

        Assert.Equal([vector.X, vector.Y, vector.Z], vector.Bindables);
    }
}
