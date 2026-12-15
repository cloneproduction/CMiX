// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using Xunit;

namespace CMiX.Core.Tests
{
    // Text rules on the TextureFX shaders of the engine. The uber files carry the CMiX prefix.
    public class ShaderRuleTests
    {
        private const string EngineFolder = "CMiX.Engine/shaders/TextureFX";
        private const string UberPrefix = "CMiX";
        private const string TexelIndexCall = "CompositionTexelIndex(";
        private const string CommonFolder = EngineFolder + "/Common";
        private const string ComputeCall = ".Compute()";
        private static readonly string[] TileParamsFiles = { "TileParams.sdsl", "CMiXTileParams.sdsl" };
        // The step from composition UV to heights and back, written by hand. CMiXCompositionSpace holds it.
        private static readonly string[] HandWrittenPositionSteps = { "* Aspect() * float2(1, -1)", "float2(1, -1) / Aspect()" };

        private static readonly Regex Comment = new(@"//[^\n]*|/\*.*?\*/", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex ViewSize = new(@"\bViewSize\b", RegexOptions.Compiled);
        private static readonly Regex WrappedTileRead = new(@"\bTexture[01]\s*\.\s*\w+\s*\(\s*(LinearRepeatSampler|RepeatSampler|AnisotropicRepeatSampler|LinearMirrorSampler)\b", RegexOptions.Compiled);
        private static readonly Regex OwnTexture = new(@"\bstage\s+Texture2D\s+\w+\s*;", RegexOptions.Compiled);
        private static readonly Regex NegativeDefault = new(@"\[\s*Default\s*\([^)]*-", RegexOptions.Compiled);
        private static readonly Regex BaseAsName = new(@"\bbase\b(?!\s*\.)", RegexOptions.Compiled);
        private static readonly Regex OverrideCore = new(@"\boverride\b[^;{}()]*\bCore\s*\(", RegexOptions.Compiled);
        private static readonly Regex ShaderBases = new(@"\bshader\s+\w+[^:{]*:([^{]*)\{", RegexOptions.Compiled);
        // A read without a level. SampleLevel is a read with a level.
        private static readonly Regex SampleWithoutLevel = new(@"\.\s*Sample\s*\(", RegexOptions.Compiled);
        // A line that starts a for loop, after an optional attribute such as [unroll].
        private static readonly Regex ForHeader = new(@"^\s*(\[\w+(\(\d+\))?\]\s*)?for\s*\(", RegexOptions.Compiled);
        private static readonly Regex TextureSource =new(@"\[\s*TextureSource\s*\]", RegexOptions.Compiled);
        private static readonly Regex ReadCase = new(@"case\s+(\d+)\s*:[^\n]*//\s*(\w+)", RegexOptions.Compiled);
        // The methods carry the prefix Blend, so a pin of a filter can take the name of a mode (Hue, Saturation, Color).
        private static readonly Regex BlendCase = new(@"case\s+(\d+)\s*:\s*col\s*=\s*Blend(\w+)\s*\(", RegexOptions.Compiled);

        private static readonly string[] UberBases = { "CMiXFilterBase", "CMiXSourceBase", "CMiXMixerBase" };
        private static readonly string[] OldBases = { "FilterBase", "MixerBase" };

        // A file (the end of its path) and why it breaks the rule. The test fails for an entry that no longer breaks it.
        private static readonly (string File, string Reason)[] AllowedViewSize =
        {
            ("Filters/Texturize_CMiX_TextureFX.sdsl", "The README keeps the file with no code change. The aspect comes from the tile, not from CompositionResolution."),
        };

        private static readonly (string File, string Reason)[] AllowedWrappedTileRead =
        {
        };

        private static readonly (string File, string Reason)[] AllowedGetDimensions =
        {
            ("Filters/CMiXColorEncoderLUTZ_TextureFX.sdsl", "The texel step of the table needs the size of the table."),
            ("Filters/CMiXDisplace_TextureFX.sdsl", "The step of Height is one map texel, so it needs the size of the map."),
            ("Filters/CMiXGlyph_TextureFX.sdsl", "The cell shape needs the size of the atlas."),
            ("Filters/CMiXMapColor2D_TextureFX.sdsl", "Soften needs the mip count of the map."),
        };

        private static readonly (string File, string Reason)[] AllowedOtherBase =
        {
            ("Filters/CMiXHeightShadowsMarch_TextureFX.sdsl", "The March output is data, with no Transform and no blend."),
            ("Filters/CMiXFeedback_TextureFX.sdsl", "It draws the trail buffer only. CMiXBlendTexture blends it on the input."),
        };

        [Fact]
        public void ViewSize_OutsideCompositionTexelIndex_IsNotFound()
        {
            var hits = AllShaders()
                .Where(file => !TileParamsFiles.Contains(Path.GetFileName(file)))
                .Where(file => ViewSize.IsMatch(WithoutTexelIndexCalls(Code(file))));

            AssertOnlyAllowed(hits, AllowedViewSize, "Use ViewSize only as an argument of CompositionTexelIndex, or add the file to the list with its reason:");
        }

        [Fact]
        public void TileRead_WithAWrappingSampler_IsNotFound()
        {
            var hits = AllShaders().Where(file => WrappedTileRead.IsMatch(Code(file)));

            AssertOnlyAllowed(hits, AllowedWrappedTileRead, "A tile is never wrapped. Read Texture0 and Texture1 with a clamp sampler, or add the file to the list with its reason:");
        }

        [Fact]
        public void FilterShader_WithItsOwnTexture_IsNotFound()
        {
            var hits = AllShaders()
                .Where(file => Relative(file).StartsWith("Filters/"))
                .Where(file => OwnTexture.IsMatch(Code(file)))
                .Select(Relative)
                .ToList();

            Assert.True(hits.Count == 0, "A filter reads Texture1 and Texture2: VL.Stride shows a built-in texture right after Input. Files: " + string.Join(", ", hits));
        }

        [Fact]
        public void Default_WithANegativeNumber_IsNotFound()
        {
            var hits = AllShaders().Where(file => NegativeDefault.IsMatch(Code(file))).Select(Relative).ToList();

            Assert.True(hits.Count == 0, "Remove the minus from the Default attribute. The parser of Stride refuses it. Set the value in the model:" + Environment.NewLine + string.Join(Environment.NewLine, hits));
        }

        [Fact]
        public void Base_AsAName_IsNotFound()
        {
            var hits = AllShaders().Where(file => BaseAsName.IsMatch(Code(file))).Select(Relative).ToList();

            Assert.True(hits.Count == 0, "Rename the local base. In SDSL base is the parent shader (E0001):" + Environment.NewLine + string.Join(Environment.NewLine, hits));
        }

        [Fact]
        public void Core_WithOverride_IsNotFound()
        {
            var hits = AllShaders().Where(file => OverrideCore.IsMatch(Code(file))).Select(Relative).ToList();

            Assert.True(hits.Count == 0, "Remove override before Core. It is a compile error (E0213):" + Environment.NewLine + string.Join(Environment.NewLine, hits));
        }

        [Fact]
        public void PositionStep_OutsideCommon_IsNotFound()
        {
            var hits = new List<string>();
            var files = AllShaders()
                .Where(file => Path.GetFileName(file).StartsWith(UberPrefix, StringComparison.Ordinal))
                .Where(file => !Relative(file).StartsWith(CommonFolder + "/", StringComparison.Ordinal));

            foreach (var file in files)
            {
                var lines = File.ReadAllLines(file);
                for (var i = 0; i < lines.Length; i++)
                {
                    var code = Comment.Replace(lines[i], " ");
                    if (HandWrittenPositionSteps.Any(step => code.Contains(step, StringComparison.Ordinal)))
                        hits.Add($"{Relative(file)}:{i + 1}: {lines[i].Trim()}");
                }
            }

            Assert.True(hits.Count == 0, "Use UVToPosition, PositionToUV or HeightsToUV of CMiXCompositionSpace:" + Environment.NewLine + string.Join(Environment.NewLine, hits));
        }

        [Fact]
        public void GetDimensions_OutsideCommon_IsNotFound()
        {
            var hits = UberShadersOutsideCommon().Where(file => Code(file).Contains("GetDimensions", StringComparison.Ordinal));

            AssertOnlyAllowed(hits, AllowedGetDimensions, "Use IsConnected of CMiXTileParams, or add the file to the list with its reason:");
        }

        [Fact]
        public void Tap_OutsideCommon_IsNotFound()
        {
            var hits = UberShadersOutsideCommon()
                .Where(file => Code(file).Contains("float4 Tap(", StringComparison.Ordinal))
                .Select(Relative)
                .ToList();

            Assert.True(hits.Count == 0, "Use Tap of CMiXFilterBase:" + Environment.NewLine + string.Join(Environment.NewLine, hits));
        }

        [Fact]
        public void Turn_OutsideCommon_IsNotFound()
        {
            var hits = UberShadersOutsideCommon()
                .Where(file => Code(file).Contains("float2 Turn(", StringComparison.Ordinal))
                .Select(Relative)
                .ToList();

            Assert.True(hits.Count == 0, "Use Turn of CMiXTurn:" + Environment.NewLine + string.Join(Environment.NewLine, hits));
        }

        [Fact]
        public void GoldenAngle_OutsideCommon_IsNotFound()
        {
            var hits = UberShadersOutsideCommon()
                .Where(file => Code(file).Contains("GoldenAngle", StringComparison.Ordinal))
                .Select(Relative)
                .ToList();

            Assert.True(hits.Count == 0, "Use VogelOffset of CMiXKernelReduce:" + Environment.NewLine + string.Join(Environment.NewLine, hits));
        }

        [Fact]
        public void Sample_WithoutALevel_IsNotFound()
        {
            var hits = UberShaders()
                .Where(file => SampleWithoutLevel.IsMatch(Code(file)))
                .Select(Relative)
                .ToList();

            Assert.True(hits.Count == 0, "Read with SampleLevel:" + Environment.NewLine + string.Join(Environment.NewLine, hits));
        }

        [Fact]
        public void Compute_InsideAForLoop_IsNotFound()
        {
            var hits = new List<string>();

            foreach (var file in UberShaders())
            {
                var lines = File.ReadAllLines(file);
                var depth = 0;
                var loopDepths = new Stack<int>();
                var loopOpens = false;

                for (var i = 0; i < lines.Length; i++)
                {
                    var code = Comment.Replace(lines[i], " ");
                    var isForLine = ForHeader.IsMatch(code);
                    if (isForLine)
                        loopOpens = true;

                    if ((isForLine || loopDepths.Count > 0) && code.Contains(ComputeCall, StringComparison.Ordinal))
                        hits.Add($"{Relative(file)}:{i + 1}: {lines[i].Trim()}");

                    foreach (var character in code)
                    {
                        if (character == '{')
                        {
                            depth++;
                            if (loopOpens)
                                loopDepths.Push(depth);
                            loopOpens = false;
                        }
                        else if (character == '}')
                        {
                            if (loopDepths.Count > 0 && loopDepths.Peek() == depth)
                                loopDepths.Pop();
                            depth--;
                        }
                    }

                    // A for line that ends with a semicolon holds its whole body.
                    if (isForLine && code.TrimEnd().EndsWith(';'))
                        loopOpens = false;
                }
            }

            Assert.True(hits.Count == 0, "Compute the pin once before the loop and keep it in a local:" + Environment.NewLine + string.Join(Environment.NewLine, hits));
        }

        [Fact]
        public void TextureFX_WithThePrefix_HasACategoryAndASummary()
        {
            var hits = UberShaders()
                .Where(file => file.EndsWith("_TextureFX.sdsl", StringComparison.Ordinal))
                .Where(file =>
                {
                    var code = Code(file);
                    return !code.Contains("[Category(", StringComparison.Ordinal) || !code.Contains("[Summary(", StringComparison.Ordinal);
                })
                .Select(Relative)
                .ToList();

            Assert.True(hits.Count == 0, "Add [Category(...)] and [Summary(...)]:" + Environment.NewLine + string.Join(Environment.NewLine, hits));
        }

        [Fact]
        public void UberShader_WithThePrefix_InheritsItsBase()
        {
            var wrong = new List<string>();
            var otherBase = new List<string>();

            foreach (var file in UberShaders())
            {
                var code = Code(file);
                var bases = Bases(code);

                if (file.EndsWith("_TextureFX.sdsl", StringComparison.Ordinal) && !bases.Any(UberBases.Contains))
                    otherBase.Add(file);

                if (TextureSource.IsMatch(code) && !bases.Contains("CMiXSourceBase"))
                    wrong.Add($"{Relative(file)} is a [TextureSource] and does not inherit CMiXSourceBase");
            }

            Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
            AssertOnlyAllowed(otherBase, AllowedOtherBase, $"Inherit one of {string.Join(", ", UberBases)}, or add the file to the list with its reason:");
        }

        [Fact]
        public void UberShader_WithThePrefix_KeepsTheKindOfItsBase()
        {
            var wrong = new List<string>();

            foreach (var file in UberShaders())
            {
                var code = Code(file);
                var bases = Bases(code);

                if (bases.Contains("CMiXSourceBase") && !TextureSource.IsMatch(code))
                    wrong.Add($"{Relative(file)} inherits CMiXSourceBase and is not a [TextureSource]");

                foreach (var name in OldBases.Where(bases.Contains))
                    wrong.Add($"{Relative(file)} inherits {name}. Use the CMiX base");
            }

            Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void ReadSwitch_OfCMiXValueRead_MatchesTheReadEnum()
        {
            var shaderCases = ReadCase.Matches(File.ReadAllText(CommonFile("CMiXValueRead.sdsl")))
                .Select(match => $"{match.Groups[1].Value} {match.Groups[2].Value}");
            var enumCases = Enum.GetValues<CMiX.Shaders.Read>()
                .Select(read => $"{(int)read} {read}");

            Assert.Equal(enumCases, shaderCases);
        }

        // White has no case: Noise handles it before SmoothNoise, and Fbm renders Value through the default.
        [Fact]
        public void KindSwitch_OfCMiXNoiseHash_MatchesTheNoiseKindEnum()
        {
            var shaderCases = ReadCase.Matches(File.ReadAllText(CommonFile("CMiXNoiseHash.sdsl")))
                .Select(match => $"{match.Groups[1].Value} {match.Groups[2].Value}");
            var enumCases = Enum.GetValues<CMiX.Shaders.NoiseKind>()
                .Where(kind => kind != CMiX.Shaders.NoiseKind.White)
                .Select(kind => $"{(int)kind} {kind}");

            Assert.Equal(enumCases, shaderCases);
        }

        // The two switches of the mixin, FromRgb and ToRgb, each list every space once.
        [Fact]
        public void SpaceSwitches_OfCMiXColorSpaceMath_MatchTheColorSpaceEnum()
        {
            var shaderCases = ReadCase.Matches(File.ReadAllText(CommonFile("CMiXColorSpaceMath.sdsl")))
                .Select(match => $"{match.Groups[1].Value} {match.Groups[2].Value}")
                .ToList();
            var enumCases = Enum.GetValues<CMiX.Shaders.ColorSpace>()
                .Select(space => $"{(int)space} {space}")
                .ToList();

            Assert.Equal(enumCases.Concat(enumCases), shaderCases);
        }

        [Fact]
        public void BlendSwitch_OfCMiXBlendModes_MatchesTheBlendModeEnum()
        {
            var shaderCases = BlendCase.Matches(File.ReadAllText(CommonFile("CMiXBlendModes.sdsl")))
                .Select(match => $"{match.Groups[1].Value} {match.Groups[2].Value}");
            var enumCases = Enum.GetValues<CMiX.Shaders.BlendMode>()
                .Select(mode => $"{(int)mode} {mode}");

            Assert.Equal(enumCases, shaderCases);
        }

        private static string CommonFile(string name)
        {
            var file = Path.Combine(RepositoryRoot(), CommonFolder, name);
            Assert.True(File.Exists(file), $"The shader {CommonFolder}/{name} is missing.");
            return file;
        }

        private static void AssertOnlyAllowed(IEnumerable<string> files, (string File, string Reason)[] allowed, string message)
        {
            var hits = files.Select(Relative).ToList();
            var wrong = hits.Where(hit => !allowed.Any(a => hit.EndsWith(a.File, StringComparison.Ordinal))).ToList();
            var stale = allowed.Where(a => !hits.Any(hit => hit.EndsWith(a.File, StringComparison.Ordinal))).Select(a => a.File).ToList();

            Assert.True(wrong.Count == 0, message + Environment.NewLine + string.Join(Environment.NewLine, wrong));
            Assert.True(stale.Count == 0, "Take these out of the list, they no longer break the rule:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }

        private static List<string> AllShaders()
        {
            var engine = Shaders(EngineFolder);
            Assert.True(engine.Count > 0, $"The scan found no shader in {EngineFolder}. The scan is broken.");
            return engine;
        }

        // The uber files and their bases and mixins: the files whose name starts with the prefix.
        private static List<string> UberShaders()
        {
            return Shaders(EngineFolder)
                .Where(file => Path.GetFileName(file).StartsWith(UberPrefix, StringComparison.Ordinal))
                .ToList();
        }

        private static List<string> UberShadersOutsideCommon()
        {
            return UberShaders()
                .Where(file => !Relative(file).StartsWith(CommonFolder + "/", StringComparison.Ordinal))
                .ToList();
        }

        private static List<string> Shaders(string folder)
        {
            var path = Path.Combine(RepositoryRoot(), folder);
            if (!Directory.Exists(path))
                return new List<string>();

            return Directory.EnumerateFiles(path, "*.sdsl", SearchOption.AllDirectories).ToList();
        }

        private static string Code(string file) => Comment.Replace(File.ReadAllText(file), " ");

        private static List<string> Bases(string code)
        {
            var match = ShaderBases.Match(code);
            if (!match.Success)
                return new List<string>();

            return match.Groups[1].Value
                .Split(',')
                .Select(name => Regex.Replace(name, @"<.*", "").Trim())
                .ToList();
        }

        // Blanks the arguments of every CompositionTexelIndex call.
        private static string WithoutTexelIndexCalls(string code)
        {
            var result = code.ToCharArray();
            var start = code.IndexOf(TexelIndexCall, StringComparison.Ordinal);

            while (start >= 0)
            {
                var depth = 1;
                var index = start + TexelIndexCall.Length;
                for (; index < code.Length && depth > 0; index++)
                {
                    if (code[index] == '(')
                        depth++;
                    else if (code[index] == ')')
                        depth--;
                    else
                        result[index] = ' ';
                }

                start = code.IndexOf(TexelIndexCall, index, StringComparison.Ordinal);
            }

            return new string(result);
        }

        private static string Relative(string file) => Path.GetRelativePath(RepositoryRoot(), file).Replace('\\', '/');

        private static string RepositoryRoot()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, EngineFolder)))
                    return dir.FullName;
            }

            throw new DirectoryNotFoundException($"Could not find {EngineFolder} above {AppContext.BaseDirectory}");
        }
    }
}
