// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.UI.Drag;
using Xunit;

namespace CMiX.UI.Tests.Drag
{
    // DragStepRules: Shift makes a drag fine, Ctrl makes it coarse, and Shift wins over Ctrl.
    public class DragStepRulesTests
    {
        [Theory]
        [InlineData(KeyModifiers.None, 1.0)]
        [InlineData(KeyModifiers.Alt, 1.0)]
        [InlineData(KeyModifiers.Shift, DragStepRules.FineFactor)]
        [InlineData(KeyModifiers.Control, DragStepRules.CoarseFactor)]
        [InlineData(KeyModifiers.Shift | KeyModifiers.Control, DragStepRules.FineFactor)]
        public void FactorOf_TheKeys_GivesTheFactorOfTheMove(KeyModifiers modifiers, double expected)
        {
            Assert.Equal(expected, DragStepRules.FactorOf(modifiers));
        }

        [Fact]
        public void Factors_FineAndCoarse_AreATenthAndTenTimes()
        {
            Assert.Equal(0.1, DragStepRules.FineFactor);
            Assert.Equal(10, DragStepRules.CoarseFactor);
        }
    }
}
