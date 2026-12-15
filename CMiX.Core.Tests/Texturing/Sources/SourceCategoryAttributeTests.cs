// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Sources;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Sources
{
    // Every texture source carries a category. A new source is found by reflection.
    public class SourceCategoryAttributeTests
    {
        public static IEnumerable<object[]> SourceTypes() =>
            typeof(ITextureSource).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(ITextureSource).IsAssignableFrom(t))
                .OrderBy(t => t.Name, StringComparer.Ordinal)
                .Select(t => new object[] { t });

        [Theory]
        [MemberData(nameof(SourceTypes))]
        public void Of_EveryTextureSource_HasACategory(Type type)
        {
            var category = SourceCategoryAttribute.Of(type);

            Assert.True(Enum.IsDefined(category));
        }

        [Theory]
        [InlineData(typeof(Image), SourceCategory.Media)]
        [InlineData(typeof(VideoPlayer), SourceCategory.Media)]
        [InlineData(typeof(SequencePlayer), SourceCategory.Media)]
        [InlineData(typeof(VideoIn), SourceCategory.Media)]
        [InlineData(typeof(TouchBlob), SourceCategory.Media)]
        [InlineData(typeof(TypeWriter), SourceCategory.Media)]
        [InlineData(typeof(BubbleNoise), SourceCategory.Noise)]
        [InlineData(typeof(Liquish), SourceCategory.Noise)]
        [InlineData(typeof(Noise), SourceCategory.Noise)]
        [InlineData(typeof(Fbm), SourceCategory.Noise)]
        [InlineData(typeof(Lava), SourceCategory.Noise)]
        [InlineData(typeof(Voronoi), SourceCategory.Noise)]
        [InlineData(typeof(Voronoise), SourceCategory.Noise)]
        [InlineData(typeof(WhiteNoise), SourceCategory.Noise)]
        [InlineData(typeof(CheckerBoard), SourceCategory.Pattern)]
        [InlineData(typeof(Plasma), SourceCategory.Pattern)]
        [InlineData(typeof(QuasiCrystal), SourceCategory.Pattern)]
        [InlineData(typeof(Electricity), SourceCategory.Pattern)]
        [InlineData(typeof(Mandelbrot), SourceCategory.Pattern)]
        [InlineData(typeof(Neurons), SourceCategory.Pattern)]
        [InlineData(typeof(GridPattern), SourceCategory.Pattern)]
        [InlineData(typeof(Gradient), SourceCategory.Shape)]
        [InlineData(typeof(GradientMesh), SourceCategory.Shape)]
        [InlineData(typeof(Pillow), SourceCategory.Shape)]
        [InlineData(typeof(SolidColor), SourceCategory.Shape)]
        [InlineData(typeof(TexCoord), SourceCategory.Shape)]
        [InlineData(typeof(Rectangle), SourceCategory.Shape)]
        public void Of_ASource_GivesItsCategory(Type type, SourceCategory category) =>
            Assert.Equal(category, SourceCategoryAttribute.Of(type));

        [Fact]
        public void Of_ATypeWithoutTheAttribute_Throws()
        {
            var exception = Assert.Throws<InvalidOperationException>(() => SourceCategoryAttribute.Of(typeof(TypeWithoutTheAttribute)));

            Assert.Contains(nameof(TypeWithoutTheAttribute), exception.Message);
        }

        private class TypeWithoutTheAttribute
        {
        }
    }
}
