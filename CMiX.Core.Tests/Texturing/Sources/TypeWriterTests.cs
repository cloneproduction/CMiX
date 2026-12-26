// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Sources;

public class TypeWriterTests
{
    [Fact]
    public void Create_ATypeWriter_LabelsEveryValue()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        var source = (TypeWriter)factory.Create(typeof(TypeWriter));

        Assert.Equal("String Control", source.StringControl.Label);
        Assert.Equal("Font Family", source.FontFamily.Label);
        Assert.Equal("Font Size", source.FontSize.Label);
        Assert.Equal("Style", source.Style.Label);
        Assert.Equal("Font Color", source.FontColor.Label);
        Assert.Equal("Background Color", source.BackgroundColor.Label);
    }
}
