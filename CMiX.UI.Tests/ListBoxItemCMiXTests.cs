// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.String;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The row of ListBoxCMiX and of a plain ListBox has the surfaces of a tree row, and a bar in the ItemBorderBrush of the list.
    public class ListBoxItemCMiXTests
    {
        private sealed class Row
        {
            public Row(string name) { Name = name; }
            public string Name { get; }
            public bool IsHidden { get; set; }
        }

        private static readonly IBrush Kind = new SolidColorBrush(Color.FromRgb(0x73, 0xBB, 0x43));

        private static ObservableCollection<Row> Rows() => new() { new("one"), new("two") };

        private static FuncDataTemplate<Row> RowTemplate() =>
            new((row, _) => new ListItemIcon { Icon = "Folder", Title = row.Name, IsChecked = row.IsHidden });

        private static ListBoxCMiX ShowList(IBrush? brush, ObservableCollection<Row> rows)
        {
            var list = new ListBoxCMiX { ItemsSource = rows, ItemBorderBrush = brush, ItemTemplate = RowTemplate() };
            TestWindow.Show(list, 300, 300);
            return list;
        }

        private static ListBoxItem ContainerAt(ListBox list, int index) => Assert.IsType<ListBoxItem>(list.ContainerFromIndex(index));

        private static Border Part(ListBoxItem row, string name) =>
            row.GetVisualDescendants().OfType<Border>().Single(border => border.Name == name);

        private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

        private static Color TextOf(ListBoxItem row) => ColorOf(row.GetVisualDescendants().OfType<TextBoxEditable>().Single().Foreground);

        private static AppIcon IconOf(ListBoxItem row) => row.GetVisualDescendants().OfType<ListItemIcon>().Single().GetVisualDescendants().OfType<AppIcon>().First();

        private static double LeftOf(Visual part, Visual item) => part.TranslatePoint(new Point(0, 0), item)!.Value.X;

        private static void Hover(ListBoxItem row)
        {
            PseudoClassInput.Set(row, ":pointerover");
            Dispatcher.UIThread.RunJobs();
        }

        private static void Select(ListBox list, int index)
        {
            list.SelectedIndex = index;
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Show_ARowAtRest_HasTheRestBandTheRestTextAndNoBar()
        {
            var row = ContainerAt(ShowList(Kind, Rows()), 0);

            Assert.Equal(Tokens.Color("RowRestBandBrush"), ColorOf(Part(row, "root").Background));
            Assert.Equal(Tokens.Color("TreeTextRestBrush"), TextOf(row));
            Assert.False(Part(row, "bar").IsVisible);
        }

        [AvaloniaFact]
        public void Hover_ARow_HasTheHoverSurfaceAndTheKindBarAtTheHoverOpacity()
        {
            var row = ContainerAt(ShowList(Kind, Rows()), 0);

            Hover(row);

            var bar = Part(row, "bar");
            Assert.Equal(Tokens.Color("RowHoverBrush"), ColorOf(Part(row, "root").Background));
            Assert.Equal(Tokens.Color("ForegroundBrush"), TextOf(row));
            Assert.True(bar.IsVisible);
            Assert.Same(Kind, bar.Background);
            Assert.Equal(Tokens.Get<double>("RowHoverBorderOpacity"), bar.Opacity);
        }

        [AvaloniaFact]
        public void Select_ARow_HasTheSelectedSurfaceAndAFullKindBarAtTheLeft()
        {
            var list = ShowList(Kind, Rows());
            var row = ContainerAt(list, 0);

            Select(list, 0);

            var bar = Part(row, "bar");
            Assert.Equal(Tokens.Color("RowSelectedBrush"), ColorOf(Part(row, "root").Background));
            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), TextOf(row));
            Assert.True(bar.IsVisible);
            Assert.Same(Kind, bar.Background);
            Assert.Equal(1, bar.Opacity);
            Assert.Equal(Tokens.Get<double>("RowLeftBorderWidth"), bar.Bounds.Width);
            Assert.Equal(0, bar.Bounds.X);
            Assert.Equal(row.Bounds.Height, bar.Bounds.Height);
        }

        [AvaloniaFact]
        public void Hover_ASelectedRow_HasTheSelectedHoverSurfaceAndTheFullBar()
        {
            var list = ShowList(Kind, Rows());
            var row = ContainerAt(list, 0);
            Select(list, 0);

            Hover(row);

            Assert.Equal(Tokens.Color("RowSelectedHoverBrush"), ColorOf(Part(row, "root").Background));
            Assert.Equal(1, Part(row, "bar").Opacity);
        }

        [AvaloniaFact]
        public void Select_ARowOfAListWithNoBrush_ShowsTheSurfaceAndNoBar()
        {
            var list = ShowList(null, Rows());
            var row = ContainerAt(list, 0);

            Select(list, 0);

            Assert.Equal(Tokens.Color("RowSelectedBrush"), ColorOf(Part(row, "root").Background));
            Assert.Null(Part(row, "bar").Background);
        }

        [AvaloniaFact]
        public void Select_ARowOfAPlainListBox_ShowsTheBandAndNoBar()
        {
            var list = new ListBox
            {
                ItemsSource = Rows(),
                ItemTemplate = new FuncDataTemplate<Row>((row, _) => new TextBlock { Text = row.Name }),
            };
            TestWindow.Show(list, 300, 300);
            var rest = ContainerAt(list, 1);

            Select(list, 0);

            Assert.Equal(Tokens.Color("RowRestBandBrush"), ColorOf(Part(rest, "root").Background));
            Assert.Equal(Tokens.Color("RowSelectedBrush"), ColorOf(Part(ContainerAt(list, 0), "root").Background));
            Assert.Null(Part(ContainerAt(list, 0), "bar").Background);
        }

        private static ListBox ShowAssetList()
        {
            var list = new ListBox
            {
                ItemsSource = Rows(),
                ItemTemplate = new FuncDataTemplate<Row>((row, _) => new Border { Child = new TextBlockTrimmed { Text = row.Name } }),
            };
            TestWindow.Show(list, 300, 300);
            return list;
        }

        private static Color TextBlockOf(ListBoxItem row) => ColorOf(row.GetVisualDescendants().OfType<TextBlock>().Single().Foreground);

        [AvaloniaFact]
        public void Show_ATextBlockRowAtRest_HasTheRestText()
        {
            var row = ContainerAt(ShowAssetList(), 0);

            Assert.Equal(Tokens.Color("TreeTextRestBrush"), TextBlockOf(row));
        }

        [AvaloniaFact]
        public void Hover_ATextBlockRow_HasTheHoverText()
        {
            var row = ContainerAt(ShowAssetList(), 0);

            Hover(row);

            Assert.Equal(Tokens.Color("ForegroundBrush"), TextBlockOf(row));
        }

        [AvaloniaFact]
        public void Select_ATextBlockRow_HasTheSelectedTextAlsoUnderThePointer()
        {
            var list = ShowAssetList();
            var row = ContainerAt(list, 0);

            Select(list, 0);
            var selected = TextBlockOf(row);
            Hover(row);

            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), selected);
            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), TextBlockOf(row));
        }

        [AvaloniaFact]
        public void Show_ATextBlockOutsideTheList_KeepsTheForeground()
        {
            var text = new TextBlock { Text = "outside" };
            var list = new ListBox { ItemsSource = Rows(), ItemTemplate = new FuncDataTemplate<Row>((row, _) => new TextBlock { Text = row.Name }) };
            TestWindow.Show(new StackPanel { Children = { list, text } }, 300, 300);

            Assert.Equal(Tokens.Color("ForegroundBrush"), ColorOf(text.Foreground));
        }

        [AvaloniaFact]
        public void Show_ARow_KeepsTheHeightAndTheOrderIconNameEye()
        {
            var row = ContainerAt(ShowList(Kind, Rows()), 0);
            var item = row.GetVisualDescendants().OfType<ListItemIcon>().Single();

            var icon = LeftOf(IconOf(row), item);
            var name = LeftOf(item.GetVisualDescendants().OfType<TextBoxEditable>().Single(), item);
            var eye = LeftOf(item.GetVisualDescendants().OfType<ToggleButton>().Single(), item);

            Assert.Equal(Tokens.RowHeight, row.Bounds.Height);
            Assert.True(icon < name && name < eye, $"icon {icon}, name {name}, eye {eye}");
        }

        [AvaloniaFact]
        public void Show_TheIconOfAListWithABrush_HasTheKindColourAtFullOpacity()
        {
            var icon = IconOf(ContainerAt(ShowList(Kind, Rows()), 0));

            Assert.Equal(ColorOf(Kind), ColorOf(icon.Foreground));
            Assert.Equal(1, icon.Opacity);
        }

        [AvaloniaFact]
        public void Show_TheIconOfAListWithNoBrush_KeepsTheIdleGrey()
        {
            var icon = IconOf(ContainerAt(ShowList(null, Rows()), 0));

            Assert.Equal(Tokens.Color("ForegroundBrush"), ColorOf(icon.Foreground));
            Assert.Equal(Tokens.Get<double>("OpacityIconIdle"), icon.Opacity);
        }

        [AvaloniaFact]
        public void Show_AHiddenItem_HasTheMutedNameAndTheMutedIcon()
        {
            var rows = Rows();
            rows[0].IsHidden = true;
            var row = ContainerAt(ShowList(Kind, rows), 0);

            Assert.Equal(Tokens.Color("TextMutedBrush"), TextOf(row));
            Assert.Equal(Tokens.Color("TextMutedBrush"), ColorOf(IconOf(row).Foreground));
        }

        [AvaloniaFact]
        public void Theme_ListBoxItemCMiX_IsBasedOnTheRowTheme()
        {
            Assert.Same(Tokens.Theme("RowItem"), Tokens.Theme("ListBoxItemCMiX").BasedOn);
        }

        [AvaloniaFact]
        public void Show_ARowThatIsNotEnabled_KeepsItsFullOpacity()
        {
            var row = ContainerAt(ShowList(Kind, Rows()), 0);
            row.IsEnabled = false;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, Part(row, "root").Opacity);
        }
    }
}
