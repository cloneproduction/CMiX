// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;
using CMiX.Core.Texturing;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Presets;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Language;

// The names of the factory presets in the other languages.
public class PresetWordTests
{
    [Theory]
    [InlineData("zh-Hans")]
    [InlineData("tr")]
    public void Words_ThePresetsOfOneShader_HaveDifferentNames(string code)
    {
        var presets = new FactoryPresets();
        var table = LanguageChoice.All.Single(choice => choice.Code == code).Table();
        var shaders = typeof(TextureShaderModel).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(TextureShaderModel).IsAssignableFrom(type))
            .ToList();

        var twins = shaders.SelectMany(shader => presets.For(shader)
            .GroupBy(preset => table.Of(ShaderPreset.FactoryContext + preset.Name))
            .Where(group => group.Count() > 1)
            .Select(group => $"{shader.Name}: {group.Key} is {string.Join(" and ", group.Select(preset => preset.Name))}"))
            .ToList();

        Assert.True(shaders.Sum(shader => presets.For(shader).Count) > 100, "Too few presets were found. The search is broken.");
        Assert.True(twins.Count == 0, "Give these presets different words:" + Environment.NewLine + string.Join(Environment.NewLine, twins));
    }
}
