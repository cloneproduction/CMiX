// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Modulation
{
    public class ModulatorHostTests
    {
        [Fact]
        public void Add_OfTheSameBindableTwice_HoldsItOnce()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            using var host = provider.GetRequiredService<ModulatorHost>();

            host.Add(blur.Radius);
            host.Add(new IModulatorBindable[] { blur.Radius });

            Assert.Single(host.Bindables);
            Assert.Single(host.Floats);
        }

        [Fact]
        public void Add_OfAFloatAnIntegerAndABoolean_PutsEachInItsList()
        {
            var provider = TestServiceProviderFactory.Create();
            var factory = provider.GetRequiredService<ControlFactory>();
            var blur = (Blur)factory.Create(typeof(Blur));
            var visibility = (VisibilityModifier)factory.Create(typeof(VisibilityModifier));
            using var host = provider.GetRequiredService<ModulatorHost>();

            host.Add(blur.Radius, blur.Samples, visibility.Visible);

            Assert.Same(blur.Radius, Assert.Single(host.Floats));
            Assert.Same(blur.Samples, Assert.Single(host.Integers));
            Assert.Same(visibility.Visible, Assert.Single(host.Booleans));
        }

        // Every filter, modifier and texture source.
        public static IEnumerable<object[]> ModulatableTypes() =>
            typeof(IModulatable).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(IModulatable).IsAssignableFrom(t))
                .OrderBy(t => t.Name, StringComparer.Ordinal)
                .Select(t => new object[] { t });

        private static IControl Create(Type type) =>
            TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

        private static int CountByType(ModulatorHost host) => host.Floats.Count + host.Integers.Count + host.Booleans.Count;

        [Theory]
        [MemberData(nameof(ModulatableTypes))]
        public void Bindables_OfEveryModulatable_AreEachInAListByType(Type type)
        {
            var host = ((IModulatable)Create(type)).Modulators;

            Assert.Equal(host.Bindables.Count, CountByType(host));
        }

        [Theory]
        [MemberData(nameof(ModulatableTypes))]
        public void FromModel_ASecondTime_AddsNoValue(Type type)
        {
            var control = Create(type);
            var host = ((IModulatable)control).Modulators;
            var count = host.Bindables.Count;

            control.FromModel(control.ToModel());

            Assert.Equal(count, host.Bindables.Count);
            Assert.Equal(count, CountByType(host));
        }

        // The values that a modulator can move, with the parts of the vectors.
        private static IEnumerable<IModulatorBindable> ValuesOf(object owner)
        {
            foreach (var property in owner.GetType().GetProperties())
            {
                var value = property.GetValue(owner);
                switch (value)
                {
                    case IModulatorBindable bindable: yield return bindable; break;
                    case ModulatableVector2 or ModulatableVector3 or ModulatableVector4 or ModulatableInteger3:
                        foreach (var part in ValuesOf(value))
                            yield return part;
                        break;
                }
            }
        }

        [Theory]
        [MemberData(nameof(ModulatableTypes))]
        public void Bindables_OfEveryModulatable_HoldEveryValue(Type type)
        {
            var control = Create(type);

            var missing = ValuesOf(control).Except(((IModulatable)control).Modulators.Bindables).ToList();

            Assert.Empty(missing);
        }

        // The engine patch uses these names.
        [Theory]
        [InlineData(typeof(IModulatable), "Modulators", typeof(ModulatorHost))]
        [InlineData(typeof(ModulatorHost), "Floats", typeof(IReadOnlyList<ModulatableValue<float>>))]
        [InlineData(typeof(ModulatorHost), "Integers", typeof(IReadOnlyList<ModulatableValue<int>>))]
        [InlineData(typeof(ModulatorHost), "Booleans", typeof(IReadOnlyList<ModulatableValue<bool>>))]
        public void Property_OfThePatch_KeepsItsNameAndItsType(Type owner, string name, Type expected)
        {
            Assert.Equal(expected, owner.GetProperty(name)?.PropertyType);
        }
    }
}
