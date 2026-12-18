// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.KeyHints;
using CMiX.UI.Popups.Frames;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A shortcut is in the mono font and sits on the line of its title or its name: in a tooltip and in a menu entry.
    // A key of a hint strip sits on the line of its word.
    // The mono font has a smaller line box than the font of the title, so the test needs the real fonts of TestAppBuilder.
    public class ShortcutBaselineTests
    {
        private const double Tolerance = 0.5;

        private static Window Show(Control content)
        {
            var window = new Window { Width = 500, Height = 400, Content = content };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        // The y of the baseline of the first line of a text, in the space of another visual.
        private static double BaselineOf(TextBlock block, Visual space) =>
            block.TranslatePoint(new Point(0, block.Padding.Top + block.TextLayout.TextLines[0].Baseline), space)!.Value.Y;

        private static bool HoldsRun(TextBlock block, string text) => block.Inlines is { Count: > 0 } inlines && inlines.Text == text;

        [AvaloniaFact]
        public void Show_TheShortcutOfATooltip_SitsOnTheBaselineOfTheTitle()
        {
            var tip = new ToolTip { Content = new TipContent("Add", "Shift+A") };
            var window = Show(tip);

            var title = tip.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == "Add");
            var shortcut = tip.GetVisualDescendants().OfType<TextBlock>().Single(block => HoldsRun(block, "Shift+A"));
            var expected = BaselineOf(title, tip);
            var actual = BaselineOf(shortcut, tip);
            window.Close();

            Assert.Equal(expected, actual, Tolerance);
        }

        [AvaloniaFact]
        public void Open_AMenuEntryWithAShortcut_PutsTheShortcutOnTheBaselineOfTheName()
        {
            var entry = new MenuItem { Header = "Duplicate", InputGesture = new KeyGesture(Key.D, KeyModifiers.Control) };
            var menu = new ContextMenu { ItemsSource = new object[] { entry } };
            var owner = new Border { Width = 200, Height = 30, ContextMenu = menu };
            var window = Show(owner);
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();

            var name = entry.GetVisualDescendants().OfType<TextBlock>().First(text => text.Text == "Duplicate");
            var shortcut = entry.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "PART_InputGestureText");
            var expected = BaselineOf(name, entry);
            var actual = BaselineOf(shortcut, entry);
            menu.Close();
            window.Close();

            Assert.Equal(expected, actual, Tolerance);
        }

        [AvaloniaFact]
        public void Show_AHintKey_SitsOnTheBaselineOfItsWord()
        {
            var strip = new KeyHintStrip { Content = new KeyHintContent(string.Empty, new[] { new KeyHint("E", "open") }), VerticalAlignment = VerticalAlignment.Bottom };
            var window = Show(strip);

            var key = strip.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "E");
            var word = strip.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "open");
            var expected = BaselineOf(word, strip);
            var actual = BaselineOf(key, strip);
            window.Close();

            Assert.Equal(expected, actual, Tolerance);
        }
    }
}
