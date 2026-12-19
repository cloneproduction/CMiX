// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Filters;

public class DitherTests
{
    [Fact]
    public void ApplyFrom_TheQuantizePreset_SetsTheDitherValueAndTheLevels()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var live = (Dither)factory.Create(typeof(Dither));
        live.DitherAmount.Value = 1f;
        var preset = DitherPresets.All().Single(p => p.Name == "Quantize");

        live.ApplyFrom(ControlCloner.CloneForLive(preset.Model, live.ToModel()));

        Assert.Equal(0f, live.DitherAmount.Value);
        Assert.Equal(11f, live.Levels.Value);
    }
}
