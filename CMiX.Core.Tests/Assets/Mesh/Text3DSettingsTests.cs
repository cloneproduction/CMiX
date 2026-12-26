// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.Factories;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Assets.Mesh;

public class Text3DSettingsTests
{
    [Theory]
    [InlineData("10", 10.0f)]
    [InlineData("14", 14.0f)]
    [InlineData("12.5", 12.5f)]
    public void Load_AFontSizeOfAFile_KeepsTheValue(string saved, float expected)
    {
        var json = $$"""{ "FontSize": { "Value": {{saved}} } }""";
        var model = JsonSerializer.Deserialize<Text3DSettingsModel>(json, ProjectSerializer.Options)!;

        var settings = (Text3DSettings)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(model);
        var again = JsonSerializer.Deserialize<Text3DSettingsModel>(
            JsonSerializer.Serialize((Text3DSettingsModel)settings.ToModel(), ProjectSerializer.Options), ProjectSerializer.Options)!;

        Assert.Equal(expected, settings.FontSize.Value);
        Assert.Equal(expected, again.FontSize.Value);
    }
}
