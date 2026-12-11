// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Core.Tests
{
    // The engine finds a class by the name of its CMiX.Core class: a wrong name gives no item in the engine.
    // A class in CMiX.Engine.X of the patch is the engine side of the class in CMiX.Core.X.
    public class EnginePatchCategoriesTests
    {
        private const string Definitions = "CMiX.Engine/CMiX_ENGINE.Definitions.vl";

        // Engine classes with no CMiX.Core class of the same name. Take a name out when the owner renames it in the patch.
        private static readonly HashSet<string> WithoutCoreClass = new(StringComparer.Ordinal)
        {
        };

        // Engine classes that are not in the category of their CMiX.Core class. Take a name out when the owner moves it.
        private static readonly HashSet<string> Misplaced = new(StringComparer.Ordinal)
        {
            "CMiX.Engine.Animations.BeatLFOModulator",
            "CMiX.Engine.Animations.BeatRandomModulator",
            "CMiX.Engine.Animations.BeatStepModulator",
            "CMiX.Engine.Animations.FFTModulator",
            "CMiX.Engine.Animations.IntegratorModulator",
            "CMiX.Engine.Animations.LFOModulator",
            "CMiX.Engine.Animations.RandomModulator",
            "CMiX.Engine.Animations.RedisBoolModulator",
            "CMiX.Engine.Animations.RedisFloatModulator",
            "CMiX.Engine.Animations.RedisIntModulator",
            "CMiX.Engine.Animations.TrackingModulator",
            "CMiX.Engine.Assets.Image",
            "CMiX.Engine.Assets.SequencePlayer",
            "CMiX.Engine.Assets.TypeWriter",
            "CMiX.Engine.Assets.VideoIn",
            "CMiX.Engine.Assets.VideoPlayer",
            "CMiX.Engine.Colors.ColorModifier",
            "CMiX.Engine.Compositing.Color",
            "CMiX.Engine.Compositing.ColorPaletteModifier",
            "CMiX.Engine.Compositing.Entity",
            "CMiX.Engine.Compositing.FullscreenQuad",
            "CMiX.Engine.Compositing.TextEntity",
            "CMiX.Engine.Layering.RenderRandomEntityModifier",
            "CMiX.Engine.Rendering.Camera",
            "CMiX.Engine.Rendering.LightEntity",
            "CMiX.Engine.Rendering.Modifiers.OrbitModifier",
            "CMiX.Engine.Rendering.Modifiers.TargetModifier",
            "CMiX.Engine.Rendering.Modifiers.ZoomModifier",
            "CMiX.Engine.Transformation.AlphaModifier",
            "CMiX.Engine.Transformation.BillboardModifier",
            "CMiX.Engine.Transformation.CircularSpreadModifier",
            "CMiX.Engine.Transformation.ComposableVisibilityModifier",
            "CMiX.Engine.Transformation.FlipModifier",
            "CMiX.Engine.Transformation.GridModifier",
            "CMiX.Engine.Transformation.LinearModifier",
            "CMiX.Engine.Transformation.RotationModifier",
            "CMiX.Engine.Transformation.ScaleModifier",
            "CMiX.Engine.Transformation.SplitModifier",
            "CMiX.Engine.Transformation.TexCoordModifier",
            "CMiX.Engine.Transformation.TransformSRTModifier",
            "CMiX.Engine.Transformation.TranslateModifier",
            "CMiX.Engine.Transformation.VisibilityModifier",
        };

        private static readonly ILookup<string, string> CoreNamespaces = typeof(IControl).Assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsNested && typeof(IControl).IsAssignableFrom(type))
            .ToLookup(type => type.Name, type => type.Namespace);

        private static IReadOnlyList<EngineClass> ReadClasses() =>
            EngineClasses.Of(Path.Combine(RepositoryRoot.Find(), Definitions));

        private static bool HasCoreClass(EngineClass engineClass) => CoreNamespaces.Contains(engineClass.Name);

        private static bool IsMisplaced(EngineClass engineClass)
        {
            var coreNamespace = engineClass.Category.Replace("CMiX.Engine", "CMiX.Core");
            return HasCoreClass(engineClass) && !CoreNamespaces[engineClass.Name].Contains(coreNamespace);
        }

        private static List<string> NamesOf(Func<EngineClass, bool> isWrong) =>
            ReadClasses().Where(isWrong).Select(engineClass => engineClass.ToString()).ToList();

        private static string Describe(EngineClass engineClass) =>
            $"{engineClass} (CMiX.Core: {string.Join(", ", CoreNamespaces[engineClass.Name])})";

        private static string Report(string problem, IReadOnlyCollection<string> names) =>
            $"{names.Count} {problem}:{Environment.NewLine}{string.Join(Environment.NewLine, names)}";

        [Fact]
        public void Classes_OfTheEnginePatch_AreFound()
        {
            var count = ReadClasses().Count;

            Assert.True(count > 50, $"Only {count} engine classes were found. The search is broken.");
        }

        [Fact]
        public void Names_OfTheEngineClasses_AreNamesOfCoreClasses()
        {
            var wrong = NamesOf(engineClass => !HasCoreClass(engineClass)).Except(WithoutCoreClass).ToList();

            Assert.True(wrong.Count == 0, Report("engine classes have no CMiX.Core class of the same name", wrong));
        }

        [Fact]
        public void Categories_OfTheEngineClasses_AreTheNamespacesOfCore()
        {
            var wrong = ReadClasses()
                .Where(engineClass => IsMisplaced(engineClass) && !Misplaced.Contains(engineClass.ToString()))
                .Select(Describe)
                .ToList();

            Assert.True(wrong.Count == 0, Report("engine classes are not in the category of their CMiX.Core class", wrong));
        }

        [Fact]
        public void WithoutCoreClass_Names_AreStillWrong()
        {
            var stale = WithoutCoreClass.Except(NamesOf(engineClass => !HasCoreClass(engineClass))).ToList();

            Assert.True(stale.Count == 0, Report("names of WithoutCoreClass are right now. Take them out of the list", stale));
        }

        [Fact]
        public void Misplaced_Names_AreStillWrong()
        {
            var stale = Misplaced.Except(NamesOf(IsMisplaced)).ToList();

            Assert.True(stale.Count == 0, Report("names of Misplaced are right now. Take them out of the list", stale));
        }
    }
}
