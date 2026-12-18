// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Presets
{
    // Pins that the README of the shader library names the factory presets that exist.
    public class PresetCoverageTests
    {
        private const string ReadmePath = "CMiX.Engine/shaders/TextureFX/README.md";
        private static readonly string[] ModelNamespaces = { "CMiX.Core.Texturing.Filters.", "CMiX.Core.Texturing.Sources." };

        // The README sections whose model has another name.
        private static readonly Dictionary<string, string> SectionModelNames = new()
        {
            ["Glyph"] = "Ascii",
            ["Quantize"] = "Dither",
            ["DropShadow"] = "Shadow",
            ["Transform"] = "TransformTexture",
            ["Checkerboard"] = "CheckerBoard",
        };

        // The Blend section is the Blend stage of every filter: BlendModel is not a filter.
        private static readonly HashSet<string> SkippedSections = new() { "Blend" };

        // The README rows with no factory preset. The reason of each group is in the comment above it.
        // The test fails when a row here is no longer a miss: remove it then.
        private static readonly HashSet<string> Expected = new()
        {
            // F1: TransformTexture has the one preset Default, the identity.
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
            // F4: ColorGrading has the one preset Default.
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
            "Kuwahara: PolynomalWeighting",
        };

        [Fact]
        public void For_EveryPresetRowOfTheReadme_HasAFactoryPresetOfTheSameName()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();
            var misses = new HashSet<string>();

            foreach (var row in ReadmePresetRows())
            {
                if (SkippedSections.Contains(row.Section))
                    continue;
                var type = ModelType(SectionModelName(row.Section));
                if (type is null)
                    continue;
                var names = presets.For(type).Select(preset => preset.Name).ToList();
                foreach (var name in RowPresetNames(row.RowName))
                {
                    if (!names.Any(presetName => Matches(row.Section, name, presetName)))
                        misses.Add($"{row.Section}: {name}");
                }
            }

            var unexpected = misses.Except(Expected).ToList();
            var fixedMisses = Expected.Except(misses).ToList();
            Assert.True(unexpected.Count == 0, "New misses: " + string.Join(", ", unexpected));
            Assert.True(fixedMisses.Count == 0, "No longer a miss, remove from Expected: " + string.Join(", ", fixedMisses));
        }

        private sealed record ReadmeRow(string Section, string RowName);

        private static IEnumerable<ReadmeRow> ReadmePresetRows()
        {
            var inPresets = false;
            var section = "";
            foreach (var line in File.ReadAllLines(Path.Combine(RepositoryRoot.Find(), ReadmePath)))
            {
                if (line.StartsWith("## ", StringComparison.Ordinal))
                    inPresets = line == "## Uber presets";
                if (!inPresets)
                    continue;
                if (line.StartsWith("### ", StringComparison.Ordinal))
                    section = line.Substring(4).Trim();
                else if (IsPresetRow(line))
                    yield return new ReadmeRow(section, line.Split('|')[1].Trim());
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

        private static bool Matches(string section, string rowName, string presetName)
        {
            if (Normalize(rowName) == Normalize(presetName))
                return true;
            if (WithoutFilterName(section, rowName) == Normalize(presetName))
                return true;
            var rowTail = WithoutFirstWord(rowName);
            if (rowTail.Length > 0 && Normalize(rowTail) == Normalize(presetName))
                return true;
            var presetTail = WithoutFirstWord(presetName);
            if (rowTail.Length == 0 || presetTail.Length == 0)
                return false;
            return Normalize(rowTail) == Normalize(presetTail);
        }

        // A preset name drops the name of its filter. A row with only the filter name is the preset Default.
        private static string WithoutFilterName(string section, string rowName)
        {
            var name = Normalize(rowName);
            name = name.Replace(Normalize(section), "");
            name = name.Replace(Normalize(SectionModelName(section)), "");
            if (name.Length == 0)
                return "default";
            return name;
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
            ModelNamespaces
                .Select(ns => typeof(FactoryPresets).Assembly.GetType(ns + modelName + "Model"))
                .FirstOrDefault(type => type is not null);
    }
}
