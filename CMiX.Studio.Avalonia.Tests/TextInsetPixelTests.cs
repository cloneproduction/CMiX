// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The text of every control of height 24 starts 7 from the left edge and sits 1 up: its capitals have 7 above and 7 below.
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

        private static void AssertStartsAtTheInset(InkSpace space)
        {
            Assert.True(space.Left == Expected && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        [AvaloniaFact]
        public void Render_AListEntry_Leaves7LeftAboveAndBelowTheCapitals()
        {
            var entry = new ContentControl { Theme = Theme("EntryWithContent"), Width = Wide };

            var space = Measure(entry, entry, () => entry.Content = Capitals, () => entry.Content = null);

            AssertStartsAtTheInset(space);
        }

        // A top entry of the menu is a box with a content panel: the text starts at PaddingContent and PaddingText.
        [AvaloniaFact]
        public void Render_AMenuEntry_StartsTheCapitalsAtThePaddingAndLeaves7AboveAndBelow()
        {
            var entry = new MenuItem();
            var menu = new Menu { Items = { entry } };
            var start = ((Thickness)Application.Current!.FindResource("PaddingContent")!).Left + ((Thickness)Application.Current!.FindResource("PaddingText")!).Left;

            var space = Measure(menu, entry, () => entry.Header = Capitals, () => entry.Header = string.Empty);

            Assert.True(space.Left == start && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
        }

        [AvaloniaFact]
        public void Render_ATextBox_Leaves7LeftAboveAndBelowTheCapitals()
        {
            var box = new TextBox { Width = Wide };

            var space = Measure(box, box, () => box.Text = Capitals, () => box.Text = string.Empty);

            AssertStartsAtTheInset(space);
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

        [AvaloniaFact]
        public void Render_AButton_CentresTheCapitalsWith7AboveAndBelow()
        {
            var button = new Button { Width = Wide };

            var space = Measure(button, button, () => button.Content = Capitals, () => button.Content = null);

            Assert.True(Math.Abs(space.Left - space.Right) <= 1 && space.Top == Expected && space.Bottom == Expected, $"Measured {space}.");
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
            var iconPadding = icon.GetVisualDescendants().OfType<TextBlock>().Select(part => part.Padding).ToList();
            window.Close();

            Assert.Equal((Thickness)Application.Current!.FindResource("PaddingText")!, block.Padding);
            Assert.Equal((Thickness)Application.Current!.FindResource("PaddingContent")!, ((Border)block.Parent!).Padding);
            Assert.All(iconPadding, padding => Assert.Equal(default, padding));
        }
    }
}
