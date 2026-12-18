using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.UI.ColorMath;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // A shortcut has one look in a tooltip, in a context menu and in the main menu: the mono font and TextMutedBrush.
    // The menus test their shortcut in ContextMenuLookTests and MenuLookTests, the tooltip in ToolTipTests.
    public class ShortcutTextLookTests
    {
        [AvaloniaFact]
        public void ContrastRatio_ShortcutTextOnThePopupCard_ReachesWcagAA()
        {
            Assert.True(ColorMix.Contrast(Tokens.Get<Color>("TextMuted"), Tokens.Get<Color>("SurfacePopup")) >= 4.5);
        }
    }
}
