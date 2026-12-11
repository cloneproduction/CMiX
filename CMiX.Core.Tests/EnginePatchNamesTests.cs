// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Core.Tests
{
    // A Core name that an engine patch holds must stay a type, a member or a namespace of CMiX.Core.
    // A move or a rename in CMiX.Core that breaks a name turns a node red in vvvv.
    // Set CMIX_PARENT_PATCHES to a folder of .vl files to read the patches of the parent repository too.
    public class EnginePatchNamesTests
    {
        private const string FolderVariable = "CMIX_PARENT_PATCHES";

        private static readonly string[] EnginePatches =
        {
            "CMiX.Engine/CMiX_ENGINE.vl",
            "CMiX.Engine/CMiX_ENGINE.Definitions.vl",
        };

        // Names of old builds that the patches still hold. Take a name out when the owner cleans the patch.
        private static readonly HashSet<string> Unresolved = new(StringComparer.Ordinal)
        {
            "CMiX.Core.Animations",
            "CMiX.Core.Animations.BeatSteps",
            "CMiX.Core.Animations.Easing",
            "CMiX.Core.Animations.Quantize",
            "CMiX.Core.Assets.Materials.MaterialSettings",
            "CMiX.Core.Colors.Modifiers.ColorPaletteModifier",
            "CMiX.Core.Compositing.Entity",
            "CMiX.Core.Compositing.TextEntity",
            "CMiX.Core.Modifiers",
            "CMiX.Core.Modifiers.IModifiable",
            "CMiX.Core.Modifiers.ModifierModeSelector",
            "CMiX.Core.Modulation.CircularSpreadModifier",
            "CMiX.Core.Modulation.GridModifier",
            "CMiX.Core.Modulation.RotationModifier",
            "CMiX.Core.Modulation.ScaleModifier",
            "CMiX.Core.Presentation.ViewModels",
            "CMiX.Core.Presentation.ViewModels.AmbientOcclusion",
            "CMiX.Core.Presentation.ViewModels.Beat.MasterBeat",
            "CMiX.Core.Presentation.ViewModels.Blur",
            "CMiX.Core.Presentation.ViewModels.BubbleNoise",
            "CMiX.Core.Presentation.ViewModels.Components.Layer",
            "CMiX.Core.Presentation.ViewModels.DirectionXYZ",
            "CMiX.Core.Presentation.ViewModels.Easing",
            "CMiX.Core.Presentation.ViewModels.Echo",
            "CMiX.Core.Presentation.ViewModels.Edge",
            "CMiX.Core.Presentation.ViewModels.Feedback",
            "CMiX.Core.Presentation.ViewModels.Gradient",
            "CMiX.Core.Presentation.ViewModels.HSCB",
            "CMiX.Core.Presentation.ViewModels.Invert",
            "CMiX.Core.Presentation.ViewModels.MaskMode",
            "CMiX.Core.Presentation.ViewModels.Mesh",
            "CMiX.Core.Presentation.ViewModels.SamplerState",
            "CMiX.Core.Presentation.ViewModels.TransformSRT",
            "CMiX.Core.Presentation.ViewModels.TriColor",
            "CMiX.Core.Presentation.ViewModels.TypeWriter",
            "CMiX.Core.Presentation.ViewModels.VideoPlayer",
            "CMiX.Core.Text.Modifiers.SplitModifier",
            "CMiX.Core.Texturing.Sampling.SamplerState",
            "CMiX.Core.Transformation.Modifiers.ISpreadableModifier",
            "CMiX.Core.ViewModels.Mesh",
        };

        private const string NextStep =
            "Run build/check-patch.ps1 one time, at the end of the work, and give the owner its result.";

        private static IEnumerable<string> PatchFiles()
        {
            var root = RepositoryRoot.Find();
            foreach (var patch in EnginePatches)
                yield return Path.Combine(root, patch);

            var folder = Environment.GetEnvironmentVariable(FolderVariable);
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                yield break;

            foreach (var file in Directory.GetFiles(folder, "*.vl"))
                yield return file;
        }

        private static string Report<T>(string kind, IReadOnlyCollection<T> broken)
        {
            var list = string.Join(Environment.NewLine, broken);
            return $"{broken.Count} {kind} of the engine patches do not resolve:{Environment.NewLine}{list}{Environment.NewLine}{NextStep}";
        }

        [Fact]
        public void Names_OfTheEnginePatches_ResolveInCore()
        {
            var names = PatchNames.Of(PatchFiles());

            var broken = names.Where(name => !Unresolved.Contains(name) && !CoreNames.Resolves(name)).ToList();

            Assert.NotEmpty(names);
            Assert.True(broken.Count == 0, Report("Core names", broken));
        }

        [Fact]
        public void PinnedTypes_OfTheEnginePatches_ResolveInCore()
        {
            var pins = PatchNames.PinnedTypesOf(PatchFiles());

            var broken = pins.Where(pin => !Unresolved.Contains(pin) && !CoreNames.Resolves(pin)).ToList();

            Assert.True(pins.Count > 10, $"Only {pins.Count} pinned types were found. The search is broken.");
            Assert.True(broken.Count == 0, Report("pinned types", broken));
        }

        [Fact]
        public void Unresolved_Names_StillDoNotResolve()
        {
            var stale = Unresolved.Where(CoreNames.Resolves).OrderBy(name => name, StringComparer.Ordinal).ToList();

            Assert.True(stale.Count == 0,
                $"{stale.Count} names of Unresolved resolve now. Take them out of the list:{Environment.NewLine}{string.Join(Environment.NewLine, stale)}");
        }

        [Fact]
        public void Members_OfTheEnginePatches_ResolveInCore()
        {
            var members = PatchNames.MembersOf(PatchFiles()).Where(member => !Unresolved.Contains(member.Category)).ToList();

            var broken = members.Where(member => !CoreNames.ResolvesMember(member)).ToList();

            Assert.True(members.Count > 200, $"Only {members.Count} members were found. The search is broken.");
            Assert.True(broken.Count == 0, Report("members", broken));
        }
    }
}
