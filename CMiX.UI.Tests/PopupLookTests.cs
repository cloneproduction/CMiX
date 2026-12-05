// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Popups;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // Every popup has one outline of OutlineThickness and no shadow: a menu, a flyout, a drop down and a card read OutlinePopupBrush,
    // the card of a tooltip reads OutlineTooltipBrush.
    public class PopupLookTests
    {
        private static Thickness Outline => Tokens.Get<Thickness>("OutlineThickness");

        private static Border Surface(Control control)
        {
            TestWindow.Show(control, 300, 200);
            Dispatcher.UIThread.RunJobs();
            return Parts.Find<Border>(control, "PART_Surface");
        }

        private static Color BorderColor(Border border) => ((ISolidColorBrush)border.BorderBrush!).Color;

        private static bool HasNoShadow(Visual root) =>
            root.GetVisualDescendants().OfType<Border>().All(border => border.Effect == null);

        private static int OutlinedBorders(Visual root) =>
            root.GetVisualDescendants().OfType<Border>().Count(border => border.BorderThickness != default && border.BorderBrush != null);

        [AvaloniaFact]
        public void Show_APopupSurface_HasThePopupOutlineAndNoShadow()
        {
            var surface = new PopupSurface { Content = new TextBlock { Text = "Item" } };
            var border = Surface(surface);

            Assert.Equal(Outline, border.BorderThickness);
            Assert.Equal(Tokens.Color("OutlinePopupBrush"), BorderColor(border));
            Assert.True(HasNoShadow(surface));
        }

        [AvaloniaFact]
        public void Show_AToolTip_HasTheTooltipOutline()
        {
            var tip = new ToolTip { Content = "Tip" };
            var border = Surface(tip);

            Assert.Equal(Outline, border.BorderThickness);
            Assert.Equal(Tokens.Color("OutlineTooltipBrush"), BorderColor(border));
            Assert.True(HasNoShadow(tip));
        }

        [AvaloniaFact]
        public void Show_ADropdownAndACard_DrawOneLineEach()
        {
            var dropdown = new DropdownFrame { Content = new TextBlock { Text = "Row" } };
            var card = new PopupCard { Content = new TextBlock { Text = "Text" } };
            Surface(dropdown);
            Surface(card);

            Assert.Equal(1, OutlinedBorders(dropdown));
            Assert.Equal(1, OutlinedBorders(card));
            Assert.Equal(Tokens.Color("OutlinePopupBrush"), BorderColor(Parts.Find<Border>(card, "PART_Surface")));
        }
    }
}
