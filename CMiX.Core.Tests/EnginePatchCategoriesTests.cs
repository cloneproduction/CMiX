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
            var wrong = NamesOf(engineClass => !HasCoreClass(engineClass));

            Assert.True(wrong.Count == 0, Report("engine classes have no CMiX.Core class of the same name", wrong));
        }

        [Fact]
        public void Categories_OfTheEngineClasses_AreTheNamespacesOfCore()
        {
            var wrong = ReadClasses().Where(IsMisplaced).Select(Describe).ToList();

            Assert.True(wrong.Count == 0, Report("engine classes are not in the category of their CMiX.Core class", wrong));
        }
    }
}
