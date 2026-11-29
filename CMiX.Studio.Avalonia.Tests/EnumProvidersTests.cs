// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using Avalonia.Headless.XUnit;
using CMiX.Core.Assets.Mesh;
using CMiX.Studio.Avalonia.ViewModels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    public class EnumProvidersTests
    {
        [AvaloniaFact]
        public void HorizontalAlignment_Values_HoldEveryValueOnce()
        {
            Assert.Equal(Enum.GetValues<Text3DHorizontalAlignment>().OrderBy(v => v), EnumProviders.HorizontalAlignment.OrderBy(v => v));
        }

        [AvaloniaFact]
        public void ParagraphAlignment_Values_HoldEveryValueOnce()
        {
            Assert.Equal(Enum.GetValues<ParagraphAlignment>().OrderBy(v => v), EnumProviders.ParagraphAlignment.OrderBy(v => v));
        }

        [AvaloniaFact]
        public void EnumArrays_EveryProperty_HoldsEveryValueOfItsEnum()
        {
            var properties = typeof(EnumProviders)
                .GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(p => p.PropertyType.IsArray && p.PropertyType.GetElementType().IsEnum)
                .ToList();

            Assert.NotEmpty(properties);
            foreach (var property in properties)
            {
                var enumType = property.PropertyType.GetElementType();
                var expected = Enum.GetValues(enumType).Cast<object>().OrderBy(v => v);
                var actual = ((Array)property.GetValue(null)).Cast<object>().OrderBy(v => v);
                Assert.True(expected.SequenceEqual(actual), $"{property.Name} does not hold every value of {enumType.Name}.");
            }
        }
    }
}
