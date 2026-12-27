// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Values;

public class ModulatableInteger3Tests
{
    [Fact]
    public void ToModel_AfterFromModel_KeepsTheThreeValues()
    {
        var vector = TestServiceProviderFactory.Create().GetRequiredService<ModulatableInteger3>();

        vector.FromModel(ModulatableInteger3Model.Of(4, 3, 2));
        var model = (ModulatableInteger3Model)vector.ToModel();

        Assert.Equal(4, model.X.Value.Value);
        Assert.Equal(3, model.Y.Value.Value);
        Assert.Equal(2, model.Z.Value.Value);
    }

    [Fact]
    public void Bindables_OfAnInteger3_AreXYZInOrder()
    {
        var vector = TestServiceProviderFactory.Create().GetRequiredService<ModulatableInteger3>();

        Assert.Equal([vector.X, vector.Y, vector.Z], vector.Bindables);
    }
}
