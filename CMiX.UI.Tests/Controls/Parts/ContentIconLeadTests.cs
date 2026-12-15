// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Parts
{
    // ContentIconLead shows the icon at the left end and centers the content in the rest. A toggle shows IconKeyChecked while it is on.
    public class ContentIconLeadTests
    {
        [AvaloniaFact]
        public void Show_AnIcon_PutsTheIconAtTheLeftAndCentersTheContentInTheRest()
        {
            var content = new ContentIconLead { Content = "Play", Width = 200, Height = 24 };
            ContentIconLead.SetIconKey(content, "Play");
            TestWindow.Show(content, 300, 100);
            var icon = Icon(content);
            var presenter = Presenter(content);
            var iconLeft = icon.TranslatePoint(new Point(0, 0), content)!.Value.X;
            var iconRight = icon.TranslatePoint(new Point(icon.Bounds.Width, 0), content)!.Value.X;
            var restLeft = iconRight + Tokens.Get<double>("SpacingContent");
            var presenterLeft = presenter.TranslatePoint(new Point(0, 0), content)!.Value.X;
            var presenterCenter = presenter.TranslatePoint(new Point(presenter.Bounds.Width / 2, 0), content)!.Value.X;

            Assert.True(icon.IsVisible);
            Assert.Equal(0, iconLeft, 3);
            Assert.True(presenterLeft >= restLeft - 0.001);
            Assert.Equal((restLeft + content.Bounds.Width) / 2, presenterCenter, 3);
        }

        [AvaloniaFact]
        public void Show_NoIconKey_HidesTheIconAndCentersTheContentOnTheWholeWidth()
        {
            var content = new ContentIconLead { Content = "Play", Width = 200, Height = 24 };
            TestWindow.Show(content, 300, 100);
            var presenter = Presenter(content);
            var presenterCenter = presenter.TranslatePoint(new Point(presenter.Bounds.Width / 2, 0), content)!.Value.X;

            Assert.False(Icon(content).IsVisible);
            Assert.Equal(content.Bounds.Width / 2, presenterCenter, 3);
        }

        [AvaloniaFact]
        public void IsChecked_WithIconKeyChecked_ShowsIconKeyCheckedWhileOn()
        {
            var content = new ContentIconLead { Content = "Play", Width = 200, Height = 24 };
            ContentIconLead.SetIconKey(content, "Play");
            ContentIconLead.SetIconKeyChecked(content, "Pause");
            TestWindow.Show(content, 300, 100);
            var icon = Icon(content);

            Assert.Equal("Play", icon.IconKey);
            content.IsChecked = true;
            Assert.Equal("Pause", icon.IconKey);
            content.IsChecked = false;
            Assert.Equal("Play", icon.IconKey);
        }

        [AvaloniaFact]
        public void IsChecked_NoIconKeyChecked_ShowsIconKey()
        {
            var content = new ContentIconLead { Content = "Add", Width = 200, Height = 24, IsChecked = true };
            ContentIconLead.SetIconKey(content, "Add");
            TestWindow.Show(content, 300, 100);

            Assert.Equal("Add", Icon(content).IconKey);
        }

        [AvaloniaFact]
        public void IconOpacity_Set_ReachesTheIcon()
        {
            var content = new ContentIconLead { Content = "Add", Width = 200, Height = 24, IconOpacity = 0.5 };
            ContentIconLead.SetIconKey(content, "Add");
            TestWindow.Show(content, 300, 100);

            Assert.Equal(0.5, Icon(content).Opacity);
        }

        private static AppIcon Icon(ContentIconLead content) =>
            content.GetVisualDescendants().OfType<AppIcon>().Single(i => i.Name == "PART_Icon");

        private static ContentPresenter Presenter(ContentIconLead content) =>
            content.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.TemplatedParent == content);
    }
}
