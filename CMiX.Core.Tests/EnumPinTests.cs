// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Shaders;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    public class EnumPinTests
    {
        [Fact]
        public void Value_OfAnEnumPin_IsTheIntOfTheEnum()
        {
            var provider = TestServiceProviderFactory.Create();
            var value = provider.GetRequiredService<GenericValue<Read>>();
            value.Value = Read.Blue;

            var pin = new EnumPin<Read>(value.Labeled(nameof(Read)));

            Assert.Equal((int)Read.Blue, pin.Value);
            Assert.Equal("Read", pin.Label);
            Assert.Same(value, pin.Source);
        }
    }
}
