// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // The picker of a panel: the icon of the choice in the box, the icon and the name in the entries.
    public class ComboBoxIconTests
    {
        private sealed record IconItem(string IconKey, string Name);

        private static readonly IconItem[] Items =
        {
            new("Close", "Close the panel"),
            new("Settings", "Settings of the project"),
        };

        private static double IconSize => Tokens.Get<double>("IconSize");

        private static ComboBox Create()
        {
            return new ComboBox
            {
                Theme = Tokens.Theme("ComboBoxIcon"),
                ItemsSource = Items,
                SelectedIndex = 0,
                SelectionBoxItemTemplate = new FuncDataTemplate<IconItem>((item, _) => new AppIcon { IconKey = item.IconKey, Size = IconSize }),
                ItemTemplate = new FuncDataTemplate<IconItem>((item, _) => new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new AppIcon { IconKey = item.IconKey, Size = IconSize },
                        new TextBlock { Text = item.Name },
                    },
                }),
            };
        }

        private static ComboBox Show()
        {
            var combo = Create();
            combo.VerticalAlignment = VerticalAlignment.Top;
            TestWindow.Show(combo, 400, 300);
            return combo;
        }

        private static AppIcon IconOfTheBox(ComboBox combo) =>
            Parts.Find<ToggleButton>(combo, "toggle").Presenter!.GetVisualDescendants().OfType<AppIcon>().Single();

        [AvaloniaFact]
        public void Show_TheBox_ShowsOnlyTheIconOfTheSelectedItem()
        {
            var combo = Show();

            var icon = IconOfTheBox(combo);
            Assert.Equal(Items[0].IconKey, icon.IconKey);
            Assert.DoesNotContain(combo.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == Items[0].Name);
        }

        [AvaloniaFact]
        public void Show_TheBox_IsControlHeightMDHighAndNotWiderThanItsContent()
        {
            var combo = Show();

            Assert.Equal(Tokens.EntryHeight, combo.Bounds.Height);
            Assert.True(combo.Bounds.Width < 3 * combo.Bounds.Height, $"The box is {combo.Bounds.Width} wide.");
        }

        // The picker keeps the look of the button it replaces: rounded corners closed, the top corners open, the list at the left edge, two pixels down.
        [AvaloniaFact]
        public void Show_TheToggle_HasTheCornerRadiusAllClosedAndTheTopCornersOpen()
        {
            var combo = Show();
            var toggle = Parts.Find<ToggleButton>(combo, "toggle");
            var border = Parts.Find<Border>(toggle, "border");
            var corner = Tokens.Get<CornerRadius>("CornerRadiusAll");

            Assert.Equal(corner, border.CornerRadius);

            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new CornerRadius(corner.TopLeft, corner.TopRight, 0, 0), border.CornerRadius);
        }

        // The card of the open list, on the screen.
        private static Rect OpenCard(ComboBox combo)
        {
            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            var popup = combo.GetVisualDescendants().OfType<Popup>().Single();
            var card = popup.Child!.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Surface");
            return new Rect(card.PointToScreen(default).ToPoint(1), card.Bounds.Size);
        }

        [AvaloniaFact]
        public void Open_TheDropDown_JoinsTheListUnderTheBoxAtItsLeftEdge()
        {
            var combo = Create();
            combo.VerticalAlignment = VerticalAlignment.Top;
            combo.Margin = new Thickness(40, 20, 0, 0);
            TestWindow.Show(combo, 400, 300);

            var card = OpenCard(combo);

            var box = combo.PointToScreen(default);
            Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(combo.GetVisualDescendants().OfType<Popup>().Single()));
            Assert.Equal(box.X, card.X);
            Assert.Equal(box.Y + combo.Bounds.Height + Tokens.Get<double>("SpacingStitched"), card.Y);
        }

        [AvaloniaFact]
        public void Open_TheDropDown_IsFromThePopupMinWidthToThePopupMaxWidth()
        {
            var combo = Show();

            var card = OpenCard(combo);

            var frame = Assert.IsType<DropdownFrame>(combo.GetVisualDescendants().OfType<Popup>().Single().Child);
            Assert.Equal("DropDownBorder", frame.Name);
            Assert.InRange(card.Width, Tokens.Get<double>("PopupMinWidth"), Tokens.Get<double>("PopupMaxWidth"));
        }

        [AvaloniaFact]
        public void Show_TheIcon_HasTheIconCellMarginOnTheLeftAndIsCentredInTheHeight()
        {
            var combo = Show();
            var padding = Tokens.Get<Thickness>("IconCellMargin");

            var icon = IconOfTheBox(combo);
            var position = icon.TranslatePoint(new Point(0, 0), combo)!.Value;

            var top = padding.Top + (Tokens.EntryHeight - padding.Top - padding.Bottom - IconSize) / 2;
            Assert.Equal(padding.Left, position.X);
            Assert.Equal(top, position.Y);
        }
    }
}
