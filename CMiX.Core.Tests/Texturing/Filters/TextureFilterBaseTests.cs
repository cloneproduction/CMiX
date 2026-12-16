// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Texturing.Filters
{
    // Every filter releases the textures of its selectors. A new filter is found by reflection.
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

            Assert.Equal(11, types.Count);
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

        [Fact]
        public void FilterModelTypes_OfTheCoreAssembly_DeriveFromTextureFilterModel()
        {
            var modelTypes = typeof(TextureFilterModel).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(TextureFilterModel).IsAssignableFrom(t))
                .ToList();

            Assert.True(modelTypes.Count >= 66, $"Only {modelTypes.Count} filter model types were found.");
            Assert.All(modelTypes, t => Assert.True(t.IsSubclassOf(typeof(TextureFilterModel)), $"{t.Name} does not derive from TextureFilterModel."));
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
    }
}
