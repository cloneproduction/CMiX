using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The look of a row in every list: the fill states, the height, the inset of the content and the corners.
    // The row of the editable list is ListBoxItemBasic. The row of the standard list has the surfaces of a tree row.
    public class EntryLookTests
    {
        // A row of the editable list is transparent, grey with the pointer over, and blue when selected.

        private static ListBoxItem FirstRow(ListBox list)
        {
            list.ItemsSource = new[] { "One", "Two" };
            list.ItemTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = text });
            TestWindow.Show(list, 300, 300);
            return list.GetVisualDescendants().OfType<ListBoxItem>().First();
        }

        private static Color? Background(ListBoxItem row) => (Parts.Find<Border>(row, "Bd").Background as ISolidColorBrush)?.Color;

        private static Color? Band(ListBoxItem row) => (Parts.Find<Border>(row, "root").Background as ISolidColorBrush)?.Color;

        private static void Pointer(ListBoxItem row, bool over)
        {
            PseudoClassInput.Set(row, ":pointerover", over);
            Dispatcher.UIThread.RunJobs();
        }

        private static ListBox EditableList() => new() { Theme = Tokens.Theme("ListBoxEditableList") };

        [AvaloniaFact]
        public void ARow_IsTransparent_UntilThePointerOrTheSelectionTouchesIt()
        {
            var row = FirstRow(EditableList());

            Assert.Equal(Colors.Transparent, Background(row));
        }

        [AvaloniaFact]
        public void Hover_ARow_MakesItGrey()
        {
            var row = FirstRow(EditableList());

            Pointer(row, true);

            Assert.Equal(Tokens.Color("EntryHoverBrush"), Background(row));
        }

        [AvaloniaFact]
        public void Select_ARow_GivesItTheSelectedSurface()
        {
            var row = FirstRow(EditableList());

            row.IsSelected = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Color("SurfaceSelectedBrush"), Background(row));
        }

        [AvaloniaFact]
        public void Hover_ASelectedRow_KeepsTheSelectedSurface()
        {
            var row = FirstRow(EditableList());

            row.IsSelected = true;
            Pointer(row, true);

            Assert.Equal(Tokens.Color("SurfaceSelectedBrush"), Background(row));
        }

        // A row of the standard list has the rest band, the hover surface, the selected surface and the selected hover surface.
        [AvaloniaFact]
        public void Show_ARowOfTheStandardList_HasTheSurfacesOfATreeRow()
        {
            var row = FirstRow(new ListBox());
            Assert.Equal(Tokens.Color("EntryRestBandBrush"), Band(row));

            Pointer(row, true);
            Assert.Equal(Tokens.Color("EntryHoverBrush"), Band(row));

            row.IsSelected = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("EntrySelectedHoverBrush"), Band(row));

            Pointer(row, false);
            Assert.Equal(Tokens.Color("EntrySelectedBrush"), Band(row));
        }

        [AvaloniaFact]
        public void TheStandardRow_IsOneControlHeightHigh_AndTheEditableRowIsAsHighAsItsContent()
        {
            var standard = FirstRow(new ListBox());
            var editable = FirstRow(EditableList());

            Assert.Equal(Tokens.RowHeight, standard.Bounds.Height);
            Assert.True(editable.Bounds.Height < Tokens.RowHeight);
        }

        // Every row starts its content 8 from its left edge and has the round corners of the theme: a list row and a combo row.
        // ContextMenuLookTests tests the menu row.

        private static T Show<T>(T control) where T : Control
        {
            TestWindow.Show(control, 300, 200);
            return control;
        }

        private static CornerRadius Round => Tokens.Get<CornerRadius>("CornerRadiusAll");

        [AvaloniaFact]
        public void Show_ARowOfAList_StartsItsContentAtEight()
        {
            var list = Show(new ListBox { ItemsSource = new[] { "Row" }, Width = 140, Height = 40 });

            var row = list.GetVisualDescendants().OfType<ListBoxItem>().First();
            var presenter = Parts.Find<ContentPresenter>(row, "PART_ContentPresenter");

            Assert.Equal(8, presenter.TranslatePoint(new Point(0, 0), row)!.Value.X);
            Assert.Equal(Round, Parts.Find<Border>(row, "root").CornerRadius);
        }

        [AvaloniaFact]
        public void Show_ARowOfAComboBox_StartsItsContentAtEight()
        {
            var item = Show(new ComboBoxItem { Content = "Item", Width = 140 });

            var presenter = Parts.Find<ContentPresenter>(item, "PART_ContentPresenter");
            var root = Parts.Find<Border>(item, "root");

            Assert.Equal(8, presenter.TranslatePoint(new Point(0, 0), item)!.Value.X);
            Assert.Equal(Round, root.CornerRadius);
        }
    }
}
