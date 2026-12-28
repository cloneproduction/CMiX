using System.Globalization;
using Avalonia.Input;
using CMiX.UI.Converters;
using Xunit;

namespace CMiX.UI.Tests.Converters;

// The gesture text: a number key shows as its digit, and a written digit reads as the number key.
public class KeyGestureToTextConverterTests
{
    [Theory]
    [InlineData("Ctrl+1", Key.D1, KeyModifiers.Control)]
    [InlineData("Ctrl+3", Key.D3, KeyModifiers.Control)]
    [InlineData("Ctrl+Shift+1", Key.D1, KeyModifiers.Control | KeyModifiers.Shift)]
    [InlineData("Ctrl + 0", Key.D0, KeyModifiers.Control)]
    [InlineData("9", Key.D9, KeyModifiers.None)]
    [InlineData("Ctrl+D1", Key.D1, KeyModifiers.Control)]
    [InlineData("Shift+A", Key.A, KeyModifiers.Shift)]
    [InlineData("F2", Key.F2, KeyModifiers.None)]
    public void Parse_AText_GivesTheGesture(string text, Key key, KeyModifiers modifiers)
    {
        Assert.Equal(new KeyGesture(key, modifiers), KeyGestureToTextConverter.Parse(text));
    }

    [Fact]
    public void Parse_ThePlusKey_KeepsTheAvaloniaReading()
    {
        Assert.Equal(KeyGesture.Parse("Ctrl++"), KeyGestureToTextConverter.Parse("Ctrl++"));
    }

    [Fact]
    public void Convert_ANumberKey_ShowsTheDigit()
    {
        var converter = new KeyGestureToTextConverter();

        var text = converter.Convert(new KeyGesture(Key.D1, KeyModifiers.Control), typeof(string), null, CultureInfo.InvariantCulture);

        Assert.Equal("Ctrl+1", text);
    }

    [Fact]
    public void TextOf_OtherKeys_GivesTheAvaloniaText()
    {
        Assert.Equal("Shift+D", KeyGestureToTextConverter.TextOf(new KeyGesture(Key.D, KeyModifiers.Shift)));
        Assert.Equal("Ctrl+Shift+Z", KeyGestureToTextConverter.TextOf(new KeyGesture(Key.Z, KeyModifiers.Control | KeyModifiers.Shift)));
    }

    [Theory]
    [InlineData("Ctrl+Enter", Key.Enter, KeyModifiers.Control)]
    [InlineData("Shift+Space", Key.Space, KeyModifiers.Shift)]
    [InlineData("Up", Key.Up, KeyModifiers.None)]
    public void TextOf_AKeyWithAName_HasTheWordOnTheKey(string text, Key key, KeyModifiers modifiers)
    {
        Assert.Equal(text, KeyGestureToTextConverter.TextOf(new KeyGesture(key, modifiers)));
    }

    // The sign depends on the keyboard of Windows: OemPeriod is ";" on a French one.
    [Theory]
    [InlineData(Key.OemPeriod)]
    [InlineData(Key.OemComma)]
    public void TextOf_AKeyWithASign_IsOneSign(Key key)
    {
        Assert.Equal("Ctrl+".Length + 1, KeyGestureToTextConverter.TextOf(new KeyGesture(key, KeyModifiers.Control)).Length);
    }

    [Fact]
    public void TextOf_ThenParse_GivesTheSameGesture()
    {
        var gesture = new KeyGesture(Key.D4, KeyModifiers.Control | KeyModifiers.Alt);

        Assert.Equal(gesture, KeyGestureToTextConverter.Parse(KeyGestureToTextConverter.TextOf(gesture)));
    }
}
