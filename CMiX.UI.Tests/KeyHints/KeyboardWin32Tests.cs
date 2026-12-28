// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.UI.KeyHints;
using Xunit;

namespace CMiX.UI.Tests.KeyHints;

// The keyboard of Windows. The tests hold for each language: each place has one key, and a sign is one character.
public class KeyboardWin32Tests
{
    private const uint FirstDigit = 0x02;

    [Fact]
    public void KeyAt_ThePlaceOfTheDigits_IsTheDigits()
    {
        Assert.Equal(Key.D1, KeyboardWin32.KeyAt(FirstDigit));
        Assert.Equal(Key.D0, KeyboardWin32.KeyAt(FirstDigit + 9));
    }

    [Fact]
    public void KeyAt_ThePlacesOfTheLetters_GiveEveryLetterOnce()
    {
        var places = Enumerable.Range(0x10, 12).Concat(Enumerable.Range(0x1E, 11)).Concat(Enumerable.Range(0x2C, 10));

        var letters = places.Select(place => KeyboardWin32.KeyAt((uint)place)).Where(key => key is >= Key.A and <= Key.Z).ToList();

        Assert.Equal(26, letters.Count);
        Assert.Equal(26, letters.Distinct().Count());
    }

    [Fact]
    public void SignOf_AKey_IsOneSignOrNothing()
    {
        Assert.Equal(",", KeyboardWin32.SignOf(Key.OemComma));
        Assert.Null(KeyboardWin32.SignOf(Key.A));
        Assert.Null(KeyboardWin32.SignOf(Key.D1));
        Assert.Null(KeyboardWin32.SignOf(Key.Enter));
        Assert.Null(KeyboardWin32.SignOf(Key.None));
    }
}
