using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Popups.Placement
{
    // A tooltip, a popup and a context menu open where the rule of PopupPlacement says. The tests open real popups in a window.
    public class PopupAnchoringTests
    {
        private static readonly Rect WindowBounds = new(0, 0, 300, 200);

        private static (Window Window, Button Button) Show(double top = 20, Control? extra = null, double height = 200)
        {
            var button = new Button
            {
                Content = "Hover", Width = 80, Height = 24,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(40, top, 0, 0),
            };
            var panel = new Panel { Children = { button } };
            if (extra is not null)
                panel.Children.Add(extra);

            return (TestWindow.Show(panel, 300, height), button);
        }

        // The box of the tooltip is the first border of its template. It has the room of the shadow around it.
        private static (Rect Box, Border Border) OpenTip(Window window, Button button)
        {
            ToolTip.SetIsOpen(button, true);
            Dispatcher.UIThread.RunJobs();
            var tip = window.GetVisualDescendants().OfType<ToolTip>().First();
            var border = tip.GetVisualDescendants().OfType<Border>().First(part => part.Name == "PART_Surface");
            var at = border.TranslatePoint(default, window)!.Value;
            return (new Rect(at, border.Bounds.Size), border);
        }

        private static ToolTipAnchoring UseOnTip(Button button, PopupSide side)
        {
            ToolTip.SetTip(button, "A tip");
            var anchoring = ToolTipAnchoring.Use(button);
            anchoring.Side = side;
            anchoring.Bounds = WindowBounds;
            return anchoring;
        }

        [AvaloniaFact]
        public void Use_AControl_GivesItsTooltipTheCustomPlacement()
        {
            var button = new Button();
            var anchoring = ToolTipAnchoring.Use(button);

            Assert.Equal(PlacementMode.Custom, ToolTip.GetPlacement(button));
            Assert.NotNull(ToolTip.GetCustomPopupPlacementCallback(button));
            Assert.NotNull(anchoring);
        }

        [AvaloniaFact]
        public void Open_ABottomTooltip_PutsTheCardAtTheGapBelowTheControlAndCentersIt()
        {
            var (window, button) = Show();
            UseOnTip(button, PopupSide.Bottom);

            var (box, _) = OpenTip(window, button);

            Assert.Equal(20 + 24 + 8, box.Y, 0.51);
            Assert.Equal(80 - box.Width / 2, box.X, 0.51);
        }

        [AvaloniaFact]
        public void Open_ARightTooltip_PutsTheCardAtTheGapAtTheRightOfTheControl()
        {
            var (window, button) = Show();
            UseOnTip(button, PopupSide.Right);

            var (box, _) = OpenTip(window, button);

            Assert.Equal(40 + 80 + 8, box.X, 0.51);
            Assert.Equal(32 - box.Height / 2, box.Y, 0.51);
        }

        [AvaloniaFact]
        public void Open_ALeftTooltip_PutsTheCardAtTheGapAtTheLeftOfTheControl()
        {
            var (window, button) = Show();
            var anchoring = UseOnTip(button, PopupSide.Left);
            anchoring.Bounds = new Rect(-100, 0, 400, 200);

            var (box, _) = OpenTip(window, button);

            Assert.Equal(40 - 8 - box.Width, box.X, 0.51);
            Assert.Equal(32 - box.Height / 2, box.Y, 0.51);
        }

        [AvaloniaFact]
        public void Open_ATopTooltip_PutsTheCardAtTheGapAboveTheControl()
        {
            var (window, button) = Show(top: 120);
            UseOnTip(button, PopupSide.Top);

            var (box, _) = OpenTip(window, button);

            Assert.Equal(120 - 8 - box.Height, box.Y, 0.51);
        }

        [AvaloniaFact]
        public void Open_NoRoomBelow_FlipsTheCardAboveTheControl()
        {
            var (window, button) = Show(top: 150);
            var anchoring = UseOnTip(button, PopupSide.Bottom);

            var (box, _) = OpenTip(window, button);

            Assert.Equal(PopupSide.Top, anchoring.Last!.Value.Side);
            Assert.Equal(150 - 8 - box.Height, box.Y, 0.51);
        }

        [AvaloniaFact]
        public void Open_WithAPointAlong_PutsTheCardAndTheTipOnThePoint()
        {
            var (window, button) = Show();
            var anchoring = UseOnTip(button, PopupSide.Bottom);
            anchoring.Along = 100;
            anchoring.AlignOffset = 28;

            var (box, _) = OpenTip(window, button);

            Assert.Equal(72, box.X, 0.51);
            Assert.Equal(28, anchoring.Last!.Value.TipOffset, 0.01);
        }

        [AvaloniaFact]
        public void Open_ATooltip_RaisesPlacedWithTheResult()
        {
            var (window, button) = Show();
            var anchoring = UseOnTip(button, PopupSide.Bottom);
            PlacementResult? seen = null;
            anchoring.Placed += result => seen = result;

            OpenTip(window, button);

            Assert.NotNull(seen);
            Assert.Equal(anchoring.Last, seen);
        }

        // The headless screen is 1920 by 1280. A window of the full height lets a test put a button near the bottom of the screen.
        private const double ScreenHeight = 1280;

        private static double Stitched => (double)Application.Current!.FindResource("SpacingStitched")!;

        // A card in the room of the shadow, as a popup frame has it.
        private static Border Framed(Control card) => new() { Padding = PopupFrame.ShadowMargin, Child = card };

        private static Rect RectIn(Window window, Control control) =>
            new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);

        private static Popup OpenAt(Window window, Button button, Control card, PopupPlace place, PopupAnchor anchor)
        {
            var popup = new Popup { Child = Framed(card), PlacementTarget = button, IsLightDismissEnabled = false };
            ((Panel)button.Parent!).Children.Add(popup);
            PopupAnchoring.Use(popup, place, anchor);
            popup.Open();
            Dispatcher.UIThread.RunJobs();
            return popup;
        }

        [AvaloniaFact]
        public void Use_APopupAMenuOrAFlyoutAtAPlace_GivesThemTheCustomPlacement()
        {
            var popup = new Popup();
            var menu = new ContextMenu();
            var flyout = new Flyout();
            var anchor = PopupAnchor.Button(new Button());

            PopupAnchoring.Use(popup, PopupPlace.UnderButton, anchor);
            PopupAnchoring.Use(menu, PopupPlace.UnderCursor, anchor);
            PopupAnchoring.Use(flyout, PopupPlace.BesideEntry, anchor);

            Assert.Equal(PlacementMode.Custom, popup.Placement);
            Assert.NotNull(popup.CustomPopupPlacementCallback);
            Assert.Equal(PlacementMode.Custom, menu.Placement);
            Assert.NotNull(menu.CustomPopupPlacementCallback);
            Assert.Equal(PlacementMode.Custom, flyout.Placement);
            Assert.NotNull(flyout.CustomPopupPlacementCallback);
        }

        [AvaloniaFact]
        public void Use_UnderButtonWithRoomBelow_JoinsTheCardUnderTheButtonAndPublishesTheSideBottom()
        {
            var (window, button) = Show();
            var card = new Border { Height = 40 };

            var popup = OpenAt(window, button, card, PopupPlace.UnderButton, PopupAnchor.Button(button));

            Assert.Equal(new Point(40, 20 + 24 + Stitched), RectIn(window, card).TopLeft);
            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetSide(popup));
            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetSide(popup.Child!));
        }

        [AvaloniaFact]
        public void Use_UnderButtonWithNoRoomBelow_OpensAboveAndPublishesTheSideTop()
        {
            var (window, button) = Show(top: ScreenHeight - 60, height: ScreenHeight);
            var card = new Border { Width = 100, Height = 200 };

            var popup = OpenAt(window, button, card, PopupPlace.UnderButton, PopupAnchor.Button(button));

            Assert.Equal(ScreenHeight - 60 - Stitched, RectIn(window, card).Bottom, 0.51);
            Assert.Equal(PopupSide.Top, PopupAnchoring.GetSide(popup));
            Assert.Equal(PopupSide.Top, PopupAnchoring.GetSide(popup.Child!));
        }

        [AvaloniaFact]
        public void Use_UnderButtonAboveAndTheCardShrinks_KeepsTheSideOfTheOpen()
        {
            var (window, button) = Show(top: ScreenHeight - 60, height: ScreenHeight);
            var card = new Border { Width = 100, Height = 200 };
            var popup = OpenAt(window, button, card, PopupPlace.UnderButton, PopupAnchor.Button(button));

            card.Height = 10;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(PopupSide.Top, PopupAnchoring.GetSide(popup));
            Assert.Equal(ScreenHeight - 60 - Stitched, RectIn(window, card).Bottom, 0.51);
        }

        [AvaloniaFact]
        public void Use_UnderButtonACardTallerThanTheRoom_GivesTheChildTheMostHeight()
        {
            var (window, button) = Show(top: 600, height: ScreenHeight);
            var card = new Border { Width = 100, Height = 2000 };

            var popup = OpenAt(window, button, new ScrollViewer { Content = card }, PopupPlace.UnderButton, PopupAnchor.Button(button));

            var shadow = PopupFrame.ShadowMargin;
            var room = ScreenHeight - 8 - (600 + 24 + Stitched);
            Assert.Equal(room + shadow.Top + shadow.Bottom, ((Control)popup.Child!).MaxHeight, 0.51);
            Assert.Equal(room, RectIn(window, (Control)((Border)popup.Child!).Child!).Height, 0.51);
        }

        [AvaloniaFact]
        public void Use_UnderCursorWithAnAnchorEntry_PutsTheMiddleOfTheEntryOnThePoint()
        {
            var (window, button) = Show();
            var entry = new Border { Height = 30 };
            MenuAnchor.SetIsAnchor(entry, true);
            var card = new StackPanel { Width = 100, Children = { new Border { Height = 20 }, entry, new Border { Height = 20 } } };

            OpenAt(window, button, card, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(150, 100), null));

            var middle = RectIn(window, entry).Center;
            Assert.Equal(new Point(150, 100), middle);
        }

        [AvaloniaFact]
        public void Use_UnderCursorAndAnEntryIsAddedAboveTheAnchorEntry_KeepsTheCard()
        {
            var (window, button) = Show();
            var entry = new Border { Height = 30 };
            var card = new StackPanel { Width = 100, Children = { new Border { Height = 20 }, entry } };
            OpenAt(window, button, card, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(150, 100), entry));
            var opened = RectIn(window, card).TopLeft;

            card.Children.Insert(0, new Border { Height = 40 });
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(opened, RectIn(window, card).TopLeft);
            Assert.Equal(100 + 40, RectIn(window, entry).Center.Y, 0.51);
        }

        // The entries are still built in the first layout after the open: the card follows the anchor entry until the open is complete.
        [AvaloniaFact]
        public void Use_UnderCursorAndAnEntryIsAddedAboveTheAnchorEntryInTheFirstLayout_PutsTheAnchorEntryOnThePoint()
        {
            var (window, button) = Show();
            var entry = new Border { Height = 30 };
            var card = new StackPanel { Width = 100, Children = { new Border { Height = 20 }, entry } };
            var popup = new Popup { Child = Framed(card), PlacementTarget = button, IsLightDismissEnabled = false };
            ((Panel)button.Parent!).Children.Add(popup);
            PopupAnchoring.Use(popup, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(150, 100), entry));
            void AddAnEntry(object? sender, System.EventArgs e)
            {
                popup.Child!.LayoutUpdated -= AddAnEntry;
                card.Children.Insert(0, new Border { Height = 40 });
            }
            popup.Child!.LayoutUpdated += AddAnEntry;

            popup.Open();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(100, RectIn(window, entry).Center.Y, 0.51);
        }

        [AvaloniaFact]
        public void Use_UnderCursorWithNoAnchorEntry_PutsTheMiddleOfTheCardOnThePoint()
        {
            var (window, button) = Show();
            var card = new Border { Width = 100, Height = 60 };

            OpenAt(window, button, card, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(150, 100), null));

            Assert.Equal(new Point(150, 100), RectIn(window, card).Center);
        }

        // The card slides up from the bottom edge when it opens. A popup UnderCursor then keeps its position, so it does not move to the pointer.
        [AvaloniaFact]
        public void Use_UnderCursorNearTheBottomAndTheCardShrinks_KeepsItsPosition()
        {
            var (window, button) = Show(top: ScreenHeight - 60, height: ScreenHeight);
            var card = new Border { Width = 100, Height = 200 };
            OpenAt(window, button, card, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(150, ScreenHeight - 40), null));
            var opened = RectIn(window, card).TopLeft;

            card.Height = 10;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(opened, RectIn(window, card).TopLeft);
        }

        [AvaloniaFact]
        public void Use_BesideEntryAndAnEntryIsAddedAboveTheFirstEntry_KeepsTheCard()
        {
            var (window, button) = Show(top: 100);
            var first = new ListBoxItem { Content = "First" };
            var card = new StackPanel { Width = 100, Children = { new Border { Height = 20 }, first } };
            OpenAt(window, button, card, PopupPlace.BesideEntry, PopupAnchor.Entry(button, button));
            var opened = RectIn(window, card).TopLeft;

            card.Children.Insert(0, new Border { Height = 40 });
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(opened, RectIn(window, card).TopLeft);
        }

        [AvaloniaFact]
        public void Use_BesideEntry_PutsTheCardAtTheRightOfTheCardAndTheFirstEntryOnTheEntry()
        {
            var entry = new Border { Height = 24 };
            var holder = new StackPanel
            {
                Width = 120,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(20, 50, 0, 0),
                Children = { new Border { Height = 30 }, entry },
            };
            var (window, button) = Show(extra: holder);
            var first = new ListBoxItem { Content = "First" };
            var card = new StackPanel { Children = { new TextBlock { Text = "Title" }, first } };

            var popup = OpenAt(window, button, card, PopupPlace.BesideEntry, PopupAnchor.Entry(entry, holder));

            Assert.Equal(20 + 120, RectIn(window, card).X, 0.51);
            Assert.Equal(50 + 30, RectIn(window, first).Y, 0.51);
            Assert.Equal(PopupSide.Right, PopupAnchoring.GetSide(popup));
        }

        [AvaloniaFact]
        public void Use_BesideEntryWithATip_PutsTheCardTheDepthOfTheTipAwayAndThePlacedTipOnTheEntry()
        {
            var entry = new Border { Height = 24 };
            var holder = new StackPanel
            {
                Width = 120,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(20, 50, 0, 0),
                Children = { new Border { Height = 30 }, entry },
            };
            var (window, button) = Show(extra: holder);
            var card = new Border { Height = 60 };
            var popup = new Popup { Child = Framed(card), PlacementTarget = button, IsLightDismissEnabled = false };
            ((Panel)button.Parent!).Children.Add(popup);
            PopupTip.SetShows(popup, true);
            var anchoring = PopupAnchoring.Use(popup, PopupPlace.BesideEntry, PopupAnchor.Entry(entry, holder));
            PlacementResult? placed = null;
            anchoring.Placed += result => placed = result;

            popup.Open();
            Dispatcher.UIThread.RunJobs();

            var rect = RectIn(window, card);
            Assert.Equal(20 + 120 + PopupTip.Depth, rect.X, 0.51);
            Assert.Equal(PopupSide.Left, placed!.Value.TipEdge);
            Assert.Equal(50 + 30 + 12 - rect.Y, placed.Value.TipOffset, 0.51);
        }

        // An entry at 50 + 30 in a holder 120 wide at the left of 20, as the entry of a card.
        private static (Border Entry, StackPanel Holder) EntryInAHolder()
        {
            var entry = new Border { Height = 24 };
            var holder = new StackPanel
            {
                Width = 120,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(20, 50, 0, 0),
                Children = { new Border { Height = 30 }, entry },
            };
            return (entry, holder);
        }

        [AvaloniaFact]
        public void Use_BesideEntryWithASearchFieldFirst_PutsTheSearchFieldOnTheEntry()
        {
            var (entry, holder) = EntryInAHolder();
            var (window, button) = Show(extra: holder);
            var search = new TextBox();
            var card = new StackPanel { Children = { new TextBlock { Text = "Title" }, search, new ListBoxItem { Content = "First" } } };

            OpenAt(window, button, card, PopupPlace.BesideEntry, PopupAnchor.Entry(entry, holder));

            Assert.Equal(50 + 30, RectIn(window, search).Y, 0.51);
        }

        [AvaloniaFact]
        public void Use_BesideEntryWithNoEntry_PutsTheTopOfTheCardOnTheEntry()
        {
            var (entry, holder) = EntryInAHolder();
            var (window, button) = Show(extra: holder);
            var card = new Border { Height = 60 };

            OpenAt(window, button, card, PopupPlace.BesideEntry, PopupAnchor.Entry(entry, holder));

            Assert.Equal(new Point(20 + 120, 50 + 30), RectIn(window, card).TopLeft);
        }

        [AvaloniaFact]
        public void Use_UnderButtonWithATip_PutsTheCardTheDepthOfTheTipAwayAndJoinsNothing()
        {
            var (window, button) = Show();
            var card = new Border { Height = 40 };
            var popup = new Popup { Child = Framed(card), PlacementTarget = button, IsLightDismissEnabled = false };
            ((Panel)button.Parent!).Children.Add(popup);
            PopupTip.SetShows(popup, true);
            PopupAnchoring.Use(popup, PopupPlace.UnderButton, PopupAnchor.Button(button));

            popup.Open();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(20 + 24 + PopupTip.Depth, RectIn(window, card).Y, 0.51);
            Assert.Null(PopupAnchoring.GetJoinedSide(popup));
            Assert.Null(PopupAnchoring.GetJoinedSide(button));
        }

        [AvaloniaFact]
        public void Close_APopupAtAPlace_ClearsTheSideAndTheMostHeight()
        {
            var (window, button) = Show(top: ScreenHeight - 60, height: ScreenHeight);
            var popup = OpenAt(window, button, new Border { Width = 100, Height = 200 }, PopupPlace.UnderButton, PopupAnchor.Button(button));

            popup.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.False(popup.IsSet(PopupAnchoring.SideProperty));
            Assert.False(((Control)popup.Child!).IsSet(Layoutable.MaxHeightProperty));
        }

        [AvaloniaFact]
        public void Use_UnderButtonWithRoomBelow_JoinsTheButtonAtTheBottomWithoutTheUpClass()
        {
            var (window, button) = Show();
            var popup = OpenAt(window, button, new Border { Width = 100, Height = 40 }, PopupPlace.UnderButton, PopupAnchor.Button(button));

            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(popup));
            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide((Control)popup.Child!));
            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(button));
            Assert.DoesNotContain(TogglePopup.DropdownUpClass, button.Classes);
        }

        [AvaloniaFact]
        public void Use_UnderButtonWithNoRoomBelow_JoinsTheButtonAtTheTopWithTheUpClass()
        {
            var (window, button) = Show(top: ScreenHeight - 60, height: ScreenHeight);
            var popup = OpenAt(window, button, new Border { Width = 100, Height = 200 }, PopupPlace.UnderButton, PopupAnchor.Button(button));

            Assert.Equal(PopupSide.Top, PopupAnchoring.GetJoinedSide(popup));
            Assert.Equal(PopupSide.Top, PopupAnchoring.GetJoinedSide((Control)popup.Child!));
            Assert.Equal(PopupSide.Top, PopupAnchoring.GetJoinedSide(button));
            Assert.Contains(TogglePopup.DropdownUpClass, button.Classes);
        }

        [AvaloniaFact]
        public void Use_UnderCursor_JoinsNothing()
        {
            var (window, button) = Show(top: ScreenHeight - 60, height: ScreenHeight);
            var popup = OpenAt(window, button, new Border { Width = 100, Height = 200 }, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(150, ScreenHeight - 40), null));

            Assert.Null(PopupAnchoring.GetJoinedSide(popup));
            Assert.Null(PopupAnchoring.GetJoinedSide((Control)popup.Child!));
            Assert.Null(PopupAnchoring.GetJoinedSide(button));
            Assert.DoesNotContain(TogglePopup.DropdownUpClass, button.Classes);
        }

        [AvaloniaTheory]
        [InlineData(PopupPlace.BesideEntry)]
        [InlineData(PopupPlace.CenterOfWindow)]
        public void Use_APlaceApartFromItsButton_JoinsNothing(PopupPlace place)
        {
            var (window, button) = Show(top: ScreenHeight - 60, height: ScreenHeight);
            var popup = OpenAt(window, button, new Border { Width = 100, Height = 200 }, place, PopupAnchor.Button(button));

            Assert.Null(PopupAnchoring.GetJoinedSide(popup));
            Assert.Null(PopupAnchoring.GetJoinedSide((Control)popup.Child!));
            Assert.Null(PopupAnchoring.GetJoinedSide(button));
            Assert.DoesNotContain(TogglePopup.DropdownUpClass, button.Classes);
        }

        [AvaloniaFact]
        public void Close_APopupJoinedAbove_ClearsTheJoinedSideAndTheUpClass()
        {
            var (window, button) = Show(top: ScreenHeight - 60, height: ScreenHeight);
            var popup = OpenAt(window, button, new Border { Width = 100, Height = 200 }, PopupPlace.UnderButton, PopupAnchor.Button(button));

            popup.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.False(popup.IsSet(PopupAnchoring.JoinedSideProperty));
            Assert.False(((Control)popup.Child!).IsSet(PopupAnchoring.JoinedSideProperty));
            Assert.False(button.IsSet(PopupAnchoring.JoinedSideProperty));
            Assert.DoesNotContain(TogglePopup.DropdownUpClass, button.Classes);
        }

        // A frame joined above its button keeps only its top corners. A frame joined below keeps only its bottom corners.
        [AvaloniaTheory]
        [InlineData(PopupSide.Top, ControlPosition.Top)]
        [InlineData(PopupSide.Bottom, ControlPosition.Bottom)]
        public void JoinedSide_OnAFrame_GivesTheSurfaceThePlaceOfTheJoin(PopupSide side, ControlPosition expected)
        {
            var popupFrame = new PopupFrame { Content = new TextBlock { Text = "Entry" } };
            var dropdownFrame = new DropdownFrame { Content = new TextBlock { Text = "Entry" } };
            TestWindow.Show(new StackPanel { Children = { popupFrame, dropdownFrame } });

            PopupAnchoring.SetJoinedSide(popupFrame, side);
            PopupAnchoring.SetJoinedSide(dropdownFrame, side);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(expected, PositionedControl.GetPosition(popupFrame.GetVisualDescendants().OfType<PopupSurface>().First()));
            Assert.Equal(expected, PositionedControl.GetPosition(dropdownFrame.GetVisualDescendants().OfType<PopupSurface>().First()));
        }

        // Without a join, a popup frame keeps its four corners and a dropdown frame keeps the place of its theme.
        [AvaloniaFact]
        public void JoinedSide_NullOnAFrame_KeepsTheLookOfTheFrame()
        {
            var popupFrame = new PopupFrame { Content = new TextBlock { Text = "Entry" } };
            var dropdownFrame = new DropdownFrame { Content = new TextBlock { Text = "Entry" } };
            TestWindow.Show(new StackPanel { Children = { popupFrame, dropdownFrame } });

            Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(popupFrame.GetVisualDescendants().OfType<PopupSurface>().First()));
            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(dropdownFrame.GetVisualDescendants().OfType<PopupSurface>().First()));
        }

        [AvaloniaFact]
        public void Place_SetOnAPopup_OpensItUnderItsPlacementTarget()
        {
            var (window, button) = Show();
            var card = new Border { Height = 40 };
            var popup = new Popup { Child = Framed(card), PlacementTarget = button, IsLightDismissEnabled = false };
            ((Panel)button.Parent!).Children.Add(popup);

            PopupAnchoring.SetPlace(popup, PopupPlace.UnderButton);
            popup.Open();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(PlacementMode.Custom, popup.Placement);
            Assert.Equal(new Point(40, 20 + 24 + Stitched), RectIn(window, card).TopLeft);
        }

        [AvaloniaFact]
        public void Place_Cleared_GivesThePopupItsOwnPlacementBack()
        {
            var popup = new Popup();

            PopupAnchoring.SetPlace(popup, PopupPlace.UnderButton);
            PopupAnchoring.SetPlace(popup, null);

            Assert.Equal(PlacementMode.Bottom, popup.Placement);
            Assert.Null(popup.CustomPopupPlacementCallback);
        }

        // A flyout with three entries. The middle entry is the anchor entry.
        private static (Flyout Flyout, Control Entry) FlyoutWithAnAnchorEntry(Button button)
        {
            var entry = new Border { Height = 30 };
            MenuAnchor.SetIsAnchor(entry, true);
            var flyout = new Flyout { Content = new StackPanel { Width = 100, Children = { new Border { Height = 20 }, entry, new Border { Height = 20 } } } };
            PopupAnchoring.SetPlace(flyout, PopupPlace.UnderCursor);
            button.Flyout = flyout;
            return (flyout, entry);
        }

        [AvaloniaFact]
        public void Place_UnderCursorOnTheFlyoutOfAButton_OpensItWithTheAnchorEntryOnThePress()
        {
            var (window, button) = Show(top: 100, height: 300);
            var (flyout, entry) = FlyoutWithAnAnchorEntry(button);
            var press = new Point(50, 105);

            PointerInput.Press(window, button, Avalonia.Input.MouseButton.Left, press);
            Dispatcher.UIThread.RunJobs();

            Assert.True(flyout.IsOpen);
            Assert.Equal(PlacementMode.Custom, flyout.Placement);
            Assert.Equal(press.Y, RectIn(window, entry).Center.Y, 0.51);
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Place_UnderCursorOnTheFlyoutOfAButtonWithNoPress_OpensItWithTheAnchorEntryOnTheMiddleOfTheButton()
        {
            var (window, button) = Show(top: 100, height: 300);
            var (flyout, entry) = FlyoutWithAnAnchorEntry(button);
            button.Focus();

            flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();

            var middle = PointerInput.CenterOf(window, button);
            Assert.Equal(middle.Y, RectIn(window, entry).Center.Y, 0.51);
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();
        }

        // A toggle in a window with a popup at a place. The popup opens on the press of the toggle. The middle entry of the card is the anchor entry.
        private static (Window Window, ToggleButton Toggle, Popup Popup, Control Entry) ToggleWithAPopup(PopupPlace place)
        {
            var toggle = new ToggleButton
            {
                Content = "Add", Width = 80, Height = 24,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(40, 100, 0, 0),
            };
            var entry = new Border { Height = 30 };
            MenuAnchor.SetIsAnchor(entry, true);
            var card = new StackPanel { Width = 100, Children = { new Border { Height = 20 }, entry, new Border { Height = 20 } } };
            var popup = new Popup { Child = Framed(card) };
            var window = TestWindow.Show(new Panel { Children = { toggle, popup } }, 300, 300);
            TogglePopup.SetToggle(popup, toggle);
            PopupAnchoring.SetPlace(popup, place);
            return (window, toggle, popup, entry);
        }

        private static void Close(Popup popup)
        {
            popup.IsOpen = false;
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Open_APopupUnderCursorByAPressOnItsToggle_PutsTheAnchorEntryOnThePress()
        {
            var (window, toggle, popup, entry) = ToggleWithAPopup(PopupPlace.UnderCursor);
            var press = new Point(50, 105);

            PointerInput.Press(window, toggle, MouseButton.Left, press);
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsOpen);
            Assert.Equal(press.Y, RectIn(window, entry).Center.Y, 0.51);
            PointerInput.Release(window, toggle, MouseButton.Left, press);
            Close(popup);
        }

        [AvaloniaFact]
        public void Open_APopupUnderCursorAfterTheRelease_StillOpensAtThePress()
        {
            var (window, toggle, popup, entry) = ToggleWithAPopup(PopupPlace.UnderCursor);
            var press = new Point(50, 105);

            PointerInput.Press(window, toggle, MouseButton.Left, press);
            PointerInput.Release(window, toggle, MouseButton.Left, press);
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsOpen);
            Assert.Equal(press.Y, RectIn(window, entry).Center.Y, 0.51);
            Close(popup);
        }

        [AvaloniaFact]
        public void Open_APopupUnderCursorByAKey_PutsTheAnchorEntryOnTheMiddleOfTheToggle()
        {
            var (window, toggle, popup, entry) = ToggleWithAPopup(PopupPlace.UnderCursor);
            toggle.Focus();

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsOpen);
            Assert.Equal(PointerInput.CenterOf(window, toggle).Y, RectIn(window, entry).Center.Y, 0.51);
            Close(popup);
        }

        [AvaloniaFact]
        public void Open_APopupUnderButton_StaysUnderTheToggle()
        {
            var (window, toggle, popup, _) = ToggleWithAPopup(PopupPlace.UnderButton);
            var press = new Point(50, 105);

            PointerInput.Press(window, toggle, MouseButton.Left, press);
            Dispatcher.UIThread.RunJobs();

            var card = RectIn(window, popup.Child!).Deflate(PopupFrame.ShadowMargin);
            Assert.True(popup.IsOpen);
            Assert.Equal(new Point(40, 100 + 24 + Stitched), card.TopLeft);
            PointerInput.Release(window, toggle, MouseButton.Left, press);
            Close(popup);
        }

        // A button that opens a popup on its press, with no placement target yet. The middle entry of the card is the anchor entry.
        private static (Window Window, Button Button, Popup Popup, Control Entry) ButtonWithAPopup()
        {
            var button = new Button
            {
                Content = "Add", Width = 80, Height = 24, ClickMode = ClickMode.Press,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(40, 100, 0, 0),
            };
            var entry = new Border { Height = 30 };
            MenuAnchor.SetIsAnchor(entry, true);
            var card = new StackPanel { Width = 100, Children = { new Border { Height = 20 }, entry, new Border { Height = 20 } } };
            var popup = new Popup { Child = Framed(card), IsLightDismissEnabled = false };
            var window = TestWindow.Show(new Panel { Children = { button, popup } }, 300, 300);
            button.Click += (_, _) => popup.Open();
            return (window, button, popup, entry);
        }

        [AvaloniaFact]
        public void Press_AButtonSetAsTargetAfterThePlace_OpensTheMenuAtThePointer()
        {
            var (window, button, popup, entry) = ButtonWithAPopup();
            PopupAnchoring.SetPlace(popup, PopupPlace.UnderCursor);
            popup.PlacementTarget = button;
            var press = new Point(50, 105);

            PointerInput.Press(window, button, MouseButton.Left, press);
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsOpen);
            Assert.Equal(press.Y, RectIn(window, entry).Center.Y, 0.51);
            PointerInput.Release(window, button, MouseButton.Left, press);
            Close(popup);
        }

        [AvaloniaFact]
        public void Release_OneOfTwoPopupsUnderCursorOfOneButton_KeepsThePressPointOfTheOther()
        {
            var (window, button, popup, entry) = ButtonWithAPopup();
            var other = new Popup { Child = Framed(new Border { Height = 40 }), PlacementTarget = button, IsLightDismissEnabled = false };
            ((Panel)button.Parent!).Children.Add(other);
            popup.PlacementTarget = button;
            PopupAnchoring.SetPlace(popup, PopupPlace.UnderCursor);
            PopupAnchoring.SetPlace(other, PopupPlace.UnderCursor);
            var press = new Point(50, 105);

            PopupAnchoring.SetPlace(other, null);
            PointerInput.Press(window, button, MouseButton.Left, press);
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsOpen);
            Assert.Equal(press.Y, RectIn(window, entry).Center.Y, 0.51);
            PointerInput.Release(window, button, MouseButton.Left, press);
            Close(popup);
        }

        // A button 60 wide in a popup frame 160 wide that stands in the window, as an entry in the card of an open popup.
        private static (Window Window, Button Button, Control Card) ShowAButtonInACard()
        {
            var button = new Button { Content = "Entry", Width = 60, Height = 24, HorizontalAlignment = HorizontalAlignment.Left };
            var frame = new PopupFrame
            {
                Width = 160,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(20, 50, 0, 0),
                Content = button,
            };
            var window = TestWindow.Show(new Panel { Children = { frame } }, 600, 300);
            return (window, button, PopupAnchoring.CardAround(button)!);
        }

        // A popup at a place set on the popup, so the anchor comes from its placement target.
        private static Popup OpenAtItsTarget(Window window, Control target, Control card, PopupPlace place)
        {
            var popup = new Popup { Child = Framed(card), PlacementTarget = target, IsLightDismissEnabled = false };
            ((Panel)window.Content!).Children.Add(popup);
            PopupAnchoring.SetPlace(popup, place);
            Open(popup);
            return popup;
        }

        [AvaloniaFact]
        public void Place_BesideEntryOnAPopupWhoseTargetIsInACard_PutsTheCardAtTheRightOfThatCard()
        {
            var (window, button, holder) = ShowAButtonInACard();
            var card = new Border { Height = 40 };

            var popup = OpenAtItsTarget(window, button, card, PopupPlace.BesideEntry);

            Assert.Equal(RectIn(window, holder).Right, RectIn(window, card).X, 0.51);
            Assert.Equal(RectIn(window, button).Y, RectIn(window, card).Y, 0.51);
            Close(popup);
        }

        [AvaloniaFact]
        public void Place_BesideEntryOnAPopupWhoseTargetIsInNoCard_PutsTheCardAtTheRightOfTheTarget()
        {
            var (window, button) = Show();
            var card = new Border { Height = 40 };

            var popup = OpenAtItsTarget(window, button, card, PopupPlace.BesideEntry);

            Assert.Equal(new Point(40 + 80, 20), RectIn(window, card).TopLeft);
            Close(popup);
        }

        // A flyout at BesideEntry opens at its button, also when a card holds the button.
        [AvaloniaFact]
        public void Place_BesideEntryOnTheFlyoutOfAButtonInACard_PutsTheCardAtTheRightOfTheButton()
        {
            var (window, button, holder) = ShowAButtonInACard();
            var flyout = new Flyout { Content = new Border { Width = 100, Height = 40 } };
            PopupAnchoring.SetPlace(flyout, PopupPlace.BesideEntry);

            flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();

            var placed = PopupAnchoring.RuleOf(flyout)!.Last!.Value.Position;
            Assert.True(RectIn(window, holder).Right > RectIn(window, button).Right + 1);
            Assert.Equal(RectIn(window, button).Right, placed.X, 0.51);
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Place_ClearedOnAFlyout_GivesTheFlyoutItsOwnPlacementBack()
        {
            var (_, button) = Show(top: 100, height: 300);
            var (flyout, _) = FlyoutWithAnAnchorEntry(button);
            flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();

            PopupAnchoring.SetPlace(flyout, null);

            Assert.NotEqual(PlacementMode.Custom, flyout.Placement);
            Assert.Null(flyout.CustomPopupPlacementCallback);
            Assert.Null(PopupAnchoring.RuleOf(flyout));
        }

        // The default ComboBox gets its place from a style setter of its theme on its template popup. Near the bottom of the screen its list opens above.
        [AvaloniaFact]
        public void Place_FromAStyleOnTheComboBoxPopupWithNoRoomBelow_OpensTheListAboveTheBox()
        {
            var combo = new ComboBox
            {
                ItemsSource = Enumerable.Range(1, 10).Select(i => "Item " + i).ToArray(),
                Width = 200,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(40, ScreenHeight - 60, 0, 0),
            };
            var window = TestWindow.Show(new Panel { Children = { combo } }, 400, ScreenHeight);

            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            var popup = combo.GetVisualDescendants().OfType<Popup>().First(part => part.Name == "PART_Popup");
            var frame = (Control)popup.Child!;
            var shadow = PopupFrame.ShadowMargin;
            var box = RectIn(window, combo);
            var list = RectIn(window, frame).Deflate(shadow);
            Assert.True(popup.IsOpen);
            Assert.Equal(PlacementMode.Custom, popup.Placement);
            Assert.Equal(PopupSide.Top, PopupAnchoring.GetSide(popup));
            Assert.Equal(PopupSide.Top, PopupAnchoring.GetSide(frame));
            Assert.Equal(box.Top - Stitched, list.Bottom, 0.51);
            Assert.Equal(box.Left, list.Left, 0.51);
            Assert.Equal(box.Width, list.Width, 0.51);
        }

        private static double Token(string key) => (double)Application.Current!.FindResource(key)!;

        // A popup UnderButton under a button of the width, with a card that takes the width the popup gives it.
        private static (Window Window, Button Button, Popup Popup, Border Card) NewUnderButton(double buttonWidth)
        {
            var button = new Button
            {
                Width = buttonWidth, Height = 24,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(40, 20, 0, 0),
            };
            var window = TestWindow.Show(new Panel { Children = { button } }, 600, 300);
            var card = new Border { Height = 40 };
            var popup = new Popup { Child = Framed(card), PlacementTarget = button, IsLightDismissEnabled = false };
            ((Panel)button.Parent!).Children.Add(popup);
            PopupAnchoring.Use(popup, PopupPlace.UnderButton, PopupAnchor.Button(button));
            return (window, button, popup, card);
        }

        private static void Open(Popup popup)
        {
            popup.Open();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Use_UnderButtonUnderANarrowButton_GivesTheCardThePopupMinWidth()
        {
            var (window, _, popup, card) = NewUnderButton(80);

            Open(popup);

            Assert.Equal(Token("PopupMinWidth"), RectIn(window, card).Width, 0.51);
        }

        [AvaloniaFact]
        public void Use_UnderButtonUnderAWideButton_GivesTheCardThePopupMinWidth()
        {
            var (window, _, popup, card) = NewUnderButton(300);

            Open(popup);

            Assert.Equal(Token("PopupMinWidth"), RectIn(window, card).Width, 0.51);
        }

        [AvaloniaFact]
        public void Use_UnderButtonWithMatchesButtonUnderANarrowButton_GivesTheCardTheButtonWidth()
        {
            var (window, _, popup, card) = NewUnderButton(80);
            PopupWidth.SetMatchesButton(popup, true);

            Open(popup);

            Assert.Equal(80, RectIn(window, card).Width, 0.51);
        }

        [AvaloniaFact]
        public void Use_UnderButtonWithALeastWidth_GivesTheCardTheLeastWidth()
        {
            var (window, _, popup, card) = NewUnderButton(80);
            PopupWidth.SetLeastWidth(popup, 260);

            Open(popup);

            Assert.Equal(260, RectIn(window, card).Width, 0.51);
        }

        [AvaloniaFact]
        public void Use_UnderButtonWithALeastWidthAbovePopupMaxWidth_RaisesTheMostWidthToTheLeastWidth()
        {
            var (_, _, popup, _) = NewUnderButton(80);
            var least = Token("PopupMaxWidth") + 100;
            PopupWidth.SetLeastWidth(popup, least);

            Open(popup);

            var shadow = PopupFrame.ShadowMargin;
            Assert.Equal(least, ((Control)popup.Child!).MaxWidth - shadow.Left - shadow.Right, 0.51);
        }

        // A trimmed entry ends at a whole character, so the card can be a little narrower than its most width.
        [AvaloniaFact]
        public void Use_UnderCursorAMenuWithAVeryLongEntry_StaysInPopupMaxWidthAndTrimsTheEntry()
        {
            var entry = new MenuItem { Header = string.Concat(Enumerable.Repeat("redis://user@a.very.long.host.name:6379 ", 10)) };
            var menu = new ContextMenu { ItemsSource = new[] { entry } };
            var owner = new Border { Width = 200, Height = 30, ContextMenu = menu };
            TestWindow.Show(owner, 800, 400);
            PopupAnchoring.Use(menu, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(400, 100), null));

            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();

            var shadow = PopupFrame.ShadowMargin;
            var text = entry.GetVisualDescendants().OfType<AccessText>().Single();
            Assert.Equal(Token("PopupMaxWidth"), menu.MaxWidth - shadow.Left - shadow.Right, 0.51);
            Assert.True(menu.Bounds.Width <= menu.MaxWidth);
            Assert.Contains(text.TextLayout.TextLines, line => line.HasCollapsed);
        }

        private static (Window Window, Border Owner, ContextMenu Menu, PopupAnchoring Anchoring) OpenMenuUnderCursor()
        {
            var menu = new ContextMenu
            {
                ItemsSource = new[] { new MenuItem { Header = "One" }, new MenuItem { Header = "Two" } },
            };
            var owner = new Border { Width = 200, Height = 30, ContextMenu = menu };
            var window = TestWindow.Show(owner, 800, 400);
            var anchoring = PopupAnchoring.Use(menu, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(400, 100), null));
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();
            return (window, owner, menu, anchoring);
        }

        private static void MoveBy(PopupAnchoring anchoring, Vector distance)
        {
            anchoring.MoveBy(distance);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void MoveBy_ADistance_MovesTheCardByThatDistance()
        {
            var (window, _, menu, anchoring) = OpenMenuUnderCursor();
            var before = RectIn(window, menu).TopLeft;
            var placed = anchoring.Last!.Value.Position;

            MoveBy(anchoring, new Vector(30, -20));

            Assert.Equal(placed + new Vector(30, -20), anchoring.Last!.Value.Position);
            Assert.Equal(before + new Vector(30, -20), RectIn(window, menu).TopLeft);
            Assert.True(menu.IsOpen);
        }

        [AvaloniaFact]
        public void MoveBy_PastTheEdgeOfTheScreen_KeepsTheCardInside()
        {
            var (_, owner, _, anchoring) = OpenMenuUnderCursor();
            var area = PopupAnchoring.WorkingAreaOf(owner);

            MoveBy(anchoring, new Vector(-5000, -5000));

            Assert.Equal(area.TopLeft + new Vector(anchoring.Margin, anchoring.Margin), anchoring.Last!.Value.Position);
        }

        [AvaloniaFact]
        public void MoveBy_PastTheEdgeAndBack_MovesBackAtOnce()
        {
            var (_, owner, _, anchoring) = OpenMenuUnderCursor();
            var area = PopupAnchoring.WorkingAreaOf(owner);
            MoveBy(anchoring, new Vector(-5000, 0));

            MoveBy(anchoring, new Vector(10, 0));

            Assert.Equal(area.Left + anchoring.Margin + 10, anchoring.Last!.Value.Position.X, 0.01);
        }

        [AvaloniaFact]
        public void Close_AfterAMove_OpensAtTheAnchorAgain()
        {
            var (_, owner, menu, anchoring) = OpenMenuUnderCursor();
            var placed = anchoring.Last!.Value.Position;
            MoveBy(anchoring, new Vector(30, -20));

            menu.Close();
            Dispatcher.UIThread.RunJobs();
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(placed, anchoring.Last!.Value.Position);
        }

        [AvaloniaFact]
        public void Of_ThePopupOfAnOpenMenu_IsTheRuleOfTheMenu()
        {
            var (_, _, menu, anchoring) = OpenMenuUnderCursor();

            Assert.Same(anchoring, PopupAnchoring.Of((Popup)menu.Parent!));
            Assert.Equal(PopupPlace.UnderCursor, PopupAnchoring.Of((Popup)menu.Parent!)!.PlaceUsed);
        }

        [AvaloniaFact]
        public void Of_ThePopupOfAnOpenFlyout_IsTheRuleOfTheFlyout()
        {
            var (_, button) = Show();
            var card = new Border { Width = 100, Height = 60 };
            var flyout = new Flyout { Content = card };
            var anchoring = PopupAnchoring.Use(flyout, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(150, 100), null));
            var presenter = ShowFlyout(flyout, button, card);

            Assert.Same(anchoring, PopupAnchoring.Of((Popup)presenter.Parent!));
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Close_APopupAtAPlace_ClearsTheWidth()
        {
            var (_, _, popup, _) = NewUnderButton(80);
            Open(popup);

            popup.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.False(((Control)popup.Child!).IsSet(Layoutable.MinWidthProperty));
            Assert.False(((Control)popup.Child!).IsSet(Layoutable.MaxWidthProperty));
        }

        private static FlyoutPresenter ShowFlyout(Flyout flyout, Button button, Control card)
        {
            flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            return card.GetVisualAncestors().OfType<FlyoutPresenter>().First();
        }

        // The first place opens above the button. The second place must not get the side, the join or the height of the first.
        [AvaloniaFact]
        public void Use_TwiceOnOneFlyout_PlacesOnlyByTheSecond()
        {
            var (_, button) = Show(top: ScreenHeight - 60, height: ScreenHeight);
            var card = new Border { Width = 100, Height = 200 };
            var flyout = new Flyout { Content = card };
            var first = PopupAnchoring.Use(flyout, PopupPlace.UnderButton, PopupAnchor.Button(button));
            ShowFlyout(flyout, button, card);
            Assert.Equal(PopupSide.Top, first.Last!.Value.Side);
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();

            var second = PopupAnchoring.Use(flyout, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(150, 300), null));
            var presenter = ShowFlyout(flyout, button, card);

            var shadow = PopupFrame.ShadowMargin;
            Assert.Null(first.Last);
            Assert.NotNull(second.Last);
            Assert.Null(PopupAnchoring.GetJoinedSide(presenter));
            Assert.Null(PopupAnchoring.GetJoinedSide(button));
            Assert.DoesNotContain(TogglePopup.DropdownUpClass, button.Classes);
            Assert.Equal(second.Last!.Value.MaxHeight + shadow.Top + shadow.Bottom, presenter.MaxHeight, 0.51);
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void RectOf_AControlInAWindow_IsItsBoundsInTheWindow()
        {
            var (_, button) = Show();

            Assert.Equal(new Rect(40, 20, 80, 24), PopupAnchoring.RectOf(button));
        }

        [AvaloniaFact]
        public void RectOf_AControlOutsideAWindow_IsEmpty()
        {
            Assert.Equal(default, PopupAnchoring.RectOf(new Button()));
        }

        [AvaloniaFact]
        public void WorkingAreaOf_AControl_HoldsTheControl()
        {
            var (_, button) = Show();

            var area = PopupAnchoring.WorkingAreaOf(button);

            Assert.True(area.Contains(PopupAnchoring.RectOf(button).TopLeft));
            Assert.True(area.Width > 0 && area.Height > 0);
        }

        [AvaloniaFact]
        public void Use_CenterOfWindow_PutsTheMiddleOfTheCardOnTheMiddleOfTheWindow()
        {
            var (window, button) = Show();
            var card = new Border { Width = 100, Height = 60 };

            OpenAt(window, button, card, PopupPlace.CenterOfWindow, PopupAnchor.Button(button));

            Assert.Equal(new Point(150, 100), RectIn(window, card).Center);
        }

        // A card wider than PopupMaxWidth in a wide window. The width of the card is the width of the popup child without the shadow.
        private static double WidthOfAWideCardAt(PopupPlace place, PopupAnchor anchor, Button button, Window window)
        {
            var card = new Border { Width = Token("PopupMaxWidth") + 200, Height = 60 };
            var popup = OpenAt(window, button, card, place, anchor);
            var shadow = PopupFrame.ShadowMargin;
            return ((Control)popup.Child!).Bounds.Width - shadow.Left - shadow.Right;
        }

        private static (Window Window, Button Button) ShowWide()
        {
            var button = new Button { Width = 80, Height = 24, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            return (TestWindow.Show(new Panel { Children = { button } }, 1000, 400), button);
        }

        [AvaloniaFact]
        public void Use_CenterOfWindowACardWiderThanPopupMaxWidth_KeepsItsWidth()
        {
            var (window, button) = ShowWide();

            var width = WidthOfAWideCardAt(PopupPlace.CenterOfWindow, PopupAnchor.Button(button), button, window);

            Assert.Equal(Token("PopupMaxWidth") + 200, width, 0.51);
        }

        [AvaloniaFact]
        public void Use_UnderCursorACardWiderThanPopupMaxWidth_StaysInPopupMaxWidth()
        {
            var (window, button) = ShowWide();

            var width = WidthOfAWideCardAt(PopupPlace.UnderCursor, PopupAnchor.Point(new Point(500, 100), null), button, window);

            Assert.Equal(Token("PopupMaxWidth"), width, 0.51);
        }

        [AvaloniaFact]
        public void Click_OutsideACenterOfWindowPopup_ClosesItAndClicksNothingElse()
        {
            var below = new Button
            {
                Width = 80, Height = 30,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(200, 160, 0, 0),
            };
            var clicks = 0;
            below.Click += (_, _) => clicks++;
            var (window, button) = Show(extra: below);
            var popup = OpenAt(window, button, new Border { Width = 100, Height = 60 }, PopupPlace.CenterOfWindow, PopupAnchor.Button(button));

            PointerInput.Click(window, PointerInput.CenterOf(window, below));

            Assert.False(popup.IsOpen);
            Assert.Equal(0, clicks);
        }

        [AvaloniaFact]
        public void Escape_InACenterOfWindowPopup_ClosesIt()
        {
            var (window, button) = Show();
            var inside = new Button { Width = 100, Height = 60 };
            var popup = OpenAt(window, button, inside, PopupPlace.CenterOfWindow, PopupAnchor.Button(button));

            KeyInput.Press(inside, Key.Escape);

            Assert.False(popup.IsOpen);
        }
    }
}
