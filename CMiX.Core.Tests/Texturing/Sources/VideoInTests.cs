// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Sources;

public class VideoInTests
{
    // A camera has no size of its own: the user sets the size that the engine asks it for.
    [Fact]
    public void Resolution_OfAVideoIn_StartsAt1920By1080()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        var source = (VideoIn)factory.Create(typeof(VideoIn));

        Assert.Equal(1920, source.Resolution.X.Value);
        Assert.Equal(1080, source.Resolution.Y.Value);
    }
}
