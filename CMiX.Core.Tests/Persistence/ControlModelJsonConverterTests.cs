// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Persistence;
using Xunit;

namespace CMiX.Core.Tests.Persistence
{
    public class ControlModelJsonConverterTests
    {
        private static bool IsModelOfToday(string name)
        {
            var type = typeof(IControlModel).Assembly.GetType(name);
            return type is not null && !type.IsAbstract && typeof(IControlModel).IsAssignableFrom(type);
        }

        [Fact]
        public void LegacyTypeNames_EveryRightSide_IsAModelOfToday()
        {
            var gone = ControlModelJsonConverter.LegacyTypeNames.Values.Where(name => !IsModelOfToday(name)).ToList();

            Assert.NotEmpty(ControlModelJsonConverter.LegacyTypeNames);
            Assert.True(gone.Count == 0,
                $"{gone.Count} right sides of LegacyTypeNames are not a model:{Environment.NewLine}{string.Join(Environment.NewLine, gone)}");
        }
    }
}
