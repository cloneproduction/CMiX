// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Rendering.Lights;

public class LightSettingsTests
{
    private readonly LightSettings settings;

    public LightSettingsTests()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        settings = ((LightEntity)factory.Create(typeof(LightEntity))).Settings;
    }

    [Fact]
    public void CanShowHelper_OfAnAmbientLight_IsFalse()
    {
        settings.Type.Value = LightType.AmbientLight;

        Assert.False(settings.CanShowHelper);
    }

    [Theory]
    [InlineData(LightType.SpotLight)]
    [InlineData(LightType.PointLight)]
    [InlineData(LightType.DirectionalLight)]
    public void CanShowHelper_OfEveryOtherLight_IsTrue(LightType type)
    {
        settings.Type.Value = type;

        Assert.True(settings.CanShowHelper);
    }

    [Fact]
    public void CanShowHelper_AfterTheTypeChanges_RaisesItsChange()
    {
        settings.Type.Value = LightType.AmbientLight;
        var changes = 0;
        settings.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(LightSettings.CanShowHelper))
                changes++;
        };

        settings.Type.Value = LightType.SpotLight;
        settings.Type.Value = LightType.AmbientLight;

        Assert.Equal(2, changes);
    }
}
