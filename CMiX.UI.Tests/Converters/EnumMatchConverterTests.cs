// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia.Data;
using CMiX.UI.Converters;
using Xunit;

namespace CMiX.UI.Tests.Converters
{
    // A toggle of a group shows if the value is its own, and a toggle that turns on gives its value.
    public class EnumMatchConverterTests
    {
        private enum Letter
        {
            A,
            B,
        }

        [Fact]
        public void Convert_TheValueOfTheToggle_IsTrue()
        {
            Assert.Equal(true, EnumMatchConverter.Instance.Convert(Letter.A, typeof(bool), Letter.A, CultureInfo.InvariantCulture));
            Assert.Equal(false, EnumMatchConverter.Instance.Convert(Letter.B, typeof(bool), Letter.A, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void ConvertBack_True_GivesTheValueOfTheToggle()
        {
            Assert.Equal(Letter.B, EnumMatchConverter.Instance.ConvertBack(true, typeof(Letter), Letter.B, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void ConvertBack_False_DoesNothing()
        {
            Assert.Same(BindingOperations.DoNothing, EnumMatchConverter.Instance.ConvertBack(false, typeof(Letter), Letter.B, CultureInfo.InvariantCulture));
        }
    }
}
