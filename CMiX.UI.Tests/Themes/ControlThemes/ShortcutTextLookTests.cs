using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CMiX.UI.ColorMath;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // A shortcut has one look in a tooltip, in a context menu, in the main menu and in a key cap: the mono font and TextMutedBrush.
    // The menus test their shortcut in ContextMenuLookTests and MenuLookTests, the tooltip in ToolTipTests.
    public class ShortcutTextLookTests
    {
        private static void AssertShortcutLook(Run text)
        {
            Assert.Equal(Tokens.Get<FontFamily>("FontFamilyMono"), text.FontFamily);
            Assert.Equal(Tokens.Get<Color>("TextMuted"), ((ISolidColorBrush)text.Foreground!).Color);
        }

        [AvaloniaFact]
        public void ContrastRatio_ShortcutTextOnThePopupCard_ReachesWcagAA()
        {
            Assert.True(ColorMix.Contrast(Tokens.Get<Color>("TextMuted"), Tokens.Get<Color>("SurfacePopup")) >= 4.5);
        }

        [AvaloniaFact]
        public void Show_AKeyCap_HasTheShortcutLookInARoundedFrame()
        {
            var cap = new ContentControl { Theme = Tokens.Get<ControlTheme>("ContentControlKeyCap"), Content = "G" };
            TestWindow.Show(cap, 300, 200);

            var frame = cap.GetVisualDescendants().OfType<Border>().Single(part => part.Name == "PART_Cap");
            var text = cap.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Name == "PART_KeyText");

            Assert.Equal("G", TextRuns.TextOf(text));
            AssertShortcutLook(TextRuns.Single(text));
            Assert.Equal(Tokens.Get<Color>("OutlineWidget"), ((ISolidColorBrush)frame.BorderBrush!).Color);
            Assert.Equal(Tokens.Get<Thickness>("KeyCapBorderThickness"), frame.BorderThickness);
            Assert.Equal(Tokens.Get<Thickness>("KeyCapPadding"), frame.Padding);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), frame.CornerRadius);
            Assert.True(frame.Bounds.Width > text.Bounds.Width);
        }
    }
}
