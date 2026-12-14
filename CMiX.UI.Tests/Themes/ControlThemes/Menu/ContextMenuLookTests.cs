// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.ColorMath;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes.Menu
{
    // The look of a menu with no theme of its own: the card, the separator entry,
    // the entries (shortcut, arrow, danger, disabled), the entry of the arrow keys, the submenu and the inset.
    public class ContextMenuLookTests
    {
        private static ContextMenu NewMenu(params object[] items) => new() { ItemsSource = items };

        // Opens a menu with the entries on a small border.
        private static ContextMenu Open(params object[] items)
        {
            var menu = NewMenu(items);
            var owner = new Border { Width = 200, Height = 30, ContextMenu = menu };
            TestWindow.Show(owner, 500, 400);
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();
            return menu;
        }

        // A menu with a separator, entries with and without a shortcut, a submenu and a danger entry.
        private static (ContextMenu Menu, Dictionary<string, MenuItem> Entries) OpenFull()
        {
            var add = new MenuItem { Header = "Add", InputGesture = new KeyGesture(Key.A, KeyModifiers.Shift) };
            add.Classes.Add("opens");
            var danger = new MenuItem { Header = "Delete", InputGesture = new KeyGesture(Key.Delete) };
            danger.Classes.Add("danger");
            var submenu = new MenuItem { Header = "More", Items = { new MenuItem { Header = "One" } } };
            var menu = Open(
                new MenuItem { Header = "-" },
                add,
                new MenuItem { Header = "Duplicate", InputGesture = new KeyGesture(Key.D, KeyModifiers.Control) },
                new MenuItem { Header = "Rename" },
                submenu,
                danger);

            var entries = menu.Items.OfType<MenuItem>().Where(item => item.Header is string header && header != "-")
                .ToDictionary(item => (string)item.Header!);
            return (menu, entries);
        }

        private static IBrush? FillOf(MenuItem entry) => Parts.Find<Border>(entry, "root").Background;

        // The hover band of an entry is white with alpha: the eye sees it over the card of the popup.
        private static Color OverTheCard(Color band) =>
            ColorMix.Over(Color.FromRgb(band.R, band.G, band.B), Tokens.Get<Color>("SurfacePopup"), band.A / 255.0);

        private static bool HasHoverFill(MenuItem entry) =>
            FillOf(entry) is ISolidColorBrush brush && brush.Color == Tokens.Color("EntryHoverBrush");

        private static TextBlock GestureOf(MenuItem entry) => Parts.Find<TextBlock>(entry, "PART_InputGestureText");

        private static Color ShortcutOf(MenuItem entry) => ((ISolidColorBrush)TextRuns.Single(GestureOf(entry)).Foreground!).Color;

        // The card and the separator.

        [AvaloniaFact]
        public void Open_TheResetMenuOfASlider_ShowsItsEntryInAPopupFrame()
        {
            var slider = new SliderCMiX { Width = 200, Height = 30, ResetCommand = new RelayCommand(() => { }) };
            TestWindow.Show(slider, 400, 300);

            slider.ContextMenu!.Open(slider);
            Dispatcher.UIThread.RunJobs();

            var reset = slider.ContextMenu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset"));
            Assert.NotNull(reset.FindAncestorOfType<PopupFrame>());
        }

        [AvaloniaFact]
        public void Open_AMenu_ShowsItsEntriesOnTheCard()
        {
            var (menu, _) = OpenFull();

            var frame = menu.GetVisualDescendants().OfType<PopupFrame>().First();
            var card = frame.GetVisualDescendants().OfType<Border>().First(border => border.CornerRadius != default && border.Background is ISolidColorBrush);

            Assert.Equal(Tokens.Color("SurfacePopupBrush"), ((ISolidColorBrush)card.Background!).Color);
            Assert.Equal(Tokens.Get<Thickness>("OutlineThickness"), card.BorderThickness);
            Assert.Equal(1, card.Opacity);
        }

        [AvaloniaFact]
        public void Open_ADashEntry_ShowsAThinSeparator()
        {
            var menu = Open(new MenuItem { Header = "A" }, new MenuItem { Header = "-" }, new MenuItem { Header = "B" });

            var entry = menu.GetVisualDescendants().OfType<MenuItem>().Single(i => Equals(i.Header, "-"));
            var line = entry.GetVisualDescendants().OfType<Separator>().Single();
            Assert.Equal(0.5, line.Height);
            Assert.True(entry.Bounds.Height < 12, $"The separator entry is {entry.Bounds.Height} px high.");
        }

        // The entries.

        [AvaloniaFact]
        public void Open_AnEntryWithAShortcut_ShowsItInTheMonoFont()
        {
            var (_, entries) = OpenFull();

            var gesture = GestureOf(entries["Duplicate"]);

            Assert.True(gesture.IsEffectivelyVisible);
            Assert.Equal("Ctrl+D", TextRuns.TextOf(gesture));
            Assert.Equal(Tokens.Get<FontFamily>("FontFamilyMono"), TextRuns.Single(gesture).FontFamily);
        }

        [AvaloniaFact]
        public void Open_TheShortcutOfAContextMenuEntry_HasTheShortcutLook()
        {
            var menu = Open(new MenuItem { Header = "Duplicate", InputGesture = new KeyGesture(Key.D, KeyModifiers.Control) });

            var gesture = menu.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "PART_InputGestureText");

            Assert.Equal("Ctrl+D", TextRuns.TextOf(gesture));
            Assert.Equal(Tokens.Get<FontFamily>("FontFamilyMono"), TextRuns.Single(gesture).FontFamily);
            Assert.Equal(Tokens.Get<Color>("TextMuted"), ((ISolidColorBrush)TextRuns.Single(gesture).Foreground!).Color);
        }

        [AvaloniaFact]
        public void Open_AnEntryWithoutAShortcut_ShowsNone()
        {
            var (_, entries) = OpenFull();

            Assert.False(GestureOf(entries["Rename"]).IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void Open_TheShortcuts_LineUpAcrossTheEntries()
        {
            var (menu, entries) = OpenFull();

            double LeftOf(string header) => GestureOf(entries[header]).TranslatePoint(default, menu)!.Value.X;

            Assert.Equal(LeftOf("Add"), LeftOf("Duplicate"), 0.51);
            Assert.Equal(LeftOf("Add"), LeftOf("Delete"), 0.51);
        }

        [AvaloniaFact]
        public void Open_AnEntryWithASubmenu_ShowsTheArrow()
        {
            var (_, entries) = OpenFull();

            Assert.True(Parts.Find<Chevron>(entries["More"], "PART_Arrow").IsEffectivelyVisible);
            Assert.False(Parts.Find<Chevron>(entries["Rename"], "PART_Arrow").IsEffectivelyVisible);
            Assert.Equal(-90, Parts.Find<Chevron>(entries["More"], "PART_Arrow").Angle);
        }

        [AvaloniaFact]
        public void Open_AnEntryOfTheClassOpens_ShowsTheArrowWithoutASubmenu()
        {
            var (_, entries) = OpenFull();

            Assert.True(Parts.Find<Chevron>(entries["Add"], "PART_Arrow").IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void Open_AnEntryWithAnIcon_GivesTheIconTheSizeOfTheMenuIcons()
        {
            var entry = MenuItemIcon.Set(new MenuItem { Header = "Copy" }, "Copy");
            Open(entry);

            var icon = Assert.IsType<AppIcon>(entry.Icon);
            Assert.Equal(Tokens.Get<double>("IconSize"), icon.Size);
            Assert.Equal(Tokens.Get<double>("IconSize"), icon.Bounds.Width, 0.51);
        }

        [AvaloniaFact]
        public void Open_TheMenuOfASlider_GivesTheEntriesTheirIcons()
        {
            var slider = new SliderCMiX { Width = 200, Height = 30, ResetCommand = new RelayCommand(() => { }) };
            var window = TestWindow.Show(slider, 400, 300);
            var reset = slider.ContextMenu!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset"));
            Assert.Null(reset.Icon);

            PointerInput.Click(window, slider, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            var icon = Assert.IsType<AppIcon>(reset.Icon);
            Assert.Equal("Reset", icon.IconKey);
            Assert.Equal(Tokens.Get<double>("IconSize"), icon.Size);
        }

        [AvaloniaFact]
        public void Open_AnEntryOfTheClassDanger_HasTheWarningColor()
        {
            var (_, entries) = OpenFull();

            var header = Parts.Find<ContentPresenter>(entries["Delete"], "PART_HeaderPresenter");

            Assert.Equal(Tokens.Color("StatusDangerBrush"), ((ISolidColorBrush)header.Foreground!).Color);
        }

        [AvaloniaFact]
        public void Open_ADisabledEntryThatIsNotATitle_IsDimmed()
        {
            var menu = Open(new MenuItem { Header = "Off", IsEnabled = false });

            var entry = menu.Items.OfType<MenuItem>().Single();

            Assert.Equal(Tokens.Get<double>("OpacityDisabled"), Parts.Find<Border>(entry, "root").Opacity);
        }

        [AvaloniaFact]
        public void Show_AnEntryOfAMenu_StartsItsIconAtThePaddingOfTheBox()
        {
            var entry = new MenuItem { Header = "Duplicate", Theme = Tokens.Theme("MenuItemContext"), Width = 140 };
            TestWindow.Show(entry, 300, 200);

            var root = Parts.Find<Border>(entry, "root");

            Assert.Equal(Tokens.Get<Thickness>("PaddingContent"), root.Padding);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), root.CornerRadius);
        }

        // The entry of the arrow keys has the hover fill, and its shortcut is lighter and readable on it.

        [AvaloniaFact]
        public void Down_InAnOpenMenu_GivesTheEntryTheHoverFill()
        {
            var first = new MenuItem { Header = "One" };
            var second = new MenuItem { Header = "Two" };
            var menu = Open(first, second);

            KeyInput.PressOnFocus(menu, Key.Down);

            Assert.True(first.IsSelected);
            Assert.True(HasHoverFill(first));
            Assert.False(HasHoverFill(second));
        }

        [AvaloniaFact]
        public void Down_PastADisabledEntry_SkipsItAndKeepsItsDimLook()
        {
            var first = new MenuItem { Header = "One" };
            var off = new MenuItem { Header = "Off", IsEnabled = false };
            var last = new MenuItem { Header = "Two" };
            var menu = Open(first, off, last);

            KeyInput.PressOnFocus(menu, Key.Down, 2);

            Assert.True(last.IsSelected);
            Assert.False(off.IsSelected);
            Assert.False(HasHoverFill(off));
            Assert.Equal(Tokens.Get<double>("OpacityDisabled"), Parts.Find<Border>(off, "root").Opacity);
        }

        [AvaloniaFact]
        public void Down_InAnOpenSubmenu_GivesTheEntryTheHoverFill()
        {
            var inner = new MenuItem { Header = "Inner" };
            var more = new MenuItem { Header = "More", Items = { inner, new MenuItem { Header = "Other" } } };
            var menu = Open(more);

            KeyInput.PressOnFocus(menu, Key.Down);
            KeyInput.PressOnFocus(menu, Key.Right);

            Assert.True(more.IsSubMenuOpen);
            Assert.True(inner.IsSelected);
            Assert.True(HasHoverFill(inner));
        }

        [AvaloniaFact]
        public void Down_InAContextMenu_MakesTheShortcutLighterAndReadable()
        {
            var first = new MenuItem { Header = "Duplicate", InputGesture = new KeyGesture(Key.D, KeyModifiers.Control) };
            var second = new MenuItem { Header = "Rename", InputGesture = new KeyGesture(Key.R, KeyModifiers.Control) };
            var menu = Open(first, second);

            KeyInput.PressOnFocus(menu, Key.Down);

            Assert.True(first.IsSelected);
            Assert.Equal(Tokens.Get<Color>("TextQuiet"), ShortcutOf(first));
            Assert.True(ColorMix.Contrast(ShortcutOf(first), OverTheCard(((ISolidColorBrush)FillOf(first)!).Color)) >= 4.5);
            Assert.Equal(Tokens.Get<Color>("TextMuted"), ShortcutOf(second));
            Assert.True(ColorMix.Contrast(ShortcutOf(second), Tokens.Get<Color>("SurfacePopup")) >= 4.5);
        }

        // The submenu: its panel is a PopupFrame and its entries have the theme of the entries of the menu.

        [AvaloniaFact]
        public void Open_TheSubmenuPanel_IsAPopupFrame()
        {
            var submenu = OpenSubmenu(new MenuItem { Header = "One" });

            var popup = submenu.GetVisualDescendants().OfType<Popup>().First(p => p.Name == "PART_Popup");

            Assert.IsType<PopupFrame>(popup.Child);
        }

        [AvaloniaFact]
        public void Open_TheEntriesOfTheSubmenu_HaveTheThemeOfTheMenuEntries()
        {
            var entry = new MenuItem { Header = "One" };

            var submenu = OpenSubmenu(entry);

            Assert.Same(Tokens.Theme("MenuItemContext"), submenu.Theme);
            Assert.Same(Tokens.Theme("MenuItemContext"), entry.Theme);
        }

        // Avalonia gives the theme of an entry to the TemplatedControls of its template. The size of the entry stays on the entry.
        [AvaloniaFact]
        public void Open_ASubmenu_KeepsTheSizeOfTheEntryOffItsParts()
        {
            var height = Tokens.Get<double>("ControlHeightMD");
            var padding = Tokens.Get<Thickness>("PaddingControl");
            var submenu = OpenSubmenu(new MenuItem { Header = "One" });
            submenu.Items.Add(new MenuItem { Header = "Two" });
            submenu.Items.Add(new MenuItem { Header = "Three" });
            Dispatcher.UIThread.RunJobs();

            var frame = (PopupFrame)submenu.GetVisualDescendants().OfType<Popup>().First(p => p.Name == "PART_Popup").Child!;
            var scroll = frame.GetVisualDescendants().OfType<ScrollViewer>().First();
            var arrow = Parts.Find<Chevron>(submenu, "PART_Arrow");

            Assert.Equal(height, submenu.Height);
            Assert.All(new TemplatedControl[] { frame, scroll, arrow }, part =>
            {
                Assert.NotEqual(height, part.Height);
                Assert.NotEqual(padding, part.Padding);
            });
            Assert.True(frame.Bounds.Height > 3 * height);
        }

        private static MenuItem OpenSubmenu(MenuItem entry)
        {
            var submenu = new MenuItem { Header = "Add" };
            submenu.Items.Add(entry);
            Open(submenu);
            submenu.IsSubMenuOpen = true;
            Dispatcher.UIThread.RunJobs();
            return submenu;
        }
    }
}
