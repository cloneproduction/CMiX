// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Search;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The capitals of the text of a control of height 24 have 7 above and 7 below.
    // A text at the edge of a box starts PaddingContent and SpacingContent from the outer edge, also the text of a text box.
    // The test renders each control with its text and without it. The pixels that change are the ink of the text.
    // This needs the real renderer, which TestAppBuilder starts, because only it has the real metrics of the font.
    public class TextInsetPixelTests
    {
        private const double Wide = 120;
        private const double Inset = 10;
        private const string Capitals = "EH";
        private const int Expected = 7;

        // The free pixels between the ink and each edge of the control.
        private sealed record InkSpace(int Left, int Top, int Right, int Bottom);

        private static ControlTheme Theme(string key) => (ControlTheme)Application.Current!.FindResource(key)!;

        private static InkSpace Measure(Control target, Control measured, Action showText, Action hideText)
        {
            Canvas.SetLeft(target, Inset);
            Canvas.SetTop(target, Inset);
            var window = new Window { Width = 320, Height = 100, Background = new SolidColorBrush(Color.Parse("#FF111113")), Content = new Canvas { Children = { target } } };
            window.Show();

            showText();
            var withText = InkFrame.Capture(window);
            var origin = measured.TranslatePoint(new Point(0, 0), window)!.Value;
            var bounds = new PixelRect((int)Math.Round(origin.X), (int)Math.Round(origin.Y), (int)Math.Round(measured.Bounds.Width), (int)Math.Round(measured.Bounds.Height));
            hideText();
            var withoutText = InkFrame.Capture(window);
            window.Close();

            var ink = withText.InkIn(withoutText, bounds);
            Assert.True(ink.HasValue, "The text draws no ink.");
            var box = ink.Value;
            return new InkSpace(box.X - bounds.X, box.Y - bounds.Y, bounds.Right - box.Right, bounds.Bottom - box.Bottom);
        }

        [AvaloniaFact]
        public void Render_AListEntry_StartsTheCapitalsAtTheTextEdgeAndLeaves7AboveAndBelow()
        {
            var entry = new ContentControl { Theme = Theme("EntryWithContent"), Width = Wide };

            var space = Measure(entry, entry, () => entry.Content = Capitals, () => entry.Content = null);

            Assert.True(space.Left == TextEdge && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        // A text after an icon starts at the end of the icon, SpacingContent and the side of PaddingText.
        [AvaloniaFact]
        public void Render_AListEntryWithAnIcon_StartsTheCapitalsAfterTheIconAndLeaves7AboveAndBelow()
        {
            var content = new ContentIconName { IconKey = "Settings" };
            var entry = new ContentControl { Theme = Theme("EntryWithContent"), Width = Wide, Content = content };
            var afterIcon = ((Thickness)Application.Current!.FindResource("PaddingContent")!).Left + (double)Application.Current!.FindResource("IconSize")!
                + (double)Application.Current!.FindResource("SpacingContent")! + ((Thickness)Application.Current!.FindResource("PaddingText")!).Left;

            var space = Measure(entry, entry, () => content.Text = Capitals, () => content.Text = string.Empty);

            Assert.True(space.Left == afterIcon && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        // A text at the edge of a box starts PaddingContent and SpacingContent from the outer edge, as far in as the ink of an icon.
        private static double TextEdge => ((Thickness)Application.Current!.FindResource("PaddingContent")!).Left + (double)Application.Current!.FindResource("SpacingContent")!;

        [AvaloniaFact]
        public void Render_ATextTab_StartsTheCapitalsAtTheTextEdgeAndLeaves7AboveAndBelow()
        {
            var tab = new TabItem { Theme = Theme("TabItemText"), Width = Wide };

            var space = Measure(tab, tab, () => tab.Header = Capitals, () => tab.Header = string.Empty);

            Assert.True(space.Left == TextEdge && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        // A top entry of the menu is a box with a content panel: its text is at the edge of the box.
        [AvaloniaFact]
        public void Render_AMenuEntry_StartsTheCapitalsAtTheTextEdgeAndLeaves7AboveAndBelow()
        {
            var entry = new MenuItem();
            var menu = new Menu { Items = { entry } };

            var space = Measure(menu, entry, () => entry.Header = Capitals, () => entry.Header = string.Empty);

            Assert.True(space.Left == TextEdge && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        [AvaloniaFact]
        public void Render_APickerToggle_StartsTheCapitalsAtTheTextEdgeAndLeaves7AboveAndBelow()
        {
            var toggle = new ToggleButton { Theme = Theme("ToggleButtonComboBox"), Width = Wide };

            var space = Measure(toggle, toggle, () => toggle.Content = Capitals, () => toggle.Content = string.Empty);

            Assert.True(space.Left == TextEdge && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        [AvaloniaFact]
        public void Render_AButtonThatFitsItsText_StartsTheCapitalsAtTheTextEdge()
        {
            var button = new Button { Content = Capitals };

            var space = Measure(button, button, () => { }, () => button.GetVisualDescendants().OfType<TextBlock>().Single().Opacity = 0);

            Assert.True(space.Left == TextEdge, $"Measured {space}.");
        }

        // The first glyph of a text box is at the text edge within 1: the glyph carries its own air.
        [AvaloniaFact]
        public void Render_ATextBox_StartsTheCapitalsAtTheTextEdgeAndLeaves7AboveAndBelow()
        {
            var box = new TextBox { Width = Wide };

            var space = Measure(box, box, () => box.Text = Capitals, () => box.Text = string.Empty);

            Assert.True(Math.Abs(space.Left - TextEdge) <= 1 && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        // The text area of a typewriter starts its first glyph at the text edge within 1, and its first line PaddingTight below the top edge.
        [AvaloniaFact]
        public void Render_ATypeWriterTextArea_StartsTheCapitalsAtTheTextEdgeAndTheLineAtPaddingTight()
        {
            var area = new TextBox { Width = Wide, Theme = Theme("TextBoxTypeWriter") };

            var space = Measure(area, area, () => area.Text = Capitals, () => area.Text = string.Empty);
            area.Text = Capitals;
            var presenter = area.GetVisualDescendants().OfType<global::Avalonia.Controls.Presenters.TextPresenter>().Single();
            var lineTop = presenter.TranslatePoint(new Point(0, 0), area)!.Value.Y;

            Assert.True(Math.Abs(space.Left - TextEdge) <= 1, $"Measured {space}.");
            Assert.Equal(((Thickness)Application.Current!.FindResource("PaddingTight")!).Top, lineTop);
        }

        // The text of a search field is a text part after the magnifier: within 1 of the place of a text after an icon.
        [AvaloniaFact]
        public void Render_ASearchField_StartsTheCapitalsAfterTheMagnifier()
        {
            var search = new TextBoxSearch { Width = Wide };
            var afterIcon = ((Thickness)Application.Current!.FindResource("PaddingContent")!).Left + (double)Application.Current!.FindResource("IconSize")!
                + (double)Application.Current!.FindResource("SpacingContent")! + ((Thickness)Application.Current!.FindResource("PaddingText")!).Left;

            var space = Measure(search, search, () => search.Text = Capitals, () => search.Text = string.Empty);

            Assert.True(Math.Abs(space.Left - afterIcon) <= 1 && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        // The caption of a slider is a text at the edge of the box: its first glyph is at the text edge within 1.
        [AvaloniaFact]
        public void Render_ASlider_StartsTheCaptionAtTheTextEdgeAndLeaves7AboveAndBelow()
        {
            var slider = new CMiX.UI.Controls.Number.SliderCMiX { Width = Wide * 2, Minimum = 0, Maximum = 1, Value = 0 };

            var space = Measure(slider, slider, () => slider.Caption = Capitals, () => slider.Caption = string.Empty);

            Assert.True(Math.Abs(space.Left - TextEdge) <= 1 && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        // The caption inside a DragValue is a text part after the place of the sub button: within 1 of a text after an icon.
        [AvaloniaFact]
        public void Render_ADragValueWithTheCaptionInside_StartsTheCapitalsAfterThePlaceOfTheSubButton()
        {
            var drag = new CMiX.UI.Controls.Number.DragValue { Width = Wide * 2, Theme = Theme("DragValueInlineCaption") };
            var afterIcon = ((Thickness)Application.Current!.FindResource("PaddingContent")!).Left + (double)Application.Current!.FindResource("IconSize")!
                + (double)Application.Current!.FindResource("SpacingContent")! + ((Thickness)Application.Current!.FindResource("PaddingText")!).Left;

            var space = Measure(drag, drag, () => drag.Caption = Capitals, () => drag.Caption = string.Empty);

            Assert.True(Math.Abs(space.Left - afterIcon) <= 1 && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        [AvaloniaFact]
        public void Render_AContextMenuEntry_Leaves7AboveAndBelowTheCapitals()
        {
            var entry = new MenuItem { Theme = Theme("MenuItemContext"), Width = Wide };

            var space = Measure(entry, entry, () => entry.Header = Capitals, () => entry.Header = string.Empty);

            Assert.True(space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        // The No match line sizes to its text, so only its start is checked.
        [AvaloniaFact]
        public void Render_TheNoMatchLine_Leaves7LeftOfTheCapitals()
        {
            var line = new TextBlock { Classes = { "noMatch" }, Width = Wide };

            var space = Measure(line, line, () => line.Text = Capitals, () => line.Text = string.Empty);

            Assert.True(space.Left == Expected, $"Measured {space}.");
        }

        // The capitals carry 1 of air at one side, and the layout rounds a half pixel to even: the ink is centred within 2.
        [AvaloniaFact]
        public void Render_AButton_CentresTheCapitalsWith7AboveAndBelow()
        {
            var button = new Button { Width = Wide };

            var space = Measure(button, button, () => button.Content = Capitals, () => button.Content = null);

            Assert.True(Math.Abs(space.Left - space.Right) <= 2 && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        [AvaloniaFact]
        public void Show_AButtonWithAText_PadsTheTextAndNotAnIcon()
        {
            var text = new Button { Content = Capitals };
            var icon = new Button { Content = new AppIcon { IconKey = "Add" } };
            var window = new Window { Content = new StackPanel { Children = { text, icon } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var block = text.GetVisualDescendants().OfType<TextBlock>().Single();
            var textPadding = block.Padding;
            var iconPadding = icon.GetVisualDescendants().OfType<TextBlock>().Select(part => part.Padding).ToList();
            window.Close();

            Assert.Equal((Thickness)Application.Current!.FindResource("PaddingText")!, textPadding);
            Assert.Equal((Thickness)Application.Current!.FindResource("PaddingContent")!, ((Border)block.Parent!.Parent!).Padding);
            Assert.All(iconPadding, padding => Assert.Equal(default, padding));
        }
    }
}
