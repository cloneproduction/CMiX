// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Panels
{
    // Two rows are SpacingSM apart. A row and a section are SpacingMD apart. Two sections next to each other are SpacingItem apart.
    public class StackPanelSectionsTests
    {
        private static ExpanderIndented Section(string header) =>
            new() { Header = header, Content = new Border { Height = 20 } };

        private static double GapBetween(Control above, Control below) => below.Bounds.Y - above.Bounds.Bottom;

        [AvaloniaFact]
        public void Show_TwoSectionsNextToEachOther_AreSpacingItemApart()
        {
            var first = Section("First");
            var second = Section("Second");
            TestWindow.Show(new StackPanelSections { Children = { first, second } }, 200, 300);

            Assert.Equal(Tokens.Get<double>("SpacingItem"), GapBetween(first, second));
        }

        [AvaloniaFact]
        public void Show_TwoStacksThatMeetAtTwoSections_AreSpacingItemApart()
        {
            var last = Section("Last");
            var first = Section("First");
            var above = new ContentPresenter { Content = new StackPanelSections { Children = { new Border { Height = 20 }, last } } };
            var below = new ContentPresenter { Content = new StackPanelSections { Children = { first, new Border { Height = 20 } } } };
            var window = TestWindow.Show(new StackPanelSections { Children = { above, below } }, 200, 300);

            var gap = first.TranslatePoint(new Point(), window)!.Value.Y - last.TranslatePoint(new Point(0, last.Bounds.Height), window)!.Value.Y;

            Assert.Equal(Tokens.Get<double>("SpacingItem"), gap, 3);
        }

        [AvaloniaFact]
        public void Show_ARowAndASection_AreSpacingMDApart()
        {
            var row = new Border { Height = 20 };
            var section = Section("Section");
            var after = new Border { Height = 20 };
            TestWindow.Show(new StackPanelSections { Children = { row, section, after } }, 200, 300);

            Assert.Equal(Tokens.Get<double>("SpacingMD"), GapBetween(row, section));
            Assert.Equal(Tokens.Get<double>("SpacingMD"), GapBetween(section, after));
        }

        [AvaloniaFact]
        public void Show_AHiddenSection_TakesNoGap()
        {
            var first = Section("First");
            var hidden = Section("Hidden");
            hidden.IsVisible = false;
            var last = Section("Last");
            var row = new Border { Height = 20 };
            var panel = new StackPanelSections { Children = { first, hidden, last, row } };
            TestWindow.Show(panel, 200, 300);

            Assert.Equal(Tokens.Get<double>("SpacingItem"), GapBetween(first, last));
            Assert.Equal(Tokens.Get<double>("SpacingMD"), GapBetween(last, row));
            Assert.Equal(row.Bounds.Bottom, panel.DesiredSize.Height, 3);
        }

        [AvaloniaFact]
        public void Show_TwoRows_AreSpacingSMApart()
        {
            var first = new Border { Height = 20 };
            var second = new Border { Height = 20 };
            var panel = new StackPanelSections { Children = { first, second } };
            TestWindow.Show(panel, 200, 100);

            Assert.Equal(Tokens.Get<double>("SpacingSM"), second.Bounds.Y - first.Bounds.Bottom);
        }

        // The rows of a filter end in a presenter, and the Blend section starts the next presenter.
        [AvaloniaFact]
        public void Show_AStackOfRowsAndAStackThatStartsWithASection_AreSpacingMDApart()
        {
            var row = new Border { Height = 20 };
            var section = Section("Blend");
            var above = new ContentPresenter { Content = new StackPanelSections { Children = { new Border { Height = 20 }, row } } };
            var below = new ContentPresenter { Content = new StackPanelSections { Children = { section } } };
            var window = TestWindow.Show(new StackPanelSections { Children = { above, below } }, 200, 300);

            var gap = section.TranslatePoint(new Point(), window)!.Value.Y - row.TranslatePoint(new Point(0, row.Bounds.Height), window)!.Value.Y;

            Assert.Equal(Tokens.Get<double>("SpacingMD"), gap, 3);
        }
    }
}
