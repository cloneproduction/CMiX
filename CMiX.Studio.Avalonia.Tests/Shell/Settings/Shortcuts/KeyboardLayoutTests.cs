// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings.Shortcuts;

// The table of the drawn keyboard: each key has its own place, and the drawing has a key for each default gesture.
public class KeyboardLayoutTests : IDisposable
{
    private const double MainBlockEnd = 15;

    private readonly TempFolder temp = TempFolder.PathOnly("shortcuts");

    public void Dispose() => temp.Dispose();

    private readonly FakeKeyboardLanguage language = new();

    private IReadOnlyList<KeyboardKey> Keys => KeyboardLayout.Of(language);

    private KeyboardKey KeyOf(Key key) => Keys.Single(candidate => candidate.Key == key);

    // The keys of each language.
    private IEnumerable<IReadOnlyList<KeyboardKey>> KeysOfEachLanguage()
    {
        yield return Keys;
        language.PickGerman();
        yield return Keys;
        language.PickFrench();
        yield return Keys;
    }

    [Fact]
    public void Keys_OfOneRow_DoNotOverlap()
    {
        foreach (var row in KeysOfEachLanguage().SelectMany(layout => layout.GroupBy(key => key.Row)))
        {
            var keys = row.OrderBy(key => key.X).ToList();
            foreach (var (left, right) in keys.Zip(keys.Skip(1)))
                Assert.True(left.X + left.Units <= right.X, $"{left.Text} covers {right.Text} in row {row.Key}.");
        }
    }

    [Fact]
    public void Keys_OfEachRowOfTheMainBlock_StartAtZeroAndEndAtFifteen()
    {
        var rows = Keys.Where(key => key.X < MainBlockEnd).GroupBy(key => key.Row).ToList();

        Assert.Equal([0, 1, 2, 3, 4, 5], rows.Select(row => row.Key).Order());
        Assert.All(rows, row => Assert.Equal(0, row.Min(key => key.X)));
        Assert.All(rows, row => Assert.Equal(MainBlockEnd, row.Max(key => key.X + key.Units)));
    }

    [Fact]
    public void Keys_OfTheTable_AreThereOnce()
    {
        Assert.Equal([84, 85, 85], KeysOfEachLanguage().Select(layout => layout.Count));
        Assert.All(KeysOfEachLanguage(), layout => Assert.Equal(layout.Count, layout.Select(key => key.Key).Distinct().Count()));
    }

    [Theory]
    [InlineData(Key.F12, "F12", 14, 0)]
    [InlineData(Key.D0, "0", 10, 1)]
    [InlineData(Key.PageUp, "PgUp", 17.25, 1)]
    [InlineData(Key.PageDown, "PgDn", 17.25, 2)]
    [InlineData(Key.P, "P", 10.5, 2)]
    [InlineData(Key.M, "M", 8.25, 4)]
    [InlineData(Key.Up, "↑", 16.25, 4)]
    [InlineData(Key.Down, "↓", 16.25, 5)]
    public void Keys_AKey_HasItsTextAndItsPlace(Key key, string text, double x, int row)
    {
        var drawn = KeyOf(key);

        Assert.Equal(text, drawn.Text);
        Assert.Equal(x, drawn.X);
        Assert.Equal(row, drawn.Row);
    }

    // The Enter key covers the end of row 3.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Keys_OfAEuropeanKeyboard_FillTheMainBlock(bool isFrench)
    {
        if (isFrench)
            language.PickFrench();
        else
            language.PickGerman();

        var ends = Keys.Where(key => key.X < MainBlockEnd).GroupBy(key => key.Row).ToDictionary(row => row.Key, row => row.Max(key => key.X + key.Units));

        Assert.Equal(2, KeyOf(Key.Enter).Rows);
        Assert.Equal(KeyOf(Key.Enter).X, ends[3]);
        Assert.All([1, 2, 4, 5], row => Assert.Equal(MainBlockEnd, ends[row]));
        Assert.Equal("Alt Gr", KeyOf(Key.RightAlt).Text);
        Assert.Equal(KeyModifiers.None, KeyOf(Key.RightAlt).Modifier);
    }

    [Fact]
    public void Keys_OfEachLanguage_HaveTheirLettersAndSigns()
    {
        Assert.Equal((1.5, 2), PlaceOf(Key.Q));
        Assert.Equal((6.5, 2), PlaceOf(Key.Y));

        language.PickGerman();
        Assert.Equal((6.5, 2), PlaceOf(Key.Z));
        Assert.Equal((2.25, 4), PlaceOf(Key.Y));
        Assert.Equal("ü", KeyOf(Key.Oem1).Text);

        language.PickFrench();
        Assert.Equal((1.5, 2), PlaceOf(Key.A));
        Assert.Equal((10.75, 3), PlaceOf(Key.M));
        Assert.Equal(";", KeyOf(Key.OemPeriod).Text);

        (double, int) PlaceOf(Key key) => (KeyOf(key).X, KeyOf(key).Row);
    }

    [Fact]
    public void Modifier_OfEachKey_IsSetOnTheKeysOfShiftControlAndAlt()
    {
        var modifiers = Keys.Where(key => key.Modifier != KeyModifiers.None).ToDictionary(key => key.Key, key => key.Modifier);

        Assert.Equal(6, modifiers.Count);
        Assert.All([Key.LeftShift, Key.RightShift], key => Assert.Equal(KeyModifiers.Shift, modifiers[key]));
        Assert.All([Key.LeftCtrl, Key.RightCtrl], key => Assert.Equal(KeyModifiers.Control, modifiers[key]));
        Assert.All([Key.LeftAlt, Key.RightAlt], key => Assert.Equal(KeyModifiers.Alt, modifiers[key]));
    }

    // The drawing has no number pad, so a gesture of that pad shows in the lists only.
    [Fact]
    public void Keys_OfEveryDefaultGestureOutsideTheNumberPad_AreOnTheDrawing()
    {
        var map = new ShortcutMap(temp.PathOf(ShortcutMap.FileName));
        var drawn = Keys.Select(key => key.Key).ToHashSet();

        var missing = map.Gestures.Where(entry => entry.Value is { Key: not (>= Key.NumPad0 and <= Key.NumPad9) } gesture && !drawn.Contains(gesture.Key))
            .Select(entry => $"{entry.Key}: {entry.Value}")
            .ToList();

        Assert.True(missing.Count == 0, "The drawing has no key for: " + string.Join(", ", missing));
    }
}
