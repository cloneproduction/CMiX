// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Parts
{
    // ContentIconName shows the icon, then the name, as parts of a content panel: SpacingContent apart, the name a text part, both centered on the height.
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
    }
}
