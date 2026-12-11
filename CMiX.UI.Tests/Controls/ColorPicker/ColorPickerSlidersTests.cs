using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Tests.Support;

namespace CMiX.UI.Tests.Controls.ColorPicker
{
    // The picker hides the inactive mode panel (HSV or RGB) with the class hiddenMode, an opacity and not IsVisible,
    // so each panel keeps its room and the picker keeps its height when the mode changes.
    // The HEX box is under the sliders in both modes.
    public class ColorPickerSlidersTests
    {
        [AvaloniaFact]
        public void ColorMode_EachMode_KeepsTheHeightOfThePicker()
        {
            var picker = new ColorPickerSliders
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };

            var window = new Window
            {
                Content = picker,
                Width = 400,
                Height = 800,
                SizeToContent = SizeToContent.Manual
            };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var radios = picker.GetVisualDescendants().OfType<RadioButton>().ToList();
            var hsvRadio = radios.Single(r => r.Name == "hsvRadio");
            var rgbRadio = radios.Single(r => r.Name == "rgbRadio");

            hsvRadio.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            var baselineHeight = picker.Bounds.Height;
            Assert.True(baselineHeight > 0, "Expected the picker to have measured a positive height.");

            foreach (var radio in new[] { rgbRadio, hsvRadio })
            {
                radio.IsChecked = true;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(baselineHeight, picker.Bounds.Height);
            }
        }

        [AvaloniaTheory]
        [InlineData("hsvRadio")]
        [InlineData("rgbRadio")]
        public void HexBox_EachMode_IsShownAndEditable(string mode)
        {
            var picker = new ColorPickerSliders();
            var window = new Window { Content = picker, Width = 400, Height = 800 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            picker.GetVisualDescendants().OfType<RadioButton>().Single(r => r.Name == mode).IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            var hexBox = picker.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "hexBox");
            Assert.True(hexBox.IsEffectivelyVisible);
            Assert.True(hexBox.IsEffectivelyEnabled);
            Assert.Equal(1, hexBox.Opacity);
            Assert.Equal(2, picker.GetVisualDescendants().OfType<RadioButton>().Count());
        }

        [AvaloniaFact]
        public void HexBox_Typing_ChangesTheColorOnlyOnEnter()
        {
            var picker = new ColorPickerSliders();
            var window = new Window { Content = picker, Width = 400, Height = 800 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var before = picker.SelectedColor;
            var hexBox = picker.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "hexBox");
            hexBox.Focus();
            Dispatcher.UIThread.RunJobs();
            hexBox.SelectAll();

            KeyInput.TypeOnFocus(hexBox, "#FF112233");

            Assert.Equal(before, picker.SelectedColor);

            KeyInput.Press(hexBox, Key.Enter);

            Assert.Equal(Color.Parse("#FF112233"), picker.SelectedColor);
        }

        [AvaloniaFact]
        public void HexBox_EnterOnATextThatIsNotAColor_ShowsTheColorAgain()
        {
            var picker = new ColorPickerSliders();
            var window = new Window { Content = picker, Width = 400, Height = 800 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var before = picker.SelectedColor;
            var hexBox = picker.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "hexBox");
            var shown = hexBox.Text;
            hexBox.Focus();
            Dispatcher.UIThread.RunJobs();
            hexBox.SelectAll();

            KeyInput.TypeOnFocus(hexBox, "red?");
            KeyInput.Press(hexBox, Key.Enter);

            Assert.Equal(before, picker.SelectedColor);
            Assert.Equal(shown, hexBox.Text);
        }
    }
}
