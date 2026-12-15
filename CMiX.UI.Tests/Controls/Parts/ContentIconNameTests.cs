// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Parts
{
    // ContentIconName shows the icon, then the name, as parts of a content panel: SpacingContent apart, the name a text part, both centered on the height.
    // As the direct content of a button, the icon and the name are centered in the button. With no IconKey, it shows only the name.
    public class ContentIconNameTests
    {
        [AvaloniaFact]
        public void Show_AnIconAndAName_PutsTheNameSpacingContentAfterTheIcon()
        {
            var content = new ContentIconName { IconKey = "Close", Text = "Close", Height = 40 };
            TestWindow.Show(content, 300, 100);
            var icon = content.GetVisualDescendants().OfType<AppIcon>().Single();
            var name = content.GetVisualDescendants().OfType<TextBlock>().Single();
            var iconRight = icon.TranslatePoint(new Point(icon.Bounds.Width, 0), content)!.Value.X;
            var nameLeft = name.TranslatePoint(new Point(0, 0), content)!.Value.X;

            Assert.Equal("Close", icon.IconKey);
            Assert.Equal("Close", name.Text);
            Assert.Equal(Tokens.Get<double>("SpacingContent"), nameLeft - iconRight, 3);
            Assert.Equal(Tokens.Get<Thickness>("PaddingText"), name.Padding);
            Assert.Equal(20, icon.TranslatePoint(new Point(0, icon.Bounds.Height / 2), content)!.Value.Y, 3);
            Assert.Equal(20, name.TranslatePoint(new Point(0, name.Bounds.Height / 2), content)!.Value.Y, 3);
        }

        [AvaloniaFact]
        public void Show_NoIconKey_HidesTheIconAndItsGap()
        {
            var content = new ContentIconName { Text = "Close" };
            TestWindow.Show(content, 300, 100);
            var icon = content.GetVisualDescendants().OfType<AppIcon>().Single();
            var name = Name(content);
            var edgeInset = Tokens.Get<double>("SpacingContent") - name.Padding.Left;

            Assert.False(icon.IsVisible);
            Assert.Equal(edgeInset, name.TranslatePoint(new Point(0, 0), content)!.Value.X, 3);
        }

        [AvaloniaFact]
        public void Show_AnIconBrush_GivesTheIconItsCategoryBrush()
        {
            var brush = new SolidColorBrush(Colors.Orange);
            var content = new ContentIconName { IconKey = "Close", Text = "Close", IconBrush = brush };
            TestWindow.Show(content, 300, 100);
            var icon = content.GetVisualDescendants().OfType<AppIcon>().Single();

            Assert.Same(brush, icon.CategoryBrush);
        }

        [AvaloniaFact]
        public void Show_NoIconBrush_LeavesTheIconWithNoCategoryBrush()
        {
            var content = new ContentIconName { IconKey = "Close", Text = "Close" };
            TestWindow.Show(content, 300, 100);
            var icon = content.GetVisualDescendants().OfType<AppIcon>().Single();

            Assert.Null(icon.CategoryBrush);
        }

        [AvaloniaFact]
        public void Show_AsTheContentOfAButton_CentersTheIconAndTheName()
        {
            var content = new ContentIconName { IconKey = "Close", Text = "Close" };
            var button = new Button { Content = content, Width = 200 };
            TestWindow.Show(button, 300, 100);

            AssertCentered(button, content);
        }

        [AvaloniaFact]
        public void Show_AsTheContentOfAToggleButton_CentersTheIconAndTheName()
        {
            var content = new ContentIconName { IconKey = "Close", Text = "Close" };
            var toggle = new ToggleButton { Content = content, Width = 200 };
            TestWindow.Show(toggle, 300, 100);

            AssertCentered(toggle, content);
        }

        [AvaloniaFact]
        public void Show_DeeperInAButton_KeepsTheNameStretched()
        {
            var content = new ContentIconName { IconKey = "Close", Text = "Close" };
            var button = new Button { Content = new Border { Child = content }, Width = 200 };
            TestWindow.Show(button, 300, 100);

            Assert.Equal(HorizontalAlignment.Stretch, Name(content).HorizontalAlignment);
        }

        [AvaloniaFact]
        public void Show_OutsideAButton_KeepsTheNameStretched()
        {
            var content = new ContentIconName { IconKey = "Close", Text = "Close" };
            TestWindow.Show(content, 300, 100);

            Assert.Equal(HorizontalAlignment.Stretch, Name(content).HorizontalAlignment);
        }

        private static TextBlock Name(ContentIconName content) =>
            content.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "PART_Name");

        private static void AssertCentered(Control button, ContentIconName content)
        {
            var icon = content.GetVisualDescendants().OfType<AppIcon>().Single();
            var name = Name(content);
            var left = icon.TranslatePoint(new Point(0, 0), button)!.Value.X;
            var right = name.TranslatePoint(new Point(name.Bounds.Width, 0), button)!.Value.X;

            Assert.Equal(HorizontalAlignment.Center, name.HorizontalAlignment);
            Assert.Equal(button.Bounds.Width / 2, (left + right) / 2, 0.5);
        }
    }
}
