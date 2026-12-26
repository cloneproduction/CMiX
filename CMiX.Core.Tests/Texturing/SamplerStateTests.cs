// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing;

public class SamplerStateTests
{
    [Fact]
    public void Create_ASamplerState_LabelsTheAddressModes()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        var sampler = ((MaskTexture)factory.Create(typeof(MaskTexture))).SamplerState;

        Assert.Equal("Address U", sampler.AddressU.Label);
        Assert.Equal("Address V", sampler.AddressV.Label);
    }
}
