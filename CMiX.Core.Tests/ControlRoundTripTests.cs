using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    // Every value of a control with a model must survive a save and a load. A value that is
    // missing from ToModel or FromModel comes back with its default and fails here.
    public class ControlRoundTripTests
    {
        public static IEnumerable<object[]> Types() =>
            typeof(ControlFactory).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition)
                .Where(t => typeof(IControl).IsAssignableFrom(t))
                .Where(t => t.Assembly.GetType(t.FullName + "Model") != null)
                .OrderBy(t => t.Name, StringComparer.Ordinal)
                .Select(t => new object[] { t });

        private static ControlFactory CreateFactory() =>
            TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        [Fact]
        public void Types_OfTheCoreAssembly_HoldEveryControlWithAModel()
        {
            Assert.True(Types().Count() > 80, $"Only {Types().Count()} control types were found.");
        }

        [Theory]
        [MemberData(nameof(Types))]
        public void FromModel_OfToModel_KeepsEveryValue(Type type)
        {
            var control = CreateFactory().Create(type);
            var before = ValueWalker.Collect(control);
            var n = 0;
            foreach (var value in before.Values)
                value.Change(n++);

            var model = control.ToModel();
            var loaded = CreateFactory().Create(model);
            var after = ValueWalker.Collect(loaded);

            // A part has no saved ID. The item that holds it gives it one.
            var isItem = model is IItemModel;
            if (isItem)
                Assert.Equal(control.ID, loaded.ID);
            foreach (var (path, value) in before)
            {
                Assert.True(after.ContainsKey(path), $"{path} is missing after the load.");
                Assert.True(Equals(value.Value, after[path].Value),
                    $"{path} was {value.Value} before the save and {after[path].Value} after the load.");
                if (isItem)
                    Assert.True(value.ID == after[path].ID, $"{path} has another ID after the load.");
            }
        }

        [Fact]
        public void FromModel_WithAPresetName_KeepsIt()
        {
            var model = (MosaicModel)CreateFactory().Create(typeof(Mosaic)).ToModel();
            model.PresetName = "X";

            var loaded = (MosaicModel)CreateFactory().Create(model).ToModel();

            Assert.Equal("X", loaded.PresetName);
        }
    }
}
