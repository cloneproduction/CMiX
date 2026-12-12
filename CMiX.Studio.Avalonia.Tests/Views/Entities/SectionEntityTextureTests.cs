// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Entities;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Entities
{
    public class SectionEntityTextureTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private SectionEntityTexture SectionOf(Control view)
        {
            windows.Add(new Window { Content = view, Width = 400, Height = 1200 }).Show();
            Dispatcher.UIThread.RunJobs();
            return view.GetVisualDescendants().OfType<SectionEntityTexture>().Single();
        }

        private static List<ExpanderIndented> TopExpandersOf(SectionEntityTexture section) =>
            section.GetVisualDescendants().OfType<ExpanderIndented>()
                .Where(expander => !expander.GetVisualAncestors().TakeWhile(ancestor => ancestor != section).OfType<ExpanderIndented>().Any())
                .ToList();

        private static bool IsMask(ExpanderIndented expander) =>
            Equals(expander.Header, "Mask");

        [AvaloniaFact]
        public void Template_FullscreenQuadAndModelEntity_ShowTheSameExpanders()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var views = new Control[]
            {
                new CMiX.Studio.Avalonia.Views.FullscreenQuad { DataContext = factory.Create(typeof(CMiX.Core.Entities.FullscreenQuad)) },
                new PanelEntity { DataContext = factory.Create(typeof(CMiX.Core.Entities.Entity)) },
            };

            var sections = views.Select(SectionOf).ToList();

            Assert.All(sections, section =>
            {
                var expanders = TopExpandersOf(section);
                expanders[0].IsExpanded = true;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(new object[] { "Texture", "Transform Texture" }, expanders.Select(expander => expander.Header));
                Assert.Single(expanders[0].GetVisualDescendants().OfType<ExpanderIndented>(), IsMask);
            });
        }

        private (ExpanderIndented Texture, ExpanderIndented Mask) ShowTextureAndMask()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var section = SectionOf(new CMiX.Studio.Avalonia.Views.FullscreenQuad { DataContext = factory.Create(typeof(CMiX.Core.Entities.FullscreenQuad)) });
            var texture = TopExpandersOf(section)[0];
            texture.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            var mask = texture.GetVisualDescendants().OfType<ExpanderIndented>().Single(IsMask);
            mask.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            return (texture, mask);
        }

        // The box of the mask is a toggle of the header. A click on it turns the mask on or off and does not close the section.
        [AvaloniaFact]
        public void Click_TheBoxOfTheMaskHeader_TogglesTheMaskAndKeepsTheSectionOpen()
        {
            var (_, mask) = ShowTextureAndMask();
            var box = Assert.IsType<ToggleButtonCMiX>(mask.Toggles);
            var before = box.IsChecked;
            var window = (Window)TopLevel.GetTopLevel(mask)!;

            window.Click(box);

            Assert.NotEqual(before, box.IsChecked);
            Assert.True(mask.IsExpanded);
        }

        private static PanelSectionBody BodyOf(ExpanderIndented expander) =>
            expander.GetVisualDescendants().OfType<PanelSectionBody>()
                .First(body => body.GetVisualAncestors().OfType<ExpanderIndented>().First() == expander);

        private static Point OffsetIn(Control control, Control body) => control.TranslatePoint(new Point(0, 0), body)!.Value;

        private static Thickness PaddingSection => (Thickness)Application.Current!.FindResource("PaddingSection")!;

        [AvaloniaFact]
        public void Show_TheMaskSection_ReachesTheEdgesOfTheTextureBody()
        {
            var (texture, mask) = ShowTextureAndMask();
            var body = BodyOf(texture);
            var maskRoot = (Control)mask.GetVisualChildren().Single();

            Assert.Equal(0, OffsetIn(maskRoot, body).X);
            Assert.Equal(body.Bounds.Width, maskRoot.Bounds.Width);
        }

        [AvaloniaFact]
        public void Show_TheTextureSection_TheFirstRowStartsPaddingSectionInFromTheBody()
        {
            var (texture, _) = ShowTextureAndMask();
            var body = BodyOf(texture);
            var slot = texture.GetVisualDescendants().OfType<TextureSlot>().First();

            Assert.Equal(new Point(PaddingSection.Left, PaddingSection.Top), OffsetIn(slot, body));
            Assert.Equal(body.Bounds.Width - PaddingSection.Left - PaddingSection.Right, slot.Bounds.Width);
        }

        [AvaloniaFact]
        public void Show_TheMaskSection_TheFirstRowStartsPaddingSectionInFromTheBody()
        {
            var (_, mask) = ShowTextureAndMask();
            var body = BodyOf(mask);
            var slot = mask.GetVisualDescendants().OfType<TextureSlot>().Single();

            Assert.Equal(new Point(PaddingSection.Left, PaddingSection.Top), OffsetIn(slot, body));
        }
    }
}
