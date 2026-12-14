// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // The slider draws its frame in two layers and cannot use BorderInput. In each state it shows the same fill, outline
    // and dim as the BorderInput frame of a DragValue, and its value text has the same dim as the value of a DragValue.
    public class InputLookTests
    {
        private sealed record Frame(Color Fill, Color Outline, double Opacity);

        private sealed record Look(Frame Frame, double TextOpacity);

        private static Color ColorOf(IBrush? brush) => ((ISolidColorBrush)brush!).Color;

        // The opacity that the user sees: the product of the part and its ancestors up to the control.
        private static double VisibleOpacity(Visual part, Visual control)
        {
            var opacity = 1.0;
            foreach (var visual in part.GetSelfAndVisualAncestors())
            {
                opacity *= visual.Opacity;
                if (ReferenceEquals(visual, control))
                    break;
            }

            return opacity;
        }

        private static SliderCMiX NewSlider() => new() { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 };

        private static DragValue NewDragValue() => new() { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 };

        private static Look LookOf(SliderCMiX slider)
        {
            var surface = Parts.Find<BorderPositioned>(slider, "sliderSurface");
            var line = Parts.Find<BorderPositioned>(slider, "sliderBorder");
            var text = Parts.Find<Control>(slider, "textDisplay").GetSelfAndVisualDescendants().OfType<TextBlock>().First();
            return new Look(new Frame(ColorOf(surface.Background), ColorOf(line.BorderBrush), VisibleOpacity(surface, slider)), VisibleOpacity(text, slider));
        }

        private static Look LookOf(DragValue drag)
        {
            var frame = Parts.Find<BorderPositioned>(drag, "borderValueDisplay");
            var text = Parts.Find<TextBlock>(drag, "valueDisplay");
            return new Look(new Frame(ColorOf(frame.Background), ColorOf(frame.BorderBrush), VisibleOpacity(frame, drag)), VisibleOpacity(text, drag));
        }

        private static void Show(Control control)
        {
            TestWindow.Show(control, 300, 100);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Show_AtRest_TheSliderHasTheLookOfADragValue()
        {
            var slider = NewSlider();
            var drag = NewDragValue();
            Show(slider);
            Show(drag);

            Assert.Equal(new Frame(Tokens.Color("SurfaceInputBrush"), Tokens.Color("OutlineInputBrush"), 1), LookOf(drag).Frame);
            Assert.Equal(LookOf(drag), LookOf(slider));
        }

        // The hover target is the body of the slider, mainBorder, and the frame of the DragValue.
        [AvaloniaFact]
        public void Show_UnderThePointer_TheSliderHasTheLookOfADragValue()
        {
            var slider = NewSlider();
            var drag = NewDragValue();
            Show(slider);
            Show(drag);

            PseudoClassInput.Set(slider, ":pointerover");
            PseudoClassInput.Set(Parts.Find<Border>(slider, "mainBorder"), ":pointerover");
            PseudoClassInput.Set(drag, ":pointerover");
            PseudoClassInput.Set(Parts.Find<BorderPositioned>(drag, "borderValueDisplay"), ":pointerover");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new Frame(Tokens.Color("SurfaceInputHoverBrush"), Tokens.Color("OutlineInputHoverBrush"), 1), LookOf(drag).Frame);
            Assert.Equal(LookOf(drag), LookOf(slider));
        }

        [AvaloniaFact]
        public void Show_Pressed_TheSliderHasTheLookOfADragValue()
        {
            var slider = NewSlider();
            var drag = NewDragValue();
            Show(slider);
            Show(drag);

            PseudoClassInput.Set(slider, ":pressed");
            PseudoClassInput.Set(drag, ":pressed");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new Frame(Tokens.Color("SurfaceInputPressedBrush"), Tokens.Color("OutlineInputHoverBrush"), 1), LookOf(drag).Frame);
            Assert.Equal(LookOf(drag), LookOf(slider));
        }

        [AvaloniaFact]
        public void Show_Disabled_TheSliderIsAsDimAsADragValue()
        {
            var slider = NewSlider();
            var drag = NewDragValue();
            slider.IsEnabled = false;
            drag.IsEnabled = false;
            Show(slider);
            Show(drag);

            var dim = Tokens.Get<double>("OpacityDisabled");
            Assert.Equal(new Frame(Tokens.Color("SurfaceInputBrush"), Tokens.Color("OutlineInputBrush"), dim), LookOf(drag).Frame);
            Assert.Equal(LookOf(drag), LookOf(slider));
        }

        // A read-only value takes no input but is not dimmed.
        [AvaloniaFact]
        public void Show_ReadOnly_TheSliderIsNotDimmedAsADragValue()
        {
            var slider = NewSlider();
            var drag = NewDragValue();
            slider.IsReadOnly = true;
            drag.IsReadOnly = true;
            Show(slider);
            Show(drag);

            Assert.False(Parts.Find<Border>(slider, "mainBorder").IsEffectivelyEnabled);
            Assert.False(Parts.Find<BorderPositioned>(drag, "borderValueDisplay").IsEffectivelyEnabled);
            Assert.Equal(new Frame(Tokens.Color("SurfaceInputBrush"), Tokens.Color("OutlineInputBrush"), 1), LookOf(drag).Frame);
            Assert.Equal(LookOf(drag), LookOf(slider));
        }

        // The frame of a disabled field dims its text. The text is not dimmed a second time.
        [AvaloniaFact]
        public void Show_Disabled_DimsTheTextInsideTheFrameOnce()
        {
            var slider = NewSlider();
            slider.Caption = "Speed";
            var drag = NewDragValue();
            var inline = new DragValue { Value = 2, Caption = "Size", Width = 160, Theme = Tokens.Theme("DragValueInlineCaption") };
            var gesture = new TextBoxKeyGesture { Width = 160 };
            slider.IsEnabled = false;
            drag.IsEnabled = false;
            inline.IsEnabled = false;
            gesture.IsEnabled = false;
            Show(slider);
            Show(drag);
            Show(inline);
            Show(gesture);

            var dim = Tokens.Get<double>("OpacityDisabled");
            Assert.Equal(dim, VisibleOpacity(ValueText(slider), slider));
            Assert.Equal(dim, VisibleOpacity(Parts.Find<TextBlock>(slider, "sliderName"), slider));
            Assert.Equal(dim, VisibleOpacity(ValueText(drag), drag));
            Assert.Equal(dim, VisibleOpacity(ValueText(inline), inline));
            Assert.Equal(dim, VisibleOpacity(Parts.Find<TextBlock>(inline, "captionDisplay"), inline));
            Assert.Equal(dim, VisibleOpacity(Parts.Find<TextBlock>(gesture, "gestureText"), gesture));
        }

        // A read-only value keeps its frame at full opacity and dims its text.
        [AvaloniaFact]
        public void Show_ReadOnly_DimsTheTextAndNotTheFrame()
        {
            var slider = NewSlider();
            slider.Caption = "Speed";
            var drag = NewDragValue();
            slider.IsReadOnly = true;
            drag.IsReadOnly = true;
            Show(slider);
            Show(drag);

            var dim = Tokens.Get<double>("OpacityDisabled");
            Assert.Equal(1, LookOf(slider).Frame.Opacity);
            Assert.Equal(1, LookOf(drag).Frame.Opacity);
            Assert.Equal(dim, VisibleOpacity(ValueText(slider), slider));
            Assert.Equal(dim, VisibleOpacity(Parts.Find<TextBlock>(slider, "sliderName"), slider));
            Assert.Equal(dim, VisibleOpacity(ValueText(drag), drag));
        }

        private static TextBlock ValueText(Control control) => Parts.Find<TextBlock>(control, "valueDisplay");

        private static Rect BoundsIn(Visual root, Control part) => new(part.TranslatePoint(default, root)!.Value, part.Bounds.Size);

        [AvaloniaFact]
        public void Show_ASliderAndADragValue_ShowTheValueWithOneTemplate()
        {
            var slider = NewSlider();
            var drag = NewDragValue();
            Show(slider);
            Show(drag);

            var template = Tokens.Get<object>("DataTemplateValueText");
            Assert.Same(template, Parts.Find<ContentPresenter>(slider, "textDisplay").ContentTemplate);
            Assert.Same(template, drag.DisplayTemplate);
        }

        // A text at the edge of a box starts PaddingContent and SpacingContent from the outer edge.
        private static double TextEdge => Tokens.Get<Thickness>("PaddingContent").Left + Tokens.Get<double>("SpacingContent");

        // The slider, a text box and a DragValue look the same: the caption of the slider and the text of a text box start at
        // the text edge, and the value of the slider ends there. The caption inside a DragValue starts after the place of its
        // sub button, as a text after an icon.
        [AvaloniaFact]
        public void Show_ASliderATextBoxAndADragValue_PutTheirFirstGlyphAtTheTextEdgeOrAfterTheButton()
        {
            var slider = NewSlider();
            slider.Caption = "Speed";
            var box = new TextBox { Width = 160, Text = "Speed" };
            var inline = new DragValue { Value = 2, Caption = "Speed", Width = 160, Theme = Tokens.Theme("DragValueInlineCaption") };
            Show(slider);
            Show(box);
            Show(inline);

            var value = ValueText(slider);
            var valueEnd = BoundsIn(slider, value).Left + value.TextLayout.HitTestTextPosition(0).X + value.TextLayout.WidthIncludingTrailingWhitespace;
            var afterButton = Tokens.Get<Thickness>("PaddingContent").Left + Tokens.Get<double>("IconSize") + Tokens.Get<double>("SpacingContent")
                + Tokens.Get<Thickness>("PaddingText").Left;
            Assert.Equal(TextEdge, BoundsIn(slider, Parts.Find<TextBlock>(slider, "sliderName")).Left, 3);
            Assert.Equal(slider.Bounds.Width - TextEdge, valueEnd, 3);
            Assert.Equal(TextEdge, BoundsIn(box, box.GetVisualDescendants().OfType<TextPresenter>().Single()).Left, 3);
            Assert.Equal(afterButton, BoundsIn(inline, Parts.Find<TextBlock>(inline, "captionDisplay")).Left, 3);
        }

        [AvaloniaFact]
        public void Show_AValueWiderThanANarrowSlider_IsNotScaled()
        {
            var slider = new SliderCMiX { Minimum = 0, Maximum = 10000, Value = 1234.5, Width = 30 };
            var drag = NewDragValue();
            Show(slider);
            Show(drag);

            var text = ValueText(slider);
            Assert.Empty(text.GetVisualAncestors().OfType<Viewbox>());
            Assert.Equal(ValueText(drag).FontSize, text.FontSize);
        }
    }
}
