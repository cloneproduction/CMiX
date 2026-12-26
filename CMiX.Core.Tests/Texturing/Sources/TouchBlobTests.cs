// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Sources;

public class TouchBlobTests
{
    [Fact]
    public void Create_ATouchBlob_LabelsEveryValue()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        var source = (TouchBlob)factory.Create(typeof(TouchBlob));

        Assert.Equal("Size", source.Size.Label);
        Assert.Equal("Color", source.Color.Label);
        Assert.Equal("Background", source.Background.Label);
    }
}
