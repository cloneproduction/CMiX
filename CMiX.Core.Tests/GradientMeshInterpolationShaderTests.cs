// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using CMiX.Shaders;
using Xunit;

namespace CMiX.Core.Tests
{
    public class GradientMeshInterpolationShaderTests
    {
        private const string ShaderPath = "CMiX.Engine/shaders/TextureFX/Sources/CMiXGradientMesh_TextureFX.sdsl";
        private const string Pin = "Interpolation";

        [Fact]
        public void GradientMeshInterpolation_ComparedWithTheShaderSwitch_HasTheSameNamesAndNumbers()
        {
            var shaderCases = ReadShaderCases();
            var mismatches = new List<string>();

            foreach (var value in Enum.GetValues<GradientMeshInterpolation>())
            {
                if (!shaderCases.TryGetValue(value.ToString(), out var shaderIndex))
                    mismatches.Add($"{value} has no case in the shader");
                else if ((int)value != shaderIndex)
                    mismatches.Add($"{value} is {(int)value} in C# and {shaderIndex} in the shader");
            }

            foreach (var name in shaderCases.Keys)
                if (!Enum.IsDefined(typeof(GradientMeshInterpolation), name))
                    mismatches.Add($"{name} is in the shader and not in GradientMeshInterpolation");

            Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
        }

        // Reads the first switch of the pin, up to the brace that closes it. The default case of the switch is the value 0.
        private static Dictionary<string, int> ReadShaderCases()
        {
            var text = File.ReadAllText(FindShader());
            var body = Regex.Match(text, @"(?m)^([ \t]*)switch\s*\(" + Pin + @"\)\s*\r?\n\1\{(.*?)\r?\n\1\}", RegexOptions.Singleline);
            Assert.True(body.Success, $"{Pin} has no switch in {ShaderPath}");
            var matches = Regex.Matches(body.Groups[2].Value, @"(?:case\s+(\d+)|default)\s*:[^\r\n]*//\s*(\w+)");
            Assert.NotEmpty(matches);
            return matches.ToDictionary(
                m => m.Groups[2].Value,
                m => m.Groups[1].Success ? int.Parse(m.Groups[1].Value) : 0);
        }

        private static string FindShader()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, ShaderPath);
                if (File.Exists(candidate))
                    return candidate;
            }

            throw new FileNotFoundException($"Could not find {ShaderPath} above {AppContext.BaseDirectory}");
        }
    }
}
