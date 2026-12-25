// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Controls.Number;

public class NumberKindTests
{
    private const int Precision = 9;

    private static PointerWheelEventArgs WheelArgs(KeyModifiers modifiers, double deltaY)
    {
        var source = new Border();
        return new PointerWheelEventArgs(
            source, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), source,
            new Point(0, 0), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
            modifiers, new Vector(0, deltaY));
    }

    [Fact]
    public void Integer_ComparedWithDecimal_IsAnotherObject() => Assert.NotSame(NumberKind.Decimal, NumberKind.Integer);

    [Theory]
    [InlineData(2.5)]
    [InlineData(-2.5)]
    public void Round_Decimal_KeepsTheValue(double value) => Assert.Equal(value, NumberKind.Decimal.Round(value));

    [Theory]
    [InlineData(2.5, 3)]
    [InlineData(-2.5, -3)]
    [InlineData(2.4, 2)]
    public void Round_Integer_GivesTheNearestWholeNumber(double value, double expected) =>
        Assert.Equal(expected, NumberKind.Integer.Round(value));

    [Theory]
    [InlineData("en-US", "1234.500")]
    [InlineData("fr-FR", "1234,500")]
    public void DisplayText_Decimal_HasThreeDecimalsInTheCultureOfTheUser(string culture, string expected) =>
        CultureScope.Run(culture, () => Assert.Equal(expected, NumberKind.Decimal.DisplayText(1234.5)));

    [Theory]
    [InlineData("en-US")]
    [InlineData("fr-FR")]
    public void DisplayText_Integer_HasNoDecimals(string culture) =>
        CultureScope.Run(culture, () => Assert.Equal("1235", NumberKind.Integer.DisplayText(1234.5)));

    [Theory]
    [InlineData(KeyModifiers.None, 1)]
    [InlineData(KeyModifiers.Shift, 0.1)]
    public void DragFactorOf_Decimal_IsATenthWithShift(KeyModifiers modifiers, double expected) =>
        Assert.Equal(expected, NumberKind.Decimal.DragFactorOf(modifiers));

    [Theory]
    [InlineData(KeyModifiers.None)]
    [InlineData(KeyModifiers.Shift)]
    public void DragFactorOf_Integer_IsOneAlsoWithShift(KeyModifiers modifiers) =>
        Assert.Equal(1, NumberKind.Integer.DragFactorOf(modifiers));

    [Fact]
    public void SnapStep_Decimal_IsOne() => Assert.Equal(1, NumberKind.Decimal.SnapStep);

    [Fact]
    public void SnapStep_Integer_IsTen() => Assert.Equal(10, NumberKind.Integer.SnapStep);

    [AvaloniaTheory]
    [InlineData(KeyModifiers.Control, 1, 0.01)]
    [InlineData(KeyModifiers.Control, -3, -0.01)]
    [InlineData(KeyModifiers.Control | KeyModifiers.Shift, 1, 0.001)]
    public void WheelStepOf_Decimal_IsTheWheelChangeAndATenthWithShift(KeyModifiers modifiers, double deltaY, double expected) =>
        Assert.Equal(expected, NumberKind.Decimal.WheelStepOf(WheelArgs(modifiers, deltaY), 0.01), Precision);

    [AvaloniaTheory]
    [InlineData(KeyModifiers.Control, 1, 1)]
    [InlineData(KeyModifiers.Control, -3, -1)]
    [InlineData(KeyModifiers.Control | KeyModifiers.Shift, 1, 1)]
    public void WheelStepOf_Integer_IsOneAlsoWithShift(KeyModifiers modifiers, double deltaY, double expected) =>
        Assert.Equal(expected, NumberKind.Integer.WheelStepOf(WheelArgs(modifiers, deltaY), 0.01));

    [Fact]
    public void KeyHintKind_Decimal_GivesTheDecimalHints() => Assert.Equal(ValueKeyHintKind.Decimal, NumberKind.Decimal.KeyHintKind);

    [Fact]
    public void KeyHintKind_Integer_GivesTheIntegerHints() => Assert.Equal(ValueKeyHintKind.Integer, NumberKind.Integer.KeyHintKind);
}
