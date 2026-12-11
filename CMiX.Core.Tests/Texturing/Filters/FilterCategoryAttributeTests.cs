// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Filters;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Filters
{
    // Every filter carries a category. A new filter is found by reflection.
    public class FilterCategoryAttributeTests
    {
        public static IEnumerable<object[]> FilterTypes() =>
            typeof(ITextureFilter).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(ITextureFilter).IsAssignableFrom(t))
                .OrderBy(t => t.Name, StringComparer.Ordinal)
                .Select(t => new object[] { t });

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void Of_EveryTextureFilter_HasACategory(Type type)
        {
            var category = FilterCategoryAttribute.Of(type);

            Assert.True(Enum.IsDefined(category));
        }

        [Fact]
        public void Of_ATypeWithoutTheAttribute_Throws()
        {
            var exception = Assert.Throws<InvalidOperationException>(() => FilterCategoryAttribute.Of(typeof(TypeWithoutTheAttribute)));

            Assert.Contains(nameof(TypeWithoutTheAttribute), exception.Message);
        }

        private class TypeWithoutTheAttribute
        {
        }
    }
}
