// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Xunit;

namespace CMiX.Core.Tests
{
    // A pin of an uber shader reads an enum as its integer, so a member must keep its position.
    public class ShaderEnumTests
    {
        public static TheoryData<Type, string[]> ShaderEnums => new()
        {
            { typeof(CMiX.Shaders.Read), ["Luma", "Red", "Green", "Blue", "Alpha", "Hue", "Saturation", "Value", "Lightness", "Cyan", "Magenta", "Yellow", "Black", "OklabL", "Max", "Average", "Length"] },
            { typeof(CMiX.Shaders.AlphaBlend), ["Normal", "Multiply", "Subtract", "Screen", "Add", "Darken", "Lighten", "Difference"] },
            { typeof(CMiX.Shaders.SampleMode), ["NearestNeighbor", "Linear", "CubicBSpline", "CubicCatmullRom"] },
            { typeof(CMiX.Shaders.Orientation), ["Horizontal", "Vertical"] },
            { typeof(CMiX.Shaders.TextureSpace), ["Tile", "Composition"] },
            { typeof(CMiX.Shaders.BlendMode), ["Normal", "Average", "GeometricMean", "Darken", "Multiply", "ColorBurn", "LinearBurn", "DarkerColor", "Lighten", "Screen", "Add", "LighterColor", "Glow", "Overlay", "Softlight", "ColorDodge", "Reflect", "HardMix", "Freeze", "Pinlight", "Hardlight", "VividLight", "LinearLight", "Difference", "Exclusion", "Subtract", "Divide", "Negation", "AdditiveSubstractive", "Heat", "Phoenix", "GrainExtract", "GrainMerge", "Hue", "Saturation", "Color", "Lightness", "Value", "Red", "Green", "Blue"] },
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

        [Fact]
        public void GetValues_OfTheShaderBlendMode_MatchTheCoreBlendMode()
        {
            var shaderModes = Enum.GetValues<CMiX.Shaders.BlendMode>()
                .Select(mode => $"{(int)mode} {mode}");
            var coreModes = Enum.GetValues<CMiX.Core.Texturing.BlendMode>()
                .Select(mode => $"{(int)mode} {mode}");

            Assert.Equal(coreModes, shaderModes);
        }
    }
}
