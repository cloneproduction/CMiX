// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The rows of the menus, of the lists to pick from and of the search lists have one look: RowItem.
    public class RowItemTests
    {
        [AvaloniaTheory]
        [InlineData("MenuItemContext")]
        [InlineData("ButtonItem")]
        [InlineData("ContentControlRow")]
        public void Theme_EveryRow_IsBasedOnRowItem(string key)
        {
            Assert.Same(Tokens.Theme("RowItem"), Tokens.Theme(key).BasedOn);
        }

        private static Control Row(string theme)
        {
            if (theme == "ButtonItem")
                return new Button { Theme = Tokens.Theme(theme), Content = "Row" };
            if (theme == "ComboBoxItemCMiX")
                return new ComboBoxItem { Theme = Tokens.Theme(theme), Content = "Row" };
            if (theme == "ListBoxItemCMiX")
                return new ListBoxItem { Theme = Tokens.Theme(theme), Content = "Row" };
            if (theme == "ContentControlRow")
                return new ContentControl { Theme = Tokens.Theme(theme), Content = "Row" };
            return new MenuItem { Theme = Tokens.Theme(theme), Header = "Row" };
        }

        private static Color FillIn(string theme, params string[] states)
        {
            var row = Row(theme);
            TestWindow.Show(row, 300, 100);
            foreach (var state in states)
                PseudoClassInput.Set(row, state);
            Dispatcher.UIThread.RunJobs();
            return ((ISolidColorBrush)Parts.Find<Border>(row, "root").Background!).Color;
        }

        [AvaloniaTheory]
        [InlineData("ButtonItem", "RowHoverBrush", "RowSelectedBrush", "RowSelectedHoverBrush")]
        [InlineData("ComboBoxItemCMiX", "RowHoverBrush", "RowSelectedBrush", "RowSelectedHoverBrush")]
        [InlineData("ListBoxItemCMiX", "RowHoverBrush", "RowSelectedBrush", "RowSelectedHoverBrush")]
        [InlineData("MenuItemContext", "RowHoverBrush", "RowHoverBrush", "RowHoverBrush")]
        public void Background_HoverSelectedAndBoth_IsTheBrushOfTheState(string theme, string hover, string selected, string selectedHover)
        {
            Assert.Equal(Tokens.Color(hover), FillIn(theme, ":pointerover"));
            Assert.Equal(Tokens.Color(selected), FillIn(theme, ":selected"));
            Assert.Equal(Tokens.Color(selectedHover), FillIn(theme, ":selected", ":pointerover"));
        }

        // The owner of a ContentControlRow moves the highlight. The pointer alone does not light it.
        [AvaloniaFact]
        public void Background_ContentControlRow_IsLitByTheHighlightOnly()
        {
            Assert.Equal(Colors.Transparent, FillIn("ContentControlRow", ":pointerover"));

            var row = Row("ContentControlRow");
            TestWindow.Show(row, 300, 100);
            row.Classes.Add("highlighted");
            PseudoClassInput.Set(row, ":pointerover");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("RowHoverBrush"), ((ISolidColorBrush)Parts.Find<Border>(row, "root").Background!).Color);
        }
    }
}
