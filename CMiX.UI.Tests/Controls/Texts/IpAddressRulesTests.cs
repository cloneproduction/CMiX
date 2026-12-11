// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Controls.Texts;
using Xunit;

namespace CMiX.UI.Tests.Controls.Texts
{
    public class IpAddressRulesTests
    {
        [Theory]
        [InlineData("")]
        [InlineData("1")]
        [InlineData("192.")]
        [InlineData("192.168..")]
        [InlineData("0.0.0.0")]
        [InlineData("255.255.255.255")]
        [InlineData("10.0.0.")]
        public void IsValidWhileTyping_TextThatCanBecomeAnAddress_IsTrue(string text)
        {
            Assert.True(IpAddressRules.IsValidWhileTyping(text));
        }

        [Theory]
        [InlineData("a")]
        [InlineData("192.168.1.a")]
        [InlineData("192 168")]
        [InlineData("-1")]
        [InlineData("256")]
        [InlineData("192.168.1.300")]
        [InlineData("1234")]
        [InlineData("1.2.3.4.")]
        [InlineData("1.2.3.4.5")]
        public void IsValidWhileTyping_TextThatBreaksAnAddress_IsFalse(string text)
        {
            Assert.False(IpAddressRules.IsValidWhileTyping(text));
        }

        [Theory]
        [InlineData("127.0.0.1")]
        [InlineData("0.0.0.0")]
        [InlineData("255.255.255.255")]
        public void IsComplete_FourPartsFrom0To255_IsTrue(string text)
        {
            Assert.True(IpAddressRules.IsComplete(text));
        }

        [Theory]
        [InlineData("")]
        [InlineData("192.168.1")]
        [InlineData("192.168.1.")]
        [InlineData("192..1.1")]
        [InlineData("192.168.1.256")]
        [InlineData("localhost")]
        public void IsComplete_AnAddressThatIsNotFull_IsFalse(string text)
        {
            Assert.False(IpAddressRules.IsComplete(text));
        }

        [Theory]
        [InlineData("192.168.", 8, 8, "1.10", "192.168.1.10")]
        [InlineData("192.168.1.10", 0, 12, "10.0.0.1", "10.0.0.1")]
        [InlineData("192.168.1.10", 12, 0, "127.0.0.1", "127.0.0.1")]
        [InlineData("1.1", 2, 3, "25", "1.25")]
        public void Insert_APaste_ReplacesTheSelection(string text, int start, int end, string input, string expected)
        {
            Assert.Equal(expected, IpAddressRules.Insert(text, start, end, input));
        }

        [Theory]
        [InlineData("192.168.1.", "300")]
        [InlineData("", "1.2.3.4.5")]
        [InlineData("", "host")]
        public void Insert_APasteThatBreaksTheAddress_IsNotValid(string text, string input)
        {
            Assert.False(IpAddressRules.IsValidWhileTyping(IpAddressRules.Insert(text, text.Length, text.Length, input)));
        }
    }
}
