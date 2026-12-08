// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests
{
    // Pins that the coverage table and the README name the factory presets that exist.
    public class PresetCoverageTests
    {
        private const string CoverageTablePath = "docs/plans/preset-coverage.md";
        private const string ReadmePath = "CMiX.Engine/shaders/TextureFX/README.md";
        private const string ModelNamespace = "CMiX.Core.Texturing.Filters.";

        // The README sections whose model has another name.
        private static readonly Dictionary<string, string> SectionModelNames = new()
        {
            ["Glyph"] = "Ascii",
            ["Quantize"] = "Dither",
            ["DropShadow"] = "Shadow",
            ["Transform"] = "TransformTexture",
        };

        // The Blend section is the Blend stage of every filter: BlendModel is not a filter.
        private static readonly HashSet<string> SkippedSections = new() { "Blend" };

        // The README rows with no factory preset, each with its finding in docs/plans/preset-coverage.md.
        // The test fails when a row here is no longer a miss: remove it then.
        private static readonly HashSet<string> Expected = new()
        {
            // F1: the default TransformTexture is the identity, no preset.
            "Transform: Transform",
            "Transform: TransformSRT",
            "Transform: Translate",
            "Transform: Rotate",
            "Transform: Scale",
            "Transform: AddonCrop",
            // F2: Mix is the Opacity of the Studio Blend. One value or four: the owner decides in the patch.
            "Displace: DisplaceChannel Red",
            "Displace: DisplaceChannel Green",
            "Displace: DisplaceChannel Blue",
            "Displace: DisplaceChannel Alpha",
            "Displace: DisplaceChannel RedGreen",
            "Displace: DisplaceChannel RedBlue",
            "Displace: DisplaceChannel GreenBlue",
            // F4: ColorGrading does what its name says, no preset.
            "ColorGrading: ColorGrading",
            "ColorGrading: HSCB",
            "ColorGrading: Levels",
            "ColorGrading: Vibrance",
            "ColorGrading: Bias",
            "ColorGrading: Invert",
            "ColorGrading: Clamp",
            // F5: the preset names of the old Studio filters differ from the README names by more than spaces and case.
            "Wave: Wave_Warp_Sine",
            "Wave: Wave_Warp_Triangle",
            "Wave: Wave_Warp_Square",
            "Wave: Wave_Warp_Saw",
            "Wave: Wave_Warp_Noise",
            "Edge: Edge_MotorSaw",
            "Edge: Edge_AieKick",
            "Kuwahara: PolynomalWeighting",
        };

        [Fact]
        public void For_EveryRowOfTheCoverageTable_HoldsTheFactoryPreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();
            var misses = new List<string>();

            foreach (var line in File.ReadAllLines(RepositoryFile(CoverageTablePath)))
            {
                if (!line.StartsWith("| `", StringComparison.Ordinal))
                    continue;
                var cells = line.Split('|');
                var cell = cells[5].Trim();
                if (cell.StartsWith("none", StringComparison.Ordinal))
                    continue;
                foreach (var (modelName, presetName) in FactoryPresetNames(cell))
                {
                    var type = ModelType(modelName);
                    if (type == null)
                    {
                        misses.Add($"{cells[1].Trim()}: no model type {modelName}Model");
                        continue;
                    }
                    if (presets.For(type).All(preset => preset.Name != presetName))
                        misses.Add($"{cells[1].Trim()}: {modelName}Presets has no preset {presetName}");
                }
            }

            Assert.True(misses.Count == 0, string.Join(Environment.NewLine, misses));
        }

        [Fact]
        public void For_EveryPresetRowOfTheReadme_HasAFactoryPresetOfTheSameName()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();
            var misses = new HashSet<string>();

            foreach (var (section, rowName) in ReadmePresetRows())
            {
                if (SkippedSections.Contains(section))
                    continue;
                var type = ModelType(SectionModelName(section));
                if (type == null)
                    continue;
                var names = presets.For(type).Select(preset => preset.Name).ToList();
                foreach (var name in RowPresetNames(rowName))
                {
                    if (!names.Any(presetName => Matches(name, presetName)))
                        misses.Add($"{section}: {name}");
                }
            }

            var unexpected = misses.Except(Expected).ToList();
            var fixedMisses = Expected.Except(misses).ToList();
            Assert.True(unexpected.Count == 0, "New misses: " + string.Join(", ", unexpected));
            Assert.True(fixedMisses.Count == 0, "No longer a miss, remove from Expected: " + string.Join(", ", fixedMisses));
        }

        // Reads "`XPresets` Name, Name; tail" into (X, Name) pairs. A part that holds "finding" is skipped.
        private static IEnumerable<(string ModelName, string PresetName)> FactoryPresetNames(string cell)
        {
            var end = cell.IndexOf('`', 1);
            var modelName = cell.Substring(1, end - 1).Replace("Presets", "");
            var rest = cell.Substring(end + 1);
            foreach (var part in rest.Split(';'))
            {
                if (part.Contains("finding", StringComparison.Ordinal))
                    continue;
                foreach (var name in part.Split(", "))
                    yield return (modelName, name.Trim());
            }
        }

        private static IEnumerable<(string Section, string RowName)> ReadmePresetRows()
        {
            var inPresets = false;
            var section = "";
            foreach (var line in File.ReadAllLines(RepositoryFile(ReadmePath)))
            {
                if (line.StartsWith("## ", StringComparison.Ordinal))
                    inPresets = line == "## Uber presets";
                if (!inPresets)
                    continue;
                if (line.StartsWith("### ", StringComparison.Ordinal))
                    section = line.Substring(4).Trim();
                else if (IsPresetRow(line))
                    yield return (section, line.Split('|')[1].Trim());
            }
        }

        private static bool IsPresetRow(string line)
        {
            if (!line.StartsWith("| ", StringComparison.Ordinal))
                return false;
            if (line.StartsWith("| Preset ", StringComparison.Ordinal))
                return false;
            return true;
        }

        // "DisplaceChannel Hue, Saturation" gives "DisplaceChannel Hue" and "DisplaceChannel Saturation".
        private static IEnumerable<string> RowPresetNames(string rowName)
        {
            if (!rowName.Contains(", ", StringComparison.Ordinal))
            {
                yield return rowName;
                yield break;
            }
            var space = rowName.IndexOf(' ');
            var prefix = rowName.Substring(0, space);
            foreach (var part in rowName.Substring(space + 1).Split(", "))
                yield return prefix + " " + part.Trim();
        }

        private static bool Matches(string rowName, string presetName)
        {
            if (Normalize(rowName) == Normalize(presetName))
                return true;
            var rowTail = WithoutFirstWord(rowName);
            var presetTail = WithoutFirstWord(presetName);
            if (rowTail.Length == 0 || presetTail.Length == 0)
                return false;
            return Normalize(rowTail) == Normalize(presetTail);
        }

        private static string WithoutFirstWord(string name)
        {
            var space = name.IndexOf(' ');
            if (space < 0)
                return "";
            return name.Substring(space + 1);
        }

        private static string Normalize(string name) =>
            name.Replace(" ", "").Replace("_", "").ToLowerInvariant();

        private static string SectionModelName(string section)
        {
            if (SectionModelNames.TryGetValue(section, out var modelName))
                return modelName;
            return section;
        }

        private static Type ModelType(string modelName) =>
            typeof(FactoryPresets).Assembly.GetType(ModelNamespace + modelName + "Model");

        private static string RepositoryFile(string relativePath)
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, relativePath);
                if (File.Exists(candidate))
                    return candidate;
            }
            throw new FileNotFoundException($"Could not find {relativePath} above {AppContext.BaseDirectory}");
        }
    }
}
