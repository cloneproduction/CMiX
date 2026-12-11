using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Texts
{
    // A long name stays on one line, ends with "..." and shows its full text on hover while it is cut.
    public class TextBlockTrimmedTests
    {
        private const string LongName = "a_very_long_name_for_a_video_file_that_can_never_fit_in_a_small_box";

        private static TextBlockTrimmed Show(string text, double width, string? toolTipText = null)
        {
            var block = new TextBlockTrimmed { Text = text, ToolTipText = toolTipText };
            var host = new Border { Width = width, Child = block };
            TestWindow.Show(new StackPanel { Children = { host } }, 600, 200);
            return block;
        }

        [AvaloniaFact]
        public void Show_ALongText_StaysOnOneLineAndEndsWithEllipsis()
        {
            var block = new TextBlockTrimmed();

            Assert.Equal(TextTrimming.CharacterEllipsis, block.TextTrimming);
            Assert.Equal(TextWrapping.NoWrap, block.TextWrapping);
        }

        [AvaloniaFact]
        public void Hover_ANameThatDoesNotFit_ShowsItsFullText()
        {
            var block = Show(LongName, 60);

            Assert.Equal(LongName, ToolTip.GetTip(block));
        }

        [AvaloniaFact]
        public void Hover_ANameThatFits_ShowsNoToolTip()
        {
            var block = Show("short", 400);

            Assert.Null(ToolTip.GetTip(block));
        }

        [AvaloniaFact]
        public void ToolTipText_ReplacesTheHoverText_EvenWhenTheNameFits()
        {
            var block = Show("short", 400, @"C:\videos\short.mp4");

            Assert.Equal(@"C:\videos\short.mp4", ToolTip.GetTip(block));
        }

        [AvaloniaFact]
        public void Show_TheStylesOfTextBlock_ApplyToIt()
        {
            var block = Show("short", 400);

            // The library style gives every TextBlock the vertical alignment Center.
            Assert.Equal(Avalonia.Layout.VerticalAlignment.Center, block.VerticalAlignment);
        }
    }
}
