// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    public class IntPinTests
    {
        [Fact]
        public void Value_OfAnIntPin_IsTheNumber()
        {
            var provider = TestServiceProviderFactory.Create();
            var value = provider.GetRequiredService<GenericValue<int>>();
            value.Value = 7;

            var pin = new IntPin("Samples", value);

            Assert.Equal(7, pin.Value);
            Assert.Same(value, pin.Source);
        }
    }
}
