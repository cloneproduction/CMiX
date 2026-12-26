// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing;

public class MaskTextureTests
{
    [Fact]
    public void Create_AMaskTexture_LabelsMaskChannel()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        var mask = (MaskTexture)factory.Create(typeof(MaskTexture));

        Assert.Equal("Mask Channel", mask.MaskChannel.Label);
    }
}
