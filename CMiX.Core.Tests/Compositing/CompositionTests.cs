// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Compositing;

public class CompositionTests
{
    [Fact]
    public void FromModel_ANestedGroup_KeepsOutputZero()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var model = new CompositionModel { SelectedOutput = new(0) };

        var composition = (Composition)factory.Create(model);
        Assert.Equal(0, composition.SelectedOutput.Value);

        composition.FromModel(composition.ToModel());
        Assert.Equal(0, composition.SelectedOutput.Value);
    }
}
