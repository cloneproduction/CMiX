using Avalonia.Headless.XUnit;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes
{
    // The sizes of the UI are one scale. XAML cannot add two tokens, so the tokens that follow ControlHeightMD
    // are written as numbers in Geometry.axaml, and this test keeps them in step. To make the UI bigger or smaller,
    // change ControlHeightMD and move the others by the same amount.
    public class ScaleTokensTests
    {
        private static double Size(string key) => Tokens.Get<double>(key);

        [AvaloniaFact]
        public void ControlHeights_EachToken_IsAnOffsetOfControlHeightMD()
        {
            var md = Size("ControlHeightMD");

            Assert.Equal(md - 10, Size("ControlHeightXS"));
            Assert.Equal(md + 4, Size("ControlHeightXL"));
            Assert.Equal(md + 8, Size("ControlHeightXXL"));
        }

        [AvaloniaFact]
        public void IconSize_TheToken_FollowsTheControlHeight()
        {
            var md = Size("ControlHeightMD");

            // An icon sits in an entry of ControlHeightMD with 5 on each side.
            Assert.Equal(md - 10, Size("IconSize"));
        }

        [AvaloniaFact]
        public void TextAreas_EachToken_IsWholeLinesOfAnEntry()
        {
            var line = Size("ControlHeightMD") - 4;

            Assert.Equal(2 * line, Size("TextAreaHeight2"));
            Assert.Equal(4 * line, Size("TextAreaHeight4"));
        }

        [AvaloniaFact]
        public void FontSize_TheToken_IsInProportionToTheEntry()
        {
            // A little less than half an entry: 12 in an entry of 24.
            Assert.InRange(Size("FontSizeMD"), Size("ControlHeightMD") / 2 - 1, Size("ControlHeightMD") / 2);
        }
    }
}
