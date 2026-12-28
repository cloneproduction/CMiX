using Avalonia.Headless.XUnit;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes;

// The opacities are shared tokens with fixed values.
public class CursorAndOpacityTokensTests
{
    [AvaloniaTheory]
    [InlineData("OpacityDisabled", 0.5)]
    [InlineData("OpacityIconIdle", 0.6)]
    [InlineData("OpacityIconAction", 0.9)]
    public void Opacity_Token_HasItsValue(string key, double expected)
    {
        Assert.Equal(expected, Tokens.Get<double>(key));
    }
}
