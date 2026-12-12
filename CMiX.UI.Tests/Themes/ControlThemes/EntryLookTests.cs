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

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // The look of an entry in every list: the fill states, the height, the inset of the content and the corners.
    // The entry of the editable list is ListBoxItemBasic. The entry of the standard list has the surfaces of a tree entry.
    public class EntryLookTests
    {
        // An entry of the editable list is transparent, grey with the pointer over, and blue when selected.

        private static ListBoxItem FirstEntry(ListBox list)
        {
            list.ItemsSource = new[] { "One", "Two" };
            list.ItemTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = text });
            TestWindow.Show(list, 300, 300);
            return list.GetVisualDescendants().OfType<ListBoxItem>().First();
        }

        private static Color? Background(ListBoxItem entry) => (Parts.Find<Border>(entry, "Bd").Background as ISolidColorBrush)?.Color;

        private static Color? Band(ListBoxItem entry) => (Parts.Find<Border>(entry, "root").Background as ISolidColorBrush)?.Color;

        private static void Pointer(ListBoxItem entry, bool over)
        {
            PseudoClassInput.Set(entry, ":pointerover", over);
            Dispatcher.UIThread.RunJobs();
        }

        private static ListBox EditableList() => new() { Theme = Tokens.Theme("ListBoxEditableList") };

        [AvaloniaFact]
        public void AnEntry_IsTransparent_UntilThePointerOrTheSelectionTouchesIt()
        {
            var entry = FirstEntry(EditableList());

            Assert.Equal(Colors.Transparent, Background(entry));
        }

        [AvaloniaFact]
        public void Hover_AnEntry_MakesItGrey()
        {
            var entry = FirstEntry(EditableList());

            Pointer(entry, true);

            Assert.Equal(Tokens.Color("EntryHoverBrush"), Background(entry));
        }

        [AvaloniaFact]
        public void Select_AnEntry_GivesItTheSelectedSurface()
        {
            var entry = FirstEntry(EditableList());

            entry.IsSelected = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Color("SurfaceSelectedBrush"), Background(entry));
        }

        [AvaloniaFact]
        public void Hover_ASelectedEntry_KeepsTheSelectedSurface()
        {
            var entry = FirstEntry(EditableList());

            entry.IsSelected = true;
            Pointer(entry, true);

            Assert.Equal(Tokens.Color("SurfaceSelectedBrush"), Background(entry));
        }

        // An entry of the standard list has the rest band, the hover surface, the selected surface and the selected hover surface.
        [AvaloniaFact]
        public void Show_AnEntryOfTheStandardList_HasTheSurfacesOfATreeEntry()
        {
            var entry = FirstEntry(new ListBox());
            Assert.Equal(Tokens.Color("EntryRestBandBrush"), Band(entry));

            Pointer(entry, true);
            Assert.Equal(Tokens.Color("EntryHoverBrush"), Band(entry));

            entry.IsSelected = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("EntrySelectedHoverBrush"), Band(entry));

            Pointer(entry, false);
            Assert.Equal(Tokens.Color("EntrySelectedBrush"), Band(entry));
        }

        [AvaloniaFact]
        public void TheStandardEntry_IsOneControlHeightHigh_AndTheEditableEntryIsAsHighAsItsContent()
        {
            var standard = FirstEntry(new ListBox());
            var editable = FirstEntry(EditableList());

            Assert.Equal(Tokens.EntryHeight, standard.Bounds.Height);
            Assert.True(editable.Bounds.Height < Tokens.EntryHeight);
        }

        // Every entry starts its content 8 from its left edge and has the round corners of the theme: a list entry and a combo entry.
        // ContextMenuLookTests tests the menu entry.

        private static T Show<T>(T control) where T : Control
        {
            TestWindow.Show(control, 300, 200);
            return control;
        }

        private static CornerRadius Round => Tokens.Get<CornerRadius>("CornerRadiusAll");

        [AvaloniaFact]
        public void Show_AnEntryOfAList_StartsItsContentAtEight()
        {
            var list = Show(new ListBox { ItemsSource = new[] { "Entry" }, Width = 140, Height = 40 });

            var entry = list.GetVisualDescendants().OfType<ListBoxItem>().First();
            var presenter = Parts.Find<ContentPresenter>(entry, "PART_ContentPresenter");

            Assert.Equal(8, presenter.TranslatePoint(new Point(0, 0), entry)!.Value.X);
            Assert.Equal(Round, Parts.Find<Border>(entry, "root").CornerRadius);
        }

        [AvaloniaFact]
        public void Show_AnEntryOfAComboBox_StartsItsTextAtPaddingContentAndSpacingContent()
        {
            var item = Show(new ComboBoxItem { Content = "Item", Width = 140 });

            var text = item.GetVisualDescendants().OfType<TextBlock>().Single();
            var root = Parts.Find<Border>(item, "root");
            var textStart = text.TranslatePoint(new Point(text.Padding.Left, 0), item)!.Value.X;

            Assert.Equal(Tokens.Get<Thickness>("PaddingText"), text.Padding);
            Assert.Equal(Tokens.Get<Thickness>("PaddingContent").Left + Tokens.Get<double>("SpacingContent"), textStart, 3);
            Assert.Equal(Round, root.CornerRadius);
        }
    }
}
