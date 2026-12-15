// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Toggles;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing
{
    // The Add Texture toggle has the look of the other add buttons with no plus. It shows the texture icon in the texture color, then its caption,
    // as one group in the middle of the toggle. A narrow toggle trims the caption.
    public class TextureSlotTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private ToggleButtonPopup ShowAddToggle()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var slot = new TextureSlot { DataContext = factory.Create(typeof(MaskTexture)) };
            windows.Add(new Window { Content = slot, Width = 600, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();
            return slot.GetVisualDescendants().OfType<ToggleButtonPopup>().Single(toggle => toggle.Content is ContentIconName);
        }

        private static AppIcon IconOf(ContentIconName content) =>
            content.GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.Name == "PART_Icon");

        private static TextBlock NameOf(ContentIconName content) =>
            content.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "PART_Name");

        [AvaloniaFact]
        public void Show_TheAddToggle_ShowsTheTextureIconInTheTextureColor()
        {
            var content = (ContentIconName)ShowAddToggle().Content!;
            var icon = IconOf(content);

            Assert.Equal("Texture", icon.IconKey);
            Assert.Same(Application.Current!.FindResource("CategoryTextureBrush"), icon.CategoryBrush);
            Assert.Equal("Add Texture", content.Text);
        }

        [AvaloniaFact]
        public void Show_TheAddToggle_CentersTheIconAndTheName()
        {
            var toggle = ShowAddToggle();
            var content = (ContentIconName)toggle.Content!;
            var icon = IconOf(content);
            var name = NameOf(content);
            var left = icon.TranslatePoint(new Point(0, 0), toggle)!.Value.X;
            var right = name.TranslatePoint(new Point(name.Bounds.Width, 0), toggle)!.Value.X;

            Assert.Equal(toggle.Bounds.Width / 2, (left + right) / 2, 0.5);
        }

        [AvaloniaFact]
        public void Show_TheAddToggle_HasTheLookOfTheOtherAddButtonsWithNoPlus()
        {
            var toggle = ShowAddToggle();
            var content = (ContentIconName)toggle.Content!;
            var lead = toggle.GetVisualDescendants().OfType<ContentIconLead>().Single();
            var leadIcons = lead.GetVisualDescendants().OfType<AppIcon>().Where(icon => !content.IsVisualAncestorOf(icon));

            Assert.Same(Application.Current!.FindResource("ToggleButtonPopupSurface"), toggle.Theme);
            Assert.Null(lead.IconKey);
            Assert.All(leadIcons, icon => Assert.False(icon.IsVisible));
        }

        [AvaloniaFact]
        public void Show_TheAddToggleAtANarrowWidth_TrimsTheNameAndKeepsTheIconSize()
        {
            var toggle = ShowAddToggle();
            toggle.Width = 64;
            Dispatcher.UIThread.RunJobs();
            var content = (ContentIconName)toggle.Content!;
            var name = NameOf(content);
            var full = new TextBlock { Text = name.Text, FontSize = name.FontSize, FontFamily = name.FontFamily, FontWeight = name.FontWeight };
            full.Measure(Size.Infinity);

            Assert.True(name.Bounds.Width > 0);
            Assert.True(name.Bounds.Width < full.DesiredSize.Width, $"name {name.Bounds.Width}, text {full.DesiredSize.Width}");
            Assert.Equal(16, IconOf(content).Bounds.Width, 0.5);
        }
    }
}
