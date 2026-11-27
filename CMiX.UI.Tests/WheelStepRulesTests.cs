// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // WheelStepRules: Ctrl and the wheel move a selection by one item per wheel event, and stop at the ends.
    public class WheelStepRulesTests
    {
        private static PointerWheelEventArgs WheelArgs(KeyModifiers modifiers, double deltaY)
        {
            var source = new Border();
            return new PointerWheelEventArgs(
                source, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), source,
                new Point(0, 0), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
                modifiers, new Vector(0, deltaY));
        }

        [AvaloniaFact]
        public void IsStep_CtrlAndAVerticalDelta_IsTrue() => Assert.True(WheelStepRules.IsStep(WheelArgs(KeyModifiers.Control, -1)));

        [AvaloniaFact]
        public void IsStep_PlainWheel_IsFalse() => Assert.False(WheelStepRules.IsStep(WheelArgs(KeyModifiers.None, -1)));

        [AvaloniaFact]
        public void IsStep_CtrlWithNoVerticalDelta_IsFalse() => Assert.False(WheelStepRules.IsStep(WheelArgs(KeyModifiers.Control, 0)));

        [Theory]
        [InlineData(1, 5, -1, 2)]
        [InlineData(1, 5, 1, 0)]
        [InlineData(3, 5, 3, 2)]
        [InlineData(3, 5, -3, 4)]
        public void Next_OneWheelEvent_MovesOneItemBySign(int index, int count, double deltaY, int expected) =>
            Assert.Equal(expected, WheelStepRules.Next(index, count, deltaY));

        [Theory]
        [InlineData(0, 5, 1, 0)]
        [InlineData(4, 5, -1, 4)]
        public void Next_AtTheEnds_StopsAtTheFirstAndTheLastItem(int index, int count, double deltaY, int expected) =>
            Assert.Equal(expected, WheelStepRules.Next(index, count, deltaY));

        [Theory]
        [InlineData(-1)]
        [InlineData(1)]
        public void Next_FromNoSelection_GoesToTheFirstItem(double deltaY) => Assert.Equal(0, WheelStepRules.Next(-1, 5, deltaY));

        [Fact]
        public void Next_NoItems_IsMinusOne() => Assert.Equal(-1, WheelStepRules.Next(0, 0, -1));

        [AvaloniaTheory]
        [InlineData(1, 0.5)]
        [InlineData(3, 0.5)]
        [InlineData(0.25, 0.5)]
        [InlineData(-1, -0.5)]
        [InlineData(-3, -0.5)]
        public void SignedStep_OneWheelEvent_IsOneStepBySign(double deltaY, double expected) =>
            Assert.Equal(expected, WheelStepRules.SignedStep(WheelArgs(KeyModifiers.Control, deltaY), 0.5), 9);

        [AvaloniaTheory]
        [InlineData(1, 0.05)]
        [InlineData(-1, -0.05)]
        public void SignedStep_Shift_IsATenthOfTheStep(double deltaY, double expected) =>
            Assert.Equal(expected, WheelStepRules.SignedStep(WheelArgs(KeyModifiers.Control | KeyModifiers.Shift, deltaY), 0.5), 9);

        [AvaloniaTheory]
        [InlineData(KeyModifiers.Control, 3, 1)]
        [InlineData(KeyModifiers.Control | KeyModifiers.Shift, 1, 1)]
        [InlineData(KeyModifiers.Control | KeyModifiers.Shift, -1, -1)]
        public void SignedWholeStep_AlsoWithShift_IsOneBySign(KeyModifiers modifiers, double deltaY, double expected) =>
            Assert.Equal(expected, WheelStepRules.SignedWholeStep(WheelArgs(modifiers, deltaY)));

        // A control in a parent that can be disabled, shown in a window so that the parent gives its state to the control.
        private static Border ShowInParent(Panel parent)
        {
            var control = new Border();
            parent.Children.Add(control);
            TestWindow.Show(parent);
            return control;
        }

        [AvaloniaFact]
        public void IsStepFor_CtrlOnAnEnabledControl_IsTrue() =>
            Assert.True(WheelStepRules.IsStepFor(ShowInParent(new StackPanel()), WheelArgs(KeyModifiers.Control, -1)));

        [AvaloniaFact]
        public void IsStepFor_AHandledEvent_IsFalse()
        {
            var e = WheelArgs(KeyModifiers.Control, -1);
            e.Handled = true;

            Assert.False(WheelStepRules.IsStepFor(ShowInParent(new StackPanel()), e));
        }

        [AvaloniaFact]
        public void IsStepFor_PlainWheel_IsFalse() =>
            Assert.False(WheelStepRules.IsStepFor(ShowInParent(new StackPanel()), WheelArgs(KeyModifiers.None, -1)));

        [AvaloniaFact]
        public void IsStepFor_CtrlInADisabledParent_IsFalse() =>
            Assert.False(WheelStepRules.IsStepFor(ShowInParent(new StackPanel { IsEnabled = false }), WheelArgs(KeyModifiers.Control, -1)));
    }
}
