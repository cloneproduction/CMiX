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
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Entries;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // The entry of ListBoxCMiX and of a plain ListBox has the surfaces of a tree entry.
    public class ListBoxItemCMiXTests
    {
        private sealed class Entry
        {
            public Entry(string name) { Name = name; }
            public string Name { get; }
            public bool IsHidden { get; set; }
        }

        private static readonly IBrush Kind = new SolidColorBrush(Color.FromRgb(0x73, 0xBB, 0x43));

        private static ObservableCollection<Entry> Entries() => new() { new("one"), new("two") };

        private static FuncDataTemplate<Entry> EntryTemplate() =>
            new((entry, _) => new EntryIcon { Icon = "Folder", Title = entry.Name, IsChecked = entry.IsHidden });

        private static ListBoxCMiX ShowList(IBrush? brush, ObservableCollection<Entry> entries)
        {
            var list = new ListBoxCMiX { ItemsSource = entries, ItemIconBrush = brush, ItemTemplate = EntryTemplate() };
            TestWindow.Show(list, 300, 300);
            return list;
        }

        private static ListBoxItem ContainerAt(ListBox list, int index) => Assert.IsType<ListBoxItem>(list.ContainerFromIndex(index));

        private static Border Part(ListBoxItem entry, string name) =>
            entry.GetVisualDescendants().OfType<Border>().First(border => border.Name == name);

        private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

        private static Color TextOf(ListBoxItem entry) => ColorOf(entry.GetVisualDescendants().OfType<TextBoxEditable>().Single().Foreground);

        private static AppIcon IconOf(ListBoxItem entry) => Assert.IsType<AppIcon>(entry.GetVisualDescendants().OfType<EntryContent>().Single().KindIcon);

        private static double LeftOf(Visual part, Visual item) => part.TranslatePoint(new Point(0, 0), item)!.Value.X;

        private static void Hover(ListBoxItem entry)
        {
            PseudoClassInput.Set(entry, ":pointerover");
            Dispatcher.UIThread.RunJobs();
        }

        private static void Select(ListBox list, int index)
        {
            list.SelectedIndex = index;
            Dispatcher.UIThread.RunJobs();
        }

        private static Color SoloLetterOf(ListBoxItem entry)
        {
            var solo = Support.Parts.Find<ToggleButton>(entry, "soloToggle");
            return ColorOf(Support.Parts.Find<TextBlock>(solo, "glyph").Foreground);
        }

        [AvaloniaFact]
        public void Solo_OnASelectedEntryUnderThePointer_KeepsTheDarkLetterOfTheSoloToggle()
        {
            var list = ShowList(Kind, Entries());
            var entry = ContainerAt(list, 0);
            entry.GetVisualDescendants().OfType<EntryIcon>().Single().IsSolo = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("SurfaceWindowBrush"), SoloLetterOf(entry));

            Hover(entry);
            Assert.Equal(Tokens.Color("SurfaceWindowBrush"), SoloLetterOf(entry));

            Select(list, 0);
            Assert.Equal(Tokens.Color("SurfaceWindowBrush"), SoloLetterOf(entry));
        }

        [AvaloniaFact]
        public void Show_AnEntryAtRest_HasTheRestBandAndTheRestText()
        {
            var entry = ContainerAt(ShowList(Kind, Entries()), 0);

            Assert.Equal(Tokens.Color("EntryRestBandBrush"), ColorOf(Part(entry, "root").Background));
            Assert.Equal(Tokens.Color("TextQuietBrush"), TextOf(entry));
        }

        [AvaloniaFact]
        public void Hover_AnEntry_HasTheHoverSurface()
        {
            var entry = ContainerAt(ShowList(Kind, Entries()), 0);

            Hover(entry);

            Assert.Equal(Tokens.Color("EntryHoverBrush"), ColorOf(Part(entry, "root").Background));
            Assert.Equal(Tokens.Color("ForegroundBrush"), TextOf(entry));
        }

        [AvaloniaFact]
        public void Select_AnEntry_HasTheSelectedSurfaceAndNoKindBar()
        {
            var list = ShowList(Kind, Entries());
            var entry = ContainerAt(list, 0);

            Select(list, 0);

            Assert.Equal(Tokens.Color("EntrySelectedBrush"), ColorOf(Part(entry, "root").Background));
            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), TextOf(entry));
            Assert.DoesNotContain(entry.GetVisualDescendants().OfType<Border>(), border => border.Name == "bar");
        }

        [AvaloniaFact]
        public void Hover_ASelectedEntry_HasTheSelectedHoverSurface()
        {
            var list = ShowList(Kind, Entries());
            var entry = ContainerAt(list, 0);
            Select(list, 0);

            Hover(entry);

            Assert.Equal(Tokens.Color("EntrySelectedHoverBrush"), ColorOf(Part(entry, "root").Background));
        }

        [AvaloniaFact]
        public void Select_AnEntryOfAListWithNoBrush_ShowsTheSelectedSurface()
        {
            var list = ShowList(null, Entries());
            var entry = ContainerAt(list, 0);

            Select(list, 0);

            Assert.Equal(Tokens.Color("EntrySelectedBrush"), ColorOf(Part(entry, "root").Background));
        }

        [AvaloniaFact]
        public void Select_AnEntryOfAPlainListBox_ShowsTheBand()
        {
            var list = new ListBox
            {
                ItemsSource = Entries(),
                ItemTemplate = new FuncDataTemplate<Entry>((entry, _) => new TextBlock { Text = entry.Name }),
            };
            TestWindow.Show(list, 300, 300);
            var rest = ContainerAt(list, 1);

            Select(list, 0);

            Assert.Equal(Tokens.Color("EntryRestBandBrush"), ColorOf(Part(rest, "root").Background));
            Assert.Equal(Tokens.Color("EntrySelectedBrush"), ColorOf(Part(ContainerAt(list, 0), "root").Background));
        }

        private static ListBox ShowAssetList()
        {
            var list = new ListBox
            {
                ItemsSource = Entries(),
                ItemTemplate = new FuncDataTemplate<Entry>((entry, _) => new Border { Child = new TextBlockTrimmed { Text = entry.Name } }),
            };
            TestWindow.Show(list, 300, 300);
            return list;
        }

        private static Color TextBlockOf(ListBoxItem entry) => ColorOf(entry.GetVisualDescendants().OfType<TextBlock>().Single().Foreground);

        [AvaloniaFact]
        public void Show_ATextBlockEntryAtRest_HasTheRestText()
        {
            var entry = ContainerAt(ShowAssetList(), 0);

            Assert.Equal(Tokens.Color("TextQuietBrush"), TextBlockOf(entry));
        }

        [AvaloniaFact]
        public void Hover_ATextBlockEntry_HasTheHoverText()
        {
            var entry = ContainerAt(ShowAssetList(), 0);

            Hover(entry);

            Assert.Equal(Tokens.Color("ForegroundBrush"), TextBlockOf(entry));
        }

        [AvaloniaFact]
        public void Select_ATextBlockEntry_HasTheSelectedTextAlsoUnderThePointer()
        {
            var list = ShowAssetList();
            var entry = ContainerAt(list, 0);

            Select(list, 0);
            var selected = TextBlockOf(entry);
            Hover(entry);

            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), selected);
            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), TextBlockOf(entry));
        }

        private static ListBox ShowIconList()
        {
            var list = new ListBox
            {
                ItemsSource = Entries(),
                ItemTemplate = new FuncDataTemplate<Entry>((entry, _) => new AppIcon { IconKey = "Folder" }),
            };
            TestWindow.Show(list, 300, 300);
            return list;
        }

        private static Color PlainIconOf(ListBoxItem entry) => ColorOf(entry.GetVisualDescendants().OfType<AppIcon>().Single().Foreground);

        [AvaloniaFact]
        public void Show_AnIconEntry_HasTheTextColoursOfTheEntry()
        {
            var list = ShowIconList();
            var entry = ContainerAt(list, 0);

            var rest = PlainIconOf(entry);
            Hover(entry);
            var hover = PlainIconOf(entry);
            Select(list, 0);

            Assert.Equal(Tokens.Color("TextQuietBrush"), rest);
            Assert.Equal(Tokens.Color("ForegroundBrush"), hover);
            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), PlainIconOf(entry));
        }

        [AvaloniaFact]
        public void Show_ATextBlockOutsideTheList_KeepsTheForeground()
        {
            var text = new TextBlock { Text = "outside" };
            var list = new ListBox { ItemsSource = Entries(), ItemTemplate = new FuncDataTemplate<Entry>((entry, _) => new TextBlock { Text = entry.Name }) };
            TestWindow.Show(new StackPanel { Children = { list, text } }, 300, 300);

            Assert.Equal(Tokens.Color("ForegroundBrush"), ColorOf(text.Foreground));
        }

        [AvaloniaFact]
        public void Show_AnEntry_KeepsTheHeightAndTheOrderIconNameSoloEye()
        {
            var entry = ContainerAt(ShowList(Kind, Entries()), 0);
            var item = entry.GetVisualDescendants().OfType<EntryIcon>().Single();

            var icon = LeftOf(IconOf(entry), item);
            var name = LeftOf(item.GetVisualDescendants().OfType<TextBoxEditable>().Single(), item);
            var solo = LeftOf(Support.Parts.Find<ToggleButton>(item, "soloToggle"), item);
            var eye = LeftOf(Support.Parts.Find<ToggleButton>(item, "visibilityToggle"), item);

            Assert.Equal(Tokens.EntryHeight, entry.Bounds.Height);
            Assert.True(icon < name && name < solo && solo < eye, $"icon {icon}, name {name}, solo {solo}, eye {eye}");
        }

        [AvaloniaFact]
        public void Show_TheIconOfAListWithABrush_HasTheKindColourAtFullOpacity()
        {
            var icon = IconOf(ContainerAt(ShowList(Kind, Entries()), 0));

            Assert.Equal(ColorOf(Kind), ColorOf(icon.Foreground));
            Assert.Equal(1, icon.Opacity);
        }

        [AvaloniaFact]
        public void Show_TheIconOfAListWithNoBrush_HasTheTextColourOfTheEntryAndIsBright()
        {
            var icon = IconOf(ContainerAt(ShowList(null, Entries()), 0));

            Assert.Equal(Tokens.Color("TextQuietBrush"), ColorOf(icon.Foreground));
            Assert.Equal(1, icon.Opacity);
        }

        [AvaloniaFact]
        public void Show_AHiddenItem_HasTheMutedNameAndTheMutedIcon()
        {
            var entries = Entries();
            entries[0].IsHidden = true;
            var entry = ContainerAt(ShowList(Kind, entries), 0);

            Assert.Equal(Tokens.Color("TextMutedBrush"), TextOf(entry));
            Assert.Equal(Tokens.Color("IconMutedBrush"), ColorOf(IconOf(entry).Foreground));
        }

        [AvaloniaFact]
        public void Theme_OfTheTypeListBoxItem_IsBasedOnTheEntryTheme()
        {
            Assert.Same(Tokens.Theme("Entry"), Tokens.Theme(typeof(ListBoxItem)).BasedOn);
        }

        [AvaloniaFact]
        public void Show_AnEntryThatIsNotEnabled_KeepsItsFullOpacity()
        {
            var entry = ContainerAt(ShowList(Kind, Entries()), 0);
            entry.IsEnabled = false;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, Part(entry, "root").Opacity);
        }
    }
}
