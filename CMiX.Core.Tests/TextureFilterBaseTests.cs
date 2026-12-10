// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    // Every filter binds its values to the modulators of its own list. A new filter is found by reflection.
    public class TextureFilterBaseTests
    {
        public static IEnumerable<object[]> FilterTypes() =>
            typeof(TextureFilterBase).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(TextureFilterBase).IsAssignableFrom(t))
                .OrderBy(t => t.Name, StringComparer.Ordinal)
                .Select(t => new object[] { t });

        public static IEnumerable<object[]> FilterTypesWithSelectors() =>
            FilterTypes().Where(row => Create((Type)row[0]).TextureSelectors.Any());

        private static TextureFilterBase Create(Type type) =>
            (TextureFilterBase)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

        private static T AddModulator<T>(TextureFilterBase filter) where T : IModulator
        {
            filter.ModulatorManager.AddItem(typeof(T));
            return (T)filter.ModulatorManager.ManagerData.Items[^1];
        }

        private static void Bind(ModulatableValue<float> value, IModulator modulator) =>
            value.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));

        [Fact]
        public void FilterTypes_OfTheCoreAssembly_HoldEveryFilter()
        {
            var types = FilterTypes().Select(row => (Type)row[0]).ToList();

            Assert.True(types.Count >= 21, $"Only {types.Count} filter types were found.");
            Assert.Contains(typeof(Blur), types);
            Assert.Contains(typeof(SetAlpha), types);
        }

        [Fact]
        public void FilterTypesWithSelectors_OfTheCoreAssembly_HoldEveryFilterWithASelector()
        {
            var types = FilterTypesWithSelectors().Select(row => (Type)row[0]).ToList();

            Assert.Equal(12, types.Count);
            Assert.Contains(typeof(SetAlpha), types);
            Assert.Contains(typeof(SiftHSV), types);
        }

        [Fact]
        public void TextureSelectors_OfEveryFilter_HoldEveryPrefabManagerProperty()
        {
            foreach (var type in FilterTypes().Select(row => (Type)row[0]))
            {
                var filter = Create(type);
                var selectors = filter.TextureSelectors.ToList();
                // ModulatorManager holds the modulators of the filter, not a texture.
                var managers = type.GetProperties()
                    .Where(p => typeof(PrefabManager).IsAssignableFrom(p.PropertyType) && p.Name != nameof(TextureFilterBase.ModulatorManager));

                foreach (var property in managers)
                    Assert.True(selectors.Contains((PrefabManager)property.GetValue(filter)), $"{type.Name}.{property.Name} is not in TextureSelectors.");
            }
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void TextureSelectors_OfEveryFilterAndItsModel_HaveTheSameCount(Type type)
        {
            var filter = Create(type);
            var model = (ITextureFilterModel)filter.ToModel();

            Assert.Equal(filter.TextureSelectors.Count(), model.TextureSelectors().Count());
        }

        [Fact]
        public void FilterModelTypes_OfTheCoreAssembly_DeriveFromTextureFilterModel()
        {
            var modelTypes = typeof(TextureFilterModel).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(ITextureFilterModel).IsAssignableFrom(t))
                .ToList();

            Assert.True(modelTypes.Count >= 66, $"Only {modelTypes.Count} filter model types were found.");
            Assert.All(modelTypes, t => Assert.True(t.IsSubclassOf(typeof(TextureFilterModel)), $"{t.Name} does not derive from TextureFilterModel."));
        }

        [Theory]
        [MemberData(nameof(FilterTypesWithSelectors))]
        public void CompositionID_OfAFilterWithSelectors_ReachesEverySelector(Type type)
        {
            var filter = Create(type);
            var compositionID = Guid.NewGuid();

            filter.CompositionID = compositionID;

            Assert.All(filter.TextureSelectors, selector => Assert.Equal(compositionID, selector.CompositionID));
        }

        [Theory]
        [MemberData(nameof(FilterTypesWithSelectors))]
        public void Dispose_OfAFilterWithSelectors_EmptiesEverySelector(Type type)
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var filter = (TextureFilterBase)factory.Create(type);
            foreach (var selector in filter.TextureSelectors)
            {
                selector.AddExistingItem(factory.Create(typeof(Gradient)));
                Assert.Single(selector.ManagerData.Items);
            }

            filter.Dispose();

            Assert.All(filter.TextureSelectors, selector => Assert.Empty(selector.ManagerData.Items));
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void SetModulatorCommand_OnEveryValue_BindsTheModulator(Type type)
        {
            var filter = Create(type);
            var modulator = AddModulator<RandomModulator>(filter);

            foreach (var value in filter.Bindables)
                Bind(value, modulator);

            Assert.All(filter.Bindables, value =>
            {
                Assert.Equal(modulator.ID, value.ModulatorID);
                Assert.Same(modulator, value.BoundModulator);
            });
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void FromModel_OfABoundFilter_BindsEveryValueToTheLoadedModulator(Type type)
        {
            var filter = Create(type);
            var modulator = AddModulator<RandomModulator>(filter);
            foreach (var value in filter.Bindables)
                Bind(value, modulator);

            var loaded = Create(type);
            loaded.FromModel(filter.ToModel());

            var loadedModulator = Assert.IsType<RandomModulator>(Assert.Single(loaded.ModulatorManager.ManagerData.Items));
            Assert.Equal(filter.Bindables.Count, loaded.Bindables.Count);
            Assert.All(loaded.Bindables, value => Assert.Same(loadedModulator, value.BoundModulator));
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void RemoveItem_OfABoundModulator_UnbindsEveryValue(Type type)
        {
            var filter = Create(type);
            var modulator = AddModulator<RandomModulator>(filter);
            foreach (var value in filter.Bindables)
                Bind(value, modulator);

            filter.ModulatorManager.RemoveItem(modulator);

            Assert.All(filter.Bindables, value =>
            {
                Assert.Null(value.ModulatorID);
                Assert.Null(value.BoundModulator);
            });
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void Move_OfTwoBoundModulators_KeepsEveryBinding(Type type)
        {
            var filter = Create(type);
            var first = AddModulator<BeatRandomModulator>(filter);
            var second = AddModulator<BeatRandomModulator>(filter);
            for (var i = 0; i < filter.Bindables.Count; i++)
                Bind(filter.Bindables[i], i % 2 == 0 ? first : second);

            filter.ModulatorManager.ManagerData.Items.Move(0, 1);

            for (var i = 0; i < filter.Bindables.Count; i++)
            {
                var expected = i % 2 == 0 ? first : second;
                Assert.Equal(expected.ID, filter.Bindables[i].ModulatorID);
                Assert.Same(expected, filter.Bindables[i].BoundModulator);
            }
        }

        private static List<PropertyInfo> DeclaredValues(Type type, Func<Type, bool> valueType) =>
            type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.PropertyType.IsGenericType
                    && p.PropertyType.GetGenericTypeDefinition() == typeof(GenericValue<>)
                    && valueType(p.PropertyType.GetGenericArguments()[0]))
                .ToList();

        private static string LabelOf(string propertyName) => LabelText.Of(propertyName);

        private static void AssertHoldsEvery(TextureFilterBase filter, List<PropertyInfo> properties, List<object> listed)
        {
            Assert.Equal(properties.Count, listed.Count);
            foreach (var property in properties)
            {
                var value = property.GetValue(filter);
                Assert.True(listed.Any(item => ReferenceEquals(item, value)), $"{filter.GetType().Name}.{property.Name} is not in the list.");
            }
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void Labels_OfEveryEnumMember_AreTheNamesOfTheProperties(Type type)
        {
            var filter = Create(type);
            foreach (var property in DeclaredValues(type, t => t.IsEnum))
                Assert.Equal(LabelOf(property.Name), ((dynamic)property.GetValue(filter)).Label);
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void BindableIntegers_OfEveryFilter_HoldEveryIntMember(Type type)
        {
            var filter = Create(type);
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.PropertyType == typeof(ModulatableValue<int>))
                .ToList();

            AssertHoldsEvery(filter, properties, filter.BindableIntegers.Cast<object>().ToList());
            foreach (var property in properties)
            {
                var value = (ModulatableValue<int>)property.GetValue(filter);
                Assert.Equal(LabelOf(property.Name), value.Label);
            }
        }

        private static readonly Type[] VectorTypes =
            { typeof(ModulatableVector2), typeof(ModulatableVector3), typeof(ModulatableVector4), typeof(ModulatableInteger3) };

        private static bool IsPart(PropertyInfo property) =>
            property.PropertyType == typeof(ModulatableValue<float>) || property.PropertyType == typeof(ModulatableValue<int>);

        // Every value a filter declares, with the label of its shader pin. A vector gives one label per part.
        private static List<KeyValuePair<object, string>> ExpectedLabels(TextureFilterBase filter)
        {
            var expected = new List<KeyValuePair<object, string>>();
            foreach (var property in filter.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (IsPart(property))
                    expected.Add(new(property.GetValue(filter), LabelOf(property.Name)));
                if (VectorTypes.Contains(property.PropertyType))
                {
                    var vector = property.GetValue(filter);
                    foreach (var part in property.PropertyType.GetProperties().Where(IsPart))
                        expected.Add(new(part.GetValue(vector), LabelOf(property.Name) + " " + part.Name));
                }
            }
            return expected;
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void Bindables_OfEveryFilter_CarryTheShaderPinNames(Type type)
        {
            var filter = Create(type);
            var expected = ExpectedLabels(filter);
            var listed = filter.Bindables.Select(v => (object)v).Concat(filter.BindableIntegers).ToList();

            foreach (var item in listed)
            {
                var label = item is ModulatableValue<float> value ? value.Label : ((ModulatableValue<int>)item).Label;
                var match = expected.Where(e => ReferenceEquals(e.Key, item)).ToList();
                Assert.True(match.Count == 1, $"{type.Name}: the value labeled '{label}' is not held by one property.");
                Assert.Equal(match[0].Value, label);
            }
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void BindableIntegers_OfEveryFilter_AreInTheModulatorHost(Type type)
        {
            var filter = Create(type);

            Assert.All(filter.BindableIntegers, value => Assert.Contains((IModulatorBindable)value, filter.Modulators.Bindables));
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void FloatsAndIntegers_OfEveryFilter_AreItsBindablesInOrder(Type type)
        {
            var filter = Create(type);

            Assert.Equal(filter.Bindables, filter.Modulators.Floats);
            Assert.Equal(filter.BindableIntegers, filter.Modulators.Integers);
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void Colors_OfEveryFilter_HoldEveryStringMember(Type type)
        {
            var filter = Create(type);
            var properties = DeclaredValues(type, t => t == typeof(string));

            AssertHoldsEvery(filter, properties, filter.Colors.Cast<object>().ToList());
            foreach (var property in properties)
                Assert.Equal(LabelOf(property.Name), ((GenericValue<string>)property.GetValue(filter)).Label);
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void Switches_OfEveryFilter_HoldEveryBoolMember(Type type)
        {
            var filter = Create(type);
            var properties = DeclaredValues(type, t => t == typeof(bool));

            AssertHoldsEvery(filter, properties, filter.Switches.Cast<object>().ToList());
            foreach (var property in properties)
                Assert.Equal(LabelOf(property.Name), ((GenericValue<bool>)property.GetValue(filter)).Label);
        }
    }
}
