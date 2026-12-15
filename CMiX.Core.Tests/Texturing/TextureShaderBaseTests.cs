// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Texturing
{
    // Every shader binds its values to the modulators of its own list. A new shader is found by reflection.
    public class TextureShaderBaseTests
    {
        public static IEnumerable<object[]> ShaderTypes() =>
            typeof(TextureShaderBase).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(TextureShaderBase).IsAssignableFrom(t))
                .OrderBy(t => t.Name, StringComparer.Ordinal)
                .Select(t => new object[] { t });

        // The shader sources that do not list every pin yet. A shader source lists its pins when it moves to its uber shader.
        private static readonly Type[] SourcesOnOldShaders = { typeof(CheckerBoard), typeof(Gradient), typeof(GradientMesh), typeof(Liquish) };

        // The shaders that list every pin.
        public static IEnumerable<object[]> PinListTypes() =>
            ShaderTypes().Where(row => !SourcesOnOldShaders.Contains((Type)row[0]));

        private static TextureShaderBase Create(Type type) =>
            (TextureShaderBase)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

        private static T AddModulator<T>(TextureShaderBase shader) where T : IModulator
        {
            shader.ModulatorManager.AddItem(typeof(T));
            return (T)shader.ModulatorManager.ManagerData.Items[^1];
        }

        private static void Bind(ModulatableValue<float> value, IModulator modulator) =>
            value.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));

        [Fact]
        public void ShaderTypes_OfTheCoreAssembly_HoldTheFiltersAndTheShaderSources()
        {
            var types = ShaderTypes().Select(row => (Type)row[0]).ToList();

            Assert.True(types.Count >= 26, $"Only {types.Count} shader types were found.");
            Assert.Contains(typeof(Blur), types);
            Assert.Contains(typeof(SetAlpha), types);
            Assert.Contains(typeof(CheckerBoard), types);
            Assert.Contains(typeof(Liquish), types);
        }

        [Theory]
        [MemberData(nameof(ShaderTypes))]
        public void SetModulatorCommand_OnEveryValue_BindsTheModulator(Type type)
        {
            var shader = Create(type);
            var modulator = AddModulator<RandomModulator>(shader);

            foreach (var value in shader.Bindables)
                Bind(value, modulator);

            Assert.All(shader.Bindables, value =>
            {
                Assert.Equal(modulator.ID, value.ModulatorID);
                Assert.Same(modulator, value.BoundModulator);
            });
        }

        [Theory]
        [MemberData(nameof(ShaderTypes))]
        public void FromModel_OfABoundShader_BindsEveryValueToTheLoadedModulator(Type type)
        {
            var shader = Create(type);
            var modulator = AddModulator<RandomModulator>(shader);
            foreach (var value in shader.Bindables)
                Bind(value, modulator);

            var loaded = Create(type);
            loaded.FromModel(shader.ToModel());

            var loadedModulator = Assert.IsType<RandomModulator>(Assert.Single(loaded.ModulatorManager.ManagerData.Items));
            Assert.Equal(shader.Bindables.Count, loaded.Bindables.Count);
            Assert.All(loaded.Bindables, value => Assert.Same(loadedModulator, value.BoundModulator));
        }

        [Theory]
        [MemberData(nameof(ShaderTypes))]
        public void RemoveItem_OfABoundModulator_UnbindsEveryValue(Type type)
        {
            var shader = Create(type);
            var modulator = AddModulator<RandomModulator>(shader);
            foreach (var value in shader.Bindables)
                Bind(value, modulator);

            shader.ModulatorManager.RemoveItem(modulator);

            Assert.All(shader.Bindables, value =>
            {
                Assert.Null(value.ModulatorID);
                Assert.Null(value.BoundModulator);
            });
        }

        [Theory]
        [MemberData(nameof(ShaderTypes))]
        public void Move_OfTwoBoundModulators_KeepsEveryBinding(Type type)
        {
            var shader = Create(type);
            var first = AddModulator<BeatRandomModulator>(shader);
            var second = AddModulator<BeatRandomModulator>(shader);
            for (var i = 0; i < shader.Bindables.Count; i++)
                Bind(shader.Bindables[i], i % 2 == 0 ? first : second);

            shader.ModulatorManager.ManagerData.Items.Move(0, 1);

            for (var i = 0; i < shader.Bindables.Count; i++)
            {
                var expected = i % 2 == 0 ? first : second;
                Assert.Equal(expected.ID, shader.Bindables[i].ModulatorID);
                Assert.Same(expected, shader.Bindables[i].BoundModulator);
            }
        }

        private static List<PropertyInfo> DeclaredValues(Type type, Func<Type, bool> valueType) =>
            type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.PropertyType.IsGenericType
                    && p.PropertyType.GetGenericTypeDefinition() == typeof(GenericValue<>)
                    && valueType(p.PropertyType.GetGenericArguments()[0]))
                .ToList();

        private static string LabelOf(string propertyName) => LabelText.Of(propertyName);

        private static void AssertHoldsEvery(TextureShaderBase shader, List<PropertyInfo> properties, List<object> listed)
        {
            Assert.Equal(properties.Count, listed.Count);
            foreach (var property in properties)
            {
                var value = property.GetValue(shader);
                Assert.True(listed.Any(item => ReferenceEquals(item, value)), $"{shader.GetType().Name}.{property.Name} is not in the list.");
            }
        }

        [Theory]
        [MemberData(nameof(PinListTypes))]
        public void Labels_OfEveryEnumMember_AreTheNamesOfTheProperties(Type type)
        {
            var shader = Create(type);
            foreach (var property in DeclaredValues(type, t => t.IsEnum))
                Assert.Equal(LabelOf(property.Name), ((dynamic)property.GetValue(shader)).Label);
        }

        [Theory]
        [MemberData(nameof(ShaderTypes))]
        public void BindableIntegers_OfEveryShader_HoldEveryIntMember(Type type)
        {
            var shader = Create(type);
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.PropertyType == typeof(ModulatableValue<int>))
                .ToList();

            AssertHoldsEvery(shader, properties, shader.BindableIntegers.Cast<object>().ToList());
            foreach (var property in properties)
            {
                var value = (ModulatableValue<int>)property.GetValue(shader);
                Assert.Equal(LabelOf(property.Name), value.Label);
            }
        }

        private static readonly Type[] VectorTypes =
            { typeof(ModulatableVector2), typeof(ModulatableVector3), typeof(ModulatableVector4), typeof(ModulatableInteger3) };

        private static bool IsPart(PropertyInfo property) =>
            property.PropertyType == typeof(ModulatableValue<float>) || property.PropertyType == typeof(ModulatableValue<int>);

        // Every value a shader declares, with the label of its shader pin. A vector gives one label per part.
        private static List<KeyValuePair<object, string>> ExpectedLabels(TextureShaderBase shader)
        {
            var expected = new List<KeyValuePair<object, string>>();
            foreach (var property in shader.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (IsPart(property))
                    expected.Add(new(property.GetValue(shader), LabelOf(property.Name)));
                if (VectorTypes.Contains(property.PropertyType))
                {
                    var vector = property.GetValue(shader);
                    foreach (var part in property.PropertyType.GetProperties().Where(IsPart))
                        expected.Add(new(part.GetValue(vector), LabelOf(property.Name) + " " + part.Name));
                }
            }
            return expected;
        }

        [Theory]
        [MemberData(nameof(PinListTypes))]
        public void Bindables_OfEveryShader_CarryTheShaderPinNames(Type type)
        {
            var shader = Create(type);
            var expected = ExpectedLabels(shader);
            var listed = shader.Bindables.Select(v => (object)v).Concat(shader.BindableIntegers).ToList();

            foreach (var item in listed)
            {
                var label = item is ModulatableValue<float> value ? value.Label : ((ModulatableValue<int>)item).Label;
                var match = expected.Where(e => ReferenceEquals(e.Key, item)).ToList();
                Assert.True(match.Count == 1, $"{type.Name}: the value labeled '{label}' is not held by one property.");
                Assert.Equal(match[0].Value, label);
            }
        }

        [Theory]
        [MemberData(nameof(ShaderTypes))]
        public void BindableIntegers_OfEveryShader_AreInTheModulatorHost(Type type)
        {
            var shader = Create(type);

            Assert.All(shader.BindableIntegers, value => Assert.Contains((IModulatorBindable)value, shader.Modulators.Bindables));
        }

        [Theory]
        [MemberData(nameof(ShaderTypes))]
        public void FloatsAndIntegers_OfEveryShader_AreItsBindablesInOrder(Type type)
        {
            var shader = Create(type);

            Assert.Equal(shader.Bindables, shader.Modulators.Floats);
            Assert.Equal(shader.BindableIntegers, shader.Modulators.Integers);
        }

        [Theory]
        [MemberData(nameof(ShaderTypes))]
        public void Modulators_OfEveryShader_HoldTheTransformValuesAndTheOpacityOfAFilter(Type type)
        {
            var shader = Create(type);
            var expected = shader.Transform2D.Modulatables.Cast<IModulatorBindable>().ToList();
            if (shader is TextureFilterBase filter)
                expected.Add(filter.Blend.Opacity);

            Assert.All(expected, value => Assert.Contains(value, shader.Modulators.ReadByOwner));
            Assert.All(expected, value => Assert.Contains(value, shader.Modulators.Bindables));
        }

        [Fact]
        public void FromModel_OfABlurWithABoundTransformAndOpacity_BindsThemToTheLoadedModulator()
        {
            var blur = (Blur)Create(typeof(Blur));
            var modulator = AddModulator<RandomModulator>(blur);
            Bind(blur.Transform2D.Translate.X, modulator);
            Bind(blur.Transform2D.Rotate, modulator);
            Bind(blur.Blend.Opacity, modulator);

            var loaded = (Blur)Create(typeof(Blur));
            loaded.FromModel(blur.ToModel());

            var loadedModulator = Assert.Single(loaded.ModulatorManager.ManagerData.Items);
            Assert.Same(loadedModulator, loaded.Transform2D.Translate.X.BoundModulator);
            Assert.Same(loadedModulator, loaded.Transform2D.Rotate.BoundModulator);
            Assert.Same(loadedModulator, loaded.Blend.Opacity.BoundModulator);
        }

        [Fact]
        public void Modulators_OfATransformColorChannel_HoldTheValuesOfItsFourTransforms()
        {
            var filter = (TransformColorChannel)Create(typeof(TransformColorChannel));

            var transforms = new[] { filter.Transform0, filter.Transform1, filter.Transform2, filter.Transform3 };

            Assert.All(transforms.SelectMany(transform => transform.Modulatables),
                value => Assert.Contains((IModulatorBindable)value, filter.Modulators.ReadByOwner));
        }

        [Theory]
        [MemberData(nameof(PinListTypes))]
        public void Colors_OfEveryShader_HoldEveryStringMember(Type type)
        {
            var shader = Create(type);
            var properties = DeclaredValues(type, t => t == typeof(string));

            AssertHoldsEvery(shader, properties, shader.Colors.Cast<object>().ToList());
            foreach (var property in properties)
                Assert.Equal(LabelOf(property.Name), ((GenericValue<string>)property.GetValue(shader)).Label);
        }

        [Theory]
        [MemberData(nameof(PinListTypes))]
        public void Switches_OfEveryShader_HoldEveryBoolMember(Type type)
        {
            var shader = Create(type);
            var properties = DeclaredValues(type, t => t == typeof(bool));

            AssertHoldsEvery(shader, properties, shader.Switches.Cast<object>().ToList());
            foreach (var property in properties)
                Assert.Equal(LabelOf(property.Name), ((GenericValue<bool>)property.GetValue(shader)).Label);
        }
    }
}
