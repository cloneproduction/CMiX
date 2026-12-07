// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using CMiX.Shaders;
using Xunit;

namespace CMiX.Core.Tests
{
    public class WaveShaperCurveShaderTests
    {
        private const string ShaderPath = "CMiX.Engine/shaders/TextureFX/Filters/CMiXColorWaveShaper_TextureFX.sdsl";

        [Fact]
        public void WaveShaperCurve_ComparedWithTheShaderSwitch_HasTheSameNamesAndNumbers()
        {
            var shaderCases = ReadShaderCases();
            var mismatches = new List<string>();

            foreach (var curve in Enum.GetValues<WaveShaperCurve>())
            {
                if (!shaderCases.TryGetValue(curve.ToString(), out var shaderIndex))
                    mismatches.Add($"{curve} has no case in the shader");
                else if ((int)curve != shaderIndex)
                    mismatches.Add($"{curve} is {(int)curve} in C# and {shaderIndex} in the shader");
            }

            foreach (var name in shaderCases.Keys)
                if (!Enum.IsDefined(typeof(WaveShaperCurve), name))
                    mismatches.Add($"{name} is in the shader and not in WaveShaperCurve");

            Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
        }

        // The default case of the switch is the value 0.
        private static Dictionary<string, int> ReadShaderCases()
        {
            var text = File.ReadAllText(FindShader());
            var matches = Regex.Matches(text, @"(?:case\s+(\d+)|default)\s*:[^\r\n]*//\s*(\w+)");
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
