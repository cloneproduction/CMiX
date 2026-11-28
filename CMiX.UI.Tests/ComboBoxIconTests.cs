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
using CMiX.UI.Controls;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The picker of a panel: the icon of the choice in the box, the icon and the name in the rows.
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
            Parts.Find<ContentControl>(combo, "contentPresenter").GetVisualDescendants().OfType<AppIcon>().Single();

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

            Assert.Equal(Tokens.RowHeight, combo.Bounds.Height);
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

        [AvaloniaFact]
        public void Open_TheDropDown_OpensAtTheLeftEdgeAtTheOffsetOfAnAttachedDropdown()
        {
            var combo = Show();

            var popup = combo.GetVisualDescendants().OfType<Popup>().Single();

            Assert.Equal(PlacementMode.BottomEdgeAlignedLeft, popup.Placement);
            Assert.Equal((double)Application.Current!.FindResource("SpacingStitched")!, popup.VerticalOffset);
        }

        [AvaloniaFact]
        public void Open_TheDropDown_IsAsWideAsItsWidestRow()
        {
            var combo = Show();

            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            var popup = combo.GetVisualDescendants().OfType<Popup>().Single();
            var frame = Assert.IsType<DropdownFrame>(popup.Child);
            Assert.Equal("DropDownBorder", frame.Name);
            Assert.True(frame.Bounds.Width > combo.Bounds.Width, $"The list is {frame.Bounds.Width} wide, the box {combo.Bounds.Width}.");
        }

        [AvaloniaFact]
        public void Show_TheIcon_HasTheIconCellMarginOnTheLeftAndIsCentredInTheHeight()
        {
            var combo = Show();
            var padding = Tokens.Get<Thickness>("IconCellMargin");

            var icon = IconOfTheBox(combo);
            var position = icon.TranslatePoint(new Point(0, 0), combo)!.Value;

            var top = padding.Top + (Tokens.RowHeight - padding.Top - padding.Bottom - IconSize) / 2;
            Assert.Equal(padding.Left, position.X);
            Assert.Equal(top, position.Y);
        }
    }
}
