// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Xunit;

namespace CMiX.Core.Tests.Shaders
{
    // A pin of an uber shader reads an enum as its integer, so a member must keep its position.
    // EnumFileValuesTests pins the shader enums that a project file stores.
    public class ShaderEnumTests
    {
        public static TheoryData<Type, string[]> ShaderEnums => new()
        {
            { typeof(CMiX.Shaders.AlphaBlend), ["Normal", "Multiply", "Subtract", "Screen", "Add", "Darken", "Lighten", "Difference"] },
            { typeof(CMiX.Shaders.SampleMode), ["NearestNeighbor", "Linear", "CubicBSpline", "CubicCatmullRom"] },
            { typeof(CMiX.Shaders.Orientation), ["Horizontal", "Vertical"] },
            { typeof(CMiX.Shaders.TextureSpace), ["Tile", "Composition"] },
            { typeof(CMiX.Shaders.ColorSpace), ["RGB", "HSV", "HSL", "CMYK", "Oklab"] },
            { typeof(CMiX.Shaders.NoiseKind), ["Value", "Gradient", "White"] },
        };

        [Theory]
        [MemberData(nameof(ShaderEnums))]
        public void GetValues_OfAShaderEnum_KeepsEveryMemberAtItsInteger(Type enumType, string[] names)
        {
            var values = Enum.GetValues(enumType);

            Assert.Equal(names.Length, values.Length);
            for (var index = 0; index < names.Length; index++)
            {
                var value = values.GetValue(index);
                Assert.Equal(index, Convert.ToInt32(value));
                Assert.Equal(names[index], Enum.GetName(enumType, value));
            }
        }
    }
}
