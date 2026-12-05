// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Input;
using CMiX.UI.Rows;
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
        [InlineData("ComboBoxItem")]
        [InlineData("ListBoxItem")]
        public void Theme_EveryRow_IsBasedOnRowItem(string key)
        {
            var rowItem = Tokens.Theme("RowItem");
            var theme = ThemeOf(key).BasedOn;
            while (theme is not null && theme != rowItem)
                theme = theme.BasedOn;
            Assert.Same(rowItem, theme);
        }

        // A setter of a theme also reaches the parts of the template that have its target type. Only the row itself is a row.
        [AvaloniaTheory]
        [InlineData("MenuItemContext")]
        [InlineData("ButtonItem")]
        [InlineData("ContentControlRow")]
        [InlineData("ComboBoxItem")]
        [InlineData("ListBoxItem")]
        public void Show_EveryRow_IsARowAndItsPartsAreNot(string theme)
        {
            var row = Row(theme);
            TestWindow.Show(row, 300, 100);

            Assert.True(PopupPressDrag.GetIsRow(row));
            Assert.DoesNotContain(row.GetVisualDescendants().OfType<Control>(), PopupPressDrag.GetIsRow);
        }

        // ButtonItem, ComboBoxItem and ContentControlRow use the one template of RowItemContent.
        [AvaloniaFact]
        public void Show_TheThreeContentRows_PutTheRootAndTheTextAtTheSamePlace()
        {
            var places = new[] { "ButtonItem", "ComboBoxItem", "ContentControlRow" }.Select(theme =>
            {
                var row = Row(theme);
                row.Width = 200;
                TestWindow.Show(row, 300, 100);
                var root = Parts.Find<Border>(row, "root");
                var presenter = Parts.Find<ContentPresenter>(row, "PART_ContentPresenter");
                var text = presenter.GetVisualDescendants().OfType<TextBlock>().Single();
                return (root.Bounds, Text: text.TranslatePoint(new Point(0, 0), row)!.Value);
            }).ToList();

            Assert.All(places, place => Assert.Equal(places[0].Bounds, place.Bounds));
            Assert.All(places, place => Assert.Equal(places[0].Text, place.Text));
        }

        private static Control Row(string theme)
        {
            if (theme == "ButtonItem")
                return new Button { Theme = Tokens.Theme(theme), Content = "Row" };
            if (theme == "ComboBoxItem")
                return new ComboBoxItem { Content = "Row" };
            if (theme == "ListBoxItem")
                return new ListBoxItem { Content = "Row" };
            if (theme == "ContentControlRow")
                return new ContentControl { Theme = Tokens.Theme(theme), Content = "Row" };
            return new MenuItem { Theme = Tokens.Theme(theme), Header = "Row" };
        }

        // A ComboBoxItem and a ListBoxItem name no theme: they take the theme of their type.
        private static ControlTheme ThemeOf(string row)
        {
            if (row == "ComboBoxItem")
                return Tokens.Theme(typeof(ComboBoxItem));
            if (row == "ListBoxItem")
                return Tokens.Theme(typeof(ListBoxItem));
            return Tokens.Theme(row);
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
        [InlineData("ComboBoxItem", "RowHoverBrush", "RowSelectedBrush", "RowSelectedHoverBrush")]
        [InlineData("ListBoxItem", "RowHoverBrush", "RowSelectedBrush", "RowSelectedHoverBrush")]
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

        private static double LeftIn(Visual row, Visual part) => part.TranslatePoint(new Point(0, 0), row)!.Value.X;

        private static double TextLeftIn(Visual row, TextBlock text) => LeftIn(row, text) + text.Padding.Left;

        [AvaloniaFact]
        public void Show_AMenuRowAndATreeRowWithAnIcon_PutTheIconAndTheTextAtTheSameX()
        {
            var size = Tokens.Get<double>("IconSize");
            var menuRow = new MenuItem { Theme = Tokens.Theme("MenuItemContext"), Header = "Row", Icon = new AppIcon { IconKey = "Close", Size = size }, Width = 200 };
            var treeRow = new RowContent { IconKey = "Close", Text = "Row", Width = 200 };
            TestWindow.Show(menuRow, 300, 100);
            TestWindow.Show(treeRow, 300, 100);

            var menuIcon = Parts.Find<ContentControl>(menuRow, "PART_IconPresenter");
            var menuText = menuRow.GetVisualDescendants().OfType<AccessText>().Single();
            var treeText = Parts.Find<TextBlock>(treeRow, "textDisplay");

            Assert.Equal(LeftIn(treeRow, treeRow.KindIcon!), LeftIn(menuRow, menuIcon), 0.5);
            Assert.Equal(TextLeftIn(treeRow, treeText), TextLeftIn(menuRow, menuText), 0.5);
        }
    }
}
