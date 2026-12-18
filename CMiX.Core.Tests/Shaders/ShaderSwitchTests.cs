// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using CMiX.Core.Tests.Support;
using CMiX.Shaders;
using Xunit;

namespace CMiX.Core.Tests.Shaders
{
    // A pin of an uber shader selects a case of a switch with the integer of an enum member.
    public class ShaderSwitchTests
    {
        private const string ShaderFolder = "CMiX.Engine/shaders";

        // The enum, the shader below CMiX.Engine/shaders, and the pin of the switch. A null pin reads every case of the file.
        public static TheoryData<Type, string, string> ShaderSwitches => new()
        {
            { typeof(BlendMode), "CMiXBlendOperations.sdsl", null },
            { typeof(ConvertColorSpaceMode), "TextureFX/Filters/CMiXConvertColorSpace_TextureFX.sdsl", "Mode" },
            { typeof(DisplaceMode), "TextureFX/Filters/CMiXDisplace_TextureFX.sdsl", null },
            { typeof(EdgeMethod), "TextureFX/Filters/CMiXEdge_TextureFX.sdsl", null },
            { typeof(GradientKind), "TextureFX/Sources/CMiXGradient_TextureFX.sdsl", "Kind" },
            { typeof(GradientMeshInterpolation), "TextureFX/Sources/CMiXGradientMesh_TextureFX.sdsl", "Interpolation" },
            { typeof(GridShape), "TextureFX/Sources/CMiXGrid_TextureFX.sdsl", "Shape" },
            { typeof(KuwaharaWeight), "TextureFX/Filters/CMiXKuwahara_TextureFX.sdsl", null },
            { typeof(LomographKind), "TextureFX/Filters/CMiXLomograph_TextureFX.sdsl", null },
            { typeof(MapColor2DMode), "TextureFX/Filters/CMiXMapColor2D_TextureFX.sdsl", "Mode" },
            { typeof(PixelCenter), "TextureFX/Filters/CMiXUndistortOpenCV_TextureFX.sdsl", "PixelCenter" },
            { typeof(ReduceBy), "TextureFX/Filters/CMiXBlur_TextureFX.sdsl", null },
            { typeof(SharpenCombine), "TextureFX/Filters/CMiXSharpen_TextureFX.sdsl", "Combine" },
            { typeof(ToneMappingChannelCurve), "TextureFX/Filters/CMiXToneMappingChannel_TextureFX.sdsl", "Curve" },
            { typeof(ToneMappingCurve), "TextureFX/Filters/CMiXToneMapping_TextureFX.sdsl", "Curve" },
            { typeof(TransferCurve), "TextureFX/Filters/CMiXConvertColorSpace_TextureFX.sdsl", "Curve" },
            { typeof(TunnelKind), "TextureFX/Filters/CMiXTunnels_TextureFX.sdsl", "Kind" },
            { typeof(VoronoiMetric), "TextureFX/Sources/CMiXVoronoi_TextureFX.sdsl", "Metric" },
            { typeof(VoronoiOutput), "TextureFX/Sources/CMiXVoronoi_TextureFX.sdsl", "Kind" },
            { typeof(WaveShaperCurve), "TextureFX/Filters/CMiXColorWaveShaper_TextureFX.sdsl", null },
        };

        [Theory]
        [MemberData(nameof(ShaderSwitches))]
        public void Switch_OfAPinInTheShader_HasTheNamesAndNumbersOfTheEnum(Type enumType, string shaderPath, string pin)
        {
            var shaderCases = ReadShaderCases(shaderPath, pin);
            var mismatches = new List<string>();

            foreach (var value in Enum.GetValues(enumType))
            {
                var number = Convert.ToInt32(value);
                if (!shaderCases.TryGetValue(value.ToString(), out var shaderIndex))
                    mismatches.Add($"{value} has no case in the shader");
                else if (number != shaderIndex)
                    mismatches.Add($"{value} is {number} in C# and {shaderIndex} in the shader");
            }

            foreach (var name in shaderCases.Keys)
                if (!Enum.IsDefined(enumType, name))
                    mismatches.Add($"{name} is in the shader and not in {enumType.Name}");

            Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
        }

        // Reads the first switch of the pin, up to the brace at its indent. The default case is the value 0.
        // A case names its member with a comment, or else with the function that it calls into col.
        private static Dictionary<string, int> ReadShaderCases(string shaderPath, string pin)
        {
            var text = File.ReadAllText(Path.Combine(RepositoryRoot.Find(), ShaderFolder, shaderPath));
            if (pin is not null)
            {
                var body = Regex.Match(text, @"(?m)^([ \t]*)switch\s*\(" + pin + @"\)\s*\r?\n\1\{(.*?)\r?\n\1\}", RegexOptions.Singleline);
                Assert.True(body.Success, $"{pin} has no switch in {shaderPath}");
                text = body.Groups[2].Value;
            }

            var matches = Regex.Matches(text, @"(?:case\s+(\d+)|default)\s*:(?:[^\r\n]*//\s*(\w+)|\s*col\s*=\s*(\w+)\s*\()");
            Assert.NotEmpty(matches);
            return matches.ToDictionary(CaseName, CaseNumber);
        }

        private static string CaseName(Match m)
        {
            if (m.Groups[2].Success)
                return m.Groups[2].Value;
            return m.Groups[3].Value;
        }

        // Gives the number of a case, or 0 for the default case.
        private static int CaseNumber(Match m)
        {
            if (m.Groups[1].Success)
                return int.Parse(m.Groups[1].Value);
            return 0;
        }
    }
}
