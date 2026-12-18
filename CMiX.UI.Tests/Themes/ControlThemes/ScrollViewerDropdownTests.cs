// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // The list of each drop down has the theme ScrollViewerDropdown and is ComboBoxVisibleItems entries high.
    public class ScrollViewerDropdownTests
    {
        private static ScrollViewer OpenCombo(ControlTheme? theme)
        {
            var combo = new ComboBox
            {
                ItemsSource = Enumerable.Range(1, 30).Select(i => "Item " + i).ToList(),
                SelectedIndex = 0,
                Width = 200,
            };
            if (theme is not null)
                combo.Theme = theme;
            TestWindow.Show(combo, 400, 600);

            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            var popup = combo.GetVisualDescendants().OfType<Popup>().Single();
            return popup.Child!.GetVisualDescendants().OfType<ScrollViewer>().Single(scroll => scroll.Name == "DropDownScrollViewer");
        }

        private static ScrollViewer ShowPicker()
        {
            var picker = new ListPicker { ItemsSource = Enumerable.Range(1, 30).Select(i => "Item " + i).ToList(), Width = 200 };
            TestWindow.Show(picker, 400, 600);
            return picker.GetVisualDescendants().OfType<ScrollViewer>().Single(scroll => scroll.Name == "PART_Scroll");
        }

        [AvaloniaFact]
        public void Show_TheListOfEachDropdown_HasTheThemeAndTheHeightOfTheTokens()
        {
            var dropdown = Tokens.Theme("ScrollViewerDropdown");
            var maxHeight = Tokens.Get<int>("ComboBoxVisibleItems") * Tokens.EntryPitch - Tokens.SpacingItem;
            var combos = new[] { OpenCombo(null), OpenCombo(Tokens.Theme("ComboBoxWithButton")) };
            var scrolls = combos.Append(ShowPicker()).ToArray();

            Assert.All(scrolls, scroll =>
            {
                Assert.Same(dropdown, scroll.Theme);
                Assert.Equal(maxHeight, scroll.MaxHeight);
                Assert.Equal(ScrollBarVisibility.Hidden, scroll.VerticalScrollBarVisibility);
                Assert.Single(scroll.GetVisualDescendants().OfType<ScrollContentPresenter>());
            });
        }

        // The entries of a ComboBox list get the width of the list, so a long entry ends with an ellipsis.
        [AvaloniaFact]
        public void Show_TheListOfAComboBox_HasNoSideScroll()
        {
            var combos = new[] { OpenCombo(null), OpenCombo(Tokens.Theme("ComboBoxWithButton")) };

            Assert.All(combos, scroll => Assert.Equal(ScrollBarVisibility.Disabled, scroll.HorizontalScrollBarVisibility));
            Assert.Equal(ScrollBarVisibility.Hidden, ShowPicker().HorizontalScrollBarVisibility);
        }
    }
}
