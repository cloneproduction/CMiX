// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Factories;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation;

public class PartFactoryModulationTests
{
    [Fact]
    public void Modulatable_Twice_GivesTwoValues()
    {
        var parts = TestServiceProviderFactory.Create().GetRequiredService<PartFactory>();

        Assert.NotSame(parts.Modulatable<float>(), parts.Modulatable<float>());
    }

    [Fact]
    public void MakeModulators_OfAPartFactory_GivesAModulatorHost()
    {
        var parts = TestServiceProviderFactory.Create().GetRequiredService<PartFactory>();

        Assert.IsType<ModulatorHost>(parts.MakeModulators());
    }
}
