// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.ColorMath;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes.Menu
{
    // The main menu with no theme of its own and MenuItemTop: the dropdown is a PopupFrame with MenuItemContext entries on the card,
    // hover and the arrow keys give an entry the hover fill, the shortcut is readable on the fill, the open top item keeps the accent.
    public class MenuLookTests
    {
        // Shows a main menu with one top item and opens it.
        private static MenuItem OpenTop(string header, params object[] entries)
        {
            var top = new MenuItem
            {
                Header = header,
                Theme = Tokens.Theme("MenuItemTop"),
                ItemsSource = entries,
            };
            var menu = new Avalonia.Controls.Menu { ItemsSource = new object[] { top } };
            TestWindow.Show(menu, 500, 400);
            top.Open();
            Dispatcher.UIThread.RunJobs();
            return top;
        }

        private static (MenuItem File, MenuItem Open, MenuItem Save) OpenFile()
        {
            var open = new MenuItem { Header = "Open", InputGesture = new KeyGesture(Key.O, KeyModifiers.Control) };
            var save = new MenuItem { Header = "Save", InputGesture = new KeyGesture(Key.S, KeyModifiers.Control) };
            return (OpenTop("File", open, save), open, save);
        }

        // The menu selects an entry when the pointer enters it.
        private static void Hover(MenuItem entry) => RaisePointer(entry, InputElement.PointerEnteredEvent);

        // The pointer goes off the entry.
        private static void Leave(MenuItem entry) => RaisePointer(entry, InputElement.PointerExitedEvent);

        private static void RaisePointer(MenuItem entry, RoutedEvent routedEvent)
        {
            entry.RaiseEvent(new PointerEventArgs(routedEvent, entry,
                new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), TopLevel.GetTopLevel(entry), default, 0,
                new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other), KeyModifiers.None));
            Dispatcher.UIThread.RunJobs();
        }

        private static Color? FillOf(MenuItem entry) =>
            (Parts.Find<Border>(entry, "root").Background as ISolidColorBrush)?.Color;

        private static TextBlock GestureOf(MenuItem entry) => Parts.Find<TextBlock>(entry, "PART_InputGestureText");

        private static Color ShortcutOf(MenuItem entry) => ((ISolidColorBrush)TextRuns.Single(GestureOf(entry)).Foreground!).Color;

        // The fill of the panel of the dropdown of an item: the one Border of the frame that has an opaque fill.
        private static Color BackgroundOf(MenuItem item)
        {
            var popup = Parts.Find<Popup>(item, "PART_Popup");
            var panel = popup.Child!.GetVisualDescendants().OfType<Border>().First(part => part.Background is ISolidColorBrush fill && fill.Color.A == 255);
            return ((ISolidColorBrush)panel.Background!).Color;
        }

        // The hover band of an entry is white with alpha: the eye sees it over the card of the popup.
        private static Color OverTheCard(Color band) =>
            ColorMix.Over(Color.FromRgb(band.R, band.G, band.B), Tokens.Get<Color>("SurfacePopup"), band.A / 255.0);

        private static Color HoverFill => Tokens.Color("EntryHoverBrush");

        [AvaloniaFact]
        public void Open_AnEntryOfTheMenuBar_ShowsContextMenuEntriesInAPopupFrame()
        {
            var open = new MenuItem { Header = "Open" };

            var file = OpenTop("File", open);

            Assert.IsType<PopupFrame>(Parts.Find<Popup>(file, "PART_Popup").Child);
            Assert.Same(Tokens.Theme("MenuItemContext"), open.Theme);
            Assert.Equal(Tokens.Get<double>("ControlHeightMD"), open.Bounds.Height);
        }

        // The label of an entry has the whole height of the entry: the entry pads only its sides, so no text is cut at the bottom.
        [AvaloniaFact]
        public void Open_AnEntryOfTheMenu_GivesItsLabelTheHeightOfTheEntry()
        {
            var open = new MenuItem { Header = "Open" };

            OpenTop("File", open);
            var root = Parts.Find<Border>(open, "root");

            Assert.Equal(Tokens.Get<Thickness>("PaddingContent"), root.Padding);
            Assert.Equal(open.Bounds.Height, root.Bounds.Height - root.Padding.Top - root.Padding.Bottom);
        }

        // An entry without an icon keeps the empty icon cell, so the labels of all entries line up.
        [AvaloniaFact]
        public void MenuItemContext_EntryWithoutIcon_KeepsTheIconCell()
        {
            var withIcon = new MenuItem { Header = "Open", Icon = new AppIcon { IconKey = "Disclosure", Size = Tokens.Get<double>("IconSize") } };
            var withoutIcon = new MenuItem { Header = "Save" };

            var file = OpenTop("File", withIcon, withoutIcon);
            var panel = Parts.Find<Popup>(file, "PART_Popup").Child!;
            double LeftOf(MenuItem entry) => Parts.Find<ContentPresenter>(entry, "PART_HeaderPresenter").TranslatePoint(default, panel)!.Value.X;

            Assert.Equal(LeftOf(withIcon), LeftOf(withoutIcon));
        }

        // The card of the dropdown lines up with the left edge of its top item and is joined under it.
        [AvaloniaFact]
        public void Open_ATopItem_PutsTheCardUnderTheLeftEdgeOfTheItem()
        {
            var file = new MenuItem
            {
                Header = "File",
                Theme = Tokens.Theme("MenuItemTop"),
                ItemsSource = new object[] { new MenuItem { Header = "Open" } },
            };
            var menu = new Avalonia.Controls.Menu
            {
                ItemsSource = new object[] { file },
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(40, 20, 0, 0),
            };
            var window = TestWindow.Show(menu, 500, 400);
            file.Open();
            Dispatcher.UIThread.RunJobs();

            var frame = (Control)Parts.Find<Popup>(file, "PART_Popup").Child!;
            var item = new Rect(file.TranslatePoint(default, window)!.Value, file.Bounds.Size);
            var card = new Rect(frame.TranslatePoint(default, window)!.Value, frame.Bounds.Size).Deflate(PopupFrame.ShadowMargin);
            Assert.Equal(item.Left, card.Left, 0.51);
            Assert.Equal(item.Bottom + Tokens.Get<double>("SpacingStitched"), card.Top, 0.51);
            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(frame));
        }

        [AvaloniaFact]
        public void MenuItemTop_Measured_HasControlHeightMD()
        {
            var file = OpenTop("File", new MenuItem { Header = "Open" });
            var root = Parts.Find<Border>(file, "root");

            Assert.Equal(Tokens.Get<double>("ControlHeightMD"), file.Bounds.Height);
            Assert.Equal(file.Bounds.Height, root.Bounds.Height);
        }

        [AvaloniaFact]
        public void Open_TheMainMenuDropdownAndItsSubmenu_HaveThePopupCardBackground()
        {
            var nested = new MenuItem { Header = "Recent", ItemsSource = new object[] { new MenuItem { Header = "One" } } };
            var file = OpenTop("File", nested);
            nested.Open();
            Dispatcher.UIThread.RunJobs();

            Assert.IsType<PopupFrame>(Parts.Find<Popup>(file, "PART_Popup").Child);
            Assert.IsType<PopupFrame>(Parts.Find<Popup>(nested, "PART_Popup").Child);
            var card = Tokens.Get<Color>("SurfacePopup");
            Assert.Equal(card, BackgroundOf(file));
            Assert.Equal(card, BackgroundOf(nested));
        }

        [AvaloniaFact]
        public void Hover_AnEntryOfTheDropdown_GivesItTheHoverFill()
        {
            var (_, open, save) = OpenFile();

            Hover(open);

            Assert.True(open.IsSelected);
            Assert.Equal(Tokens.Color("EntryHoverBrush"), FillOf(open));
            Assert.NotEqual(HoverFill, FillOf(save));
        }

        [AvaloniaFact]
        public void Down_InTheDropdown_MovesTheHoverFillToTheNextEntry()
        {
            var (_, open, save) = OpenFile();
            Hover(open);
            Leave(open);

            KeyInput.PressOnFocus(open, Key.Down);

            Assert.True(save.IsSelected);
            Assert.False(open.IsSelected);
            Assert.Equal(Tokens.Color("EntryHoverBrush"), FillOf(save));
            Assert.NotEqual(HoverFill, FillOf(open));
        }

        [AvaloniaFact]
        public void Hover_AnEntryOfTheDropdown_MakesTheShortcutLighterAndReadable()
        {
            var (_, open, save) = OpenFile();

            Hover(open);

            Assert.Equal(Tokens.Get<Color>("TextQuiet"), ShortcutOf(open));
            Assert.True(ColorMix.Contrast(ShortcutOf(open), OverTheCard(FillOf(open)!.Value)) >= 4.5);
            Assert.Equal(Tokens.Get<Color>("TextMuted"), ShortcutOf(save));
            Assert.True(ColorMix.Contrast(ShortcutOf(save), Tokens.Get<Color>("SurfacePopup")) >= 4.5);
        }

        [AvaloniaFact]
        public void Open_TheShortcutOfAMainMenuEntry_HasTheShortcutLook()
        {
            var undo = new MenuItem { Header = "Undo", InputGesture = new KeyGesture(Key.Z, KeyModifiers.Control) };
            var plain = new MenuItem { Header = "Save" };

            OpenTop("Edit", undo, plain);

            Assert.True(GestureOf(undo).IsEffectivelyVisible);
            Assert.Equal("Ctrl+Z", TextRuns.TextOf(GestureOf(undo)));
            Assert.Equal(Tokens.Get<FontFamily>("FontFamilyMono"), TextRuns.Single(GestureOf(undo)).FontFamily);
            Assert.Equal(Tokens.Get<Color>("TextMuted"), ShortcutOf(undo));
            Assert.False(GestureOf(plain).IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void Open_TheShortcutTextOnTheDropdown_ReachesWcagAA()
        {
            var file = OpenTop("File", new MenuItem { Header = "Open" });

            Assert.True(ColorMix.Contrast(Tokens.Get<Color>("TextMuted"), BackgroundOf(file)) >= 4.5);
        }

        [AvaloniaFact]
        public void Open_TheTopItem_KeepsTheOpenSurface()
        {
            var (file, open, _) = OpenFile();
            Hover(open);

            Assert.True(file.IsSubMenuOpen);
            Assert.Equal(Tokens.Get<Color>("SurfaceOpen"), FillOf(file));
        }
    }
}
