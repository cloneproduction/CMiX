// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Converters;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // ListBoxInline shows its items as joined buttons in one row, each with the number of its item.
    public class ListBoxInlineTests
    {
        private static ListBox Show(ObservableCollection<string> items)
        {
            var list = new ListBox { Theme = Tokens.Theme("ListBoxInline"), ItemsSource = items, Width = 300 };
            list.ItemTemplate = new FuncDataTemplate<string>((_, _) =>
            {
                var text = new TextBlock();
                text.Bind(TextBlock.TextProperty, new Binding("(RowNumber.Value)")
                {
                    RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ListBoxItem) },
                    TypeResolver = (_, _) => typeof(RowNumber),
                });
                return text;
            });
            TestWindow.Show(list, 400, 100);
            return list;
        }

        private static ListBoxItem[] Items(ListBox list) => list.GetVisualDescendants().OfType<ListBoxItem>().ToArray();

        private static CornerRadius CornersOfPlace(ControlPosition position) =>
            ControlPositionRules.CornersOf(position, false, ControlPosition.All, Tokens.Get<CornerRadius>("CornerRadiusAll").TopLeft, CornerSide.All);

        private static Border BorderOf(ListBoxItem item) => item.GetVisualDescendants().OfType<Border>().First(b => b.Name == "Bd");

        private static string NumberOf(ListBoxItem item) => item.GetVisualDescendants().OfType<TextBlock>().Single().Text!;

        [AvaloniaFact]
        public void Items_ThreeItems_ShowTheNumbersOneToThreeInOneRow()
        {
            var list = Show(new ObservableCollection<string> { "A", "B", "C" });
            var items = Items(list);

            Assert.Equal(new[] { "1", "2", "3" }, items.Select(NumberOf));
            Assert.All(items, item => Assert.Equal(items[0].Bounds.Top, item.Bounds.Top));
            Assert.All(items, item => Assert.Equal(Tokens.RowHeight, item.Bounds.Height));
        }

        [AvaloniaFact]
        public void Items_ThreeItems_HaveTheCornersLeftNoneRight()
        {
            var items = Items(Show(new ObservableCollection<string> { "A", "B", "C" }));

            Assert.Equal(CornersOfPlace(ControlPosition.Left), BorderOf(items[0]).CornerRadius);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusNone"), BorderOf(items[1]).CornerRadius);
            Assert.Equal(CornersOfPlace(ControlPosition.Right), BorderOf(items[2]).CornerRadius);
        }

        [AvaloniaTheory]
        [InlineData(-1)]
        [InlineData(1)]
        public void Items_ThreeItems_OverlapOneWidgetOutline(int selectedIndex)
        {
            var list = Show(new ObservableCollection<string> { "A", "B", "C" });
            list.SelectedIndex = selectedIndex;
            Dispatcher.UIThread.RunJobs();
            var items = Items(list);
            var line = Tokens.Get<Thickness>("OutlineThickness").Top;

            Assert.Equal(new Thickness(line), BorderOf(items[0]).BorderThickness);
            Assert.Equal(new Thickness(line), BorderOf(items[1]).BorderThickness);
            Assert.Equal(new Thickness(line), BorderOf(items[2]).BorderThickness);
            Assert.All(items, item => Assert.Equal(Tokens.Color("OutlineWidgetBrush"), ((ISolidColorBrush)BorderOf(item).BorderBrush!).Color));
            Assert.Equal(items[0].Bounds.Right - line, items[1].Bounds.Left);
        }

        [AvaloniaFact]
        public void Items_OneItem_HasAllCornersRounded()
        {
            var items = Items(Show(new ObservableCollection<string> { "A" }));

            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), BorderOf(items[0]).CornerRadius);
        }

        [AvaloniaFact]
        public void Items_AnItemAddedAfterShow_TakesTheRightCorners()
        {
            var source = new ObservableCollection<string> { "A", "B" };
            var list = Show(source);

            source.Add("C");
            Dispatcher.UIThread.RunJobs();
            var items = Items(list);

            Assert.Equal(CornersOfPlace(ControlPosition.Left), BorderOf(items[0]).CornerRadius);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusNone"), BorderOf(items[1]).CornerRadius);
            Assert.Equal(CornersOfPlace(ControlPosition.Right), BorderOf(items[2]).CornerRadius);
        }

        [AvaloniaFact]
        public void Items_AnItemRemoved_RenumbersTheOthers()
        {
            var source = new ObservableCollection<string> { "A", "B", "C" };
            var list = Show(source);

            source.RemoveAt(0);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { "1", "2" }, Items(list).Select(NumberOf));
        }

        [AvaloniaFact]
        public void SelectedItem_Set_HasTheFillOfACheckedRadioButton()
        {
            var list = Show(new ObservableCollection<string> { "A", "B", "C" });

            list.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();

            var background = (Avalonia.Media.ISolidColorBrush)BorderOf(Items(list)[1]).Background!;
            Assert.Equal(Tokens.Color("SurfaceOnBrush"), background.Color);
        }

        private static Avalonia.Media.Color FillOf(Border border) => ((Avalonia.Media.ISolidColorBrush)border.Background!).Color;

        [AvaloniaTheory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void Item_InEachState_HasTheFillOfARadioButtonInThatState(bool selected, bool pointerOver)
        {
            var list = Show(new ObservableCollection<string> { "A", "B" });
            var radio = new RadioButton { Content = "A", Width = 100, IsChecked = selected };
            TestWindow.Show(radio, 300, 100);

            if (selected)
                list.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            var item = Items(list)[0];
            if (pointerOver)
            {
                PseudoClassInput.Force(item, ":pointerover");
                PseudoClassInput.Force(radio, ":pointerover");
            }

            Assert.Equal(FillOf(Parts.Find<Border>(radio, "radioButtonBorder")), FillOf(BorderOf(item)));
        }
    }
}
