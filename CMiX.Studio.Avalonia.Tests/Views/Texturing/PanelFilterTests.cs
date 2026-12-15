// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using BlurFilter = CMiX.Core.Texturing.Filters.Blur;
using KaleidoscopeFilter = CMiX.Core.Texturing.Filters.Kaleidoscope;
using SharpenFilter = CMiX.Core.Texturing.Filters.Sharpen;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing
{
    // The sections of a filter card and of PanelFilter reach the edges of the card body, as one stack of sections.
    public class PanelFilterTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // The body of the Kaleidoscope card in the filters group of a layer, in the inspector.
        private PanelSectionBody ShowFilterCardBody()
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Layer.TextureModifierManager.AddItem(typeof(KaleidoscopeFilter));
            TestServiceProviderFactory.Pump();
            screen.Select(screen.LayerNode.Children.Single(group => group.Group is FiltersGroup));
            var card = screen.Editor.GetVisualDescendants().OfType<Card>().Single();
            card.IsExpanded = true;
            TestServiceProviderFactory.Pump();
            return card.GetVisualDescendants().OfType<PanelSectionBody>().First(body => body.Name == "PART_ContentPresenter");
        }

        private static ExpanderIndented SectionOf(Visual root, string header) =>
            root.GetVisualDescendants().OfType<ExpanderIndented>().Single(section => Equals(section.Header, header));

        // The root of the template of a section: it reaches out to the edges of the body.
        private static Rect SectionBoundsIn(ExpanderIndented section, Visual root)
        {
            var border = section.GetVisualChildren().OfType<Visual>().Single();
            return new Rect(border.TranslatePoint(new Point(0, 0), root)!.Value, border.Bounds.Size);
        }

        [AvaloniaTheory]
        [InlineData("Folds")]
        [InlineData("Map")]
        [InlineData("Blend")]
        [InlineData("Transform")]
        public void Layout_ASectionOfAFilterCard_ReachesTheEdgesOfTheCardBodyWithSquareCorners(string header)
        {
            var body = ShowFilterCardBody();
            var section = SectionOf(body, header);

            var bounds = SectionBoundsIn(section, body);

            Assert.Equal(0, bounds.Left, 3);
            Assert.Equal(body.Bounds.Width, bounds.Right, 3);
            Assert.Contains(":bleeds", section.Classes);
        }

        [AvaloniaTheory]
        [InlineData("Folds")]
        [InlineData("Map")]
        public void Inspect_AFilterAlone_GivesItsSectionsSquareCorners(string header)
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Layer.TextureModifierManager.AddItem(typeof(KaleidoscopeFilter));
            TestServiceProviderFactory.Pump();
            screen.Select(screen.Group<FiltersGroup>().Children.Single(node => node.Item is KaleidoscopeFilter));

            var section = SectionOf(screen.Editor, header);

            Assert.Contains(":bleeds", section.Classes);
            Assert.Equal(default, section.GetVisualDescendants().OfType<BorderPositioned>().First(border => border.Name == "mainBorder").CornerRadius);
        }

        private static bool ShowsTrailingCell(Visual control) =>
            control.GetVisualDescendants().OfType<ContentControlSlots>().First()
                .GetVisualDescendants().OfType<Panel>().Single(cell => cell.Name == "cellTrailing").IsVisible;

        // A filter has modulator dots, so a value with no dot keeps an empty cell and the rows end at one line.
        [AvaloniaFact]
        public void Inspect_Sharpen_TheCombineAndTheBlendModeComboBoxesKeepATrailingCell()
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Layer.TextureModifierManager.AddItem(typeof(SharpenFilter));
            TestServiceProviderFactory.Pump();
            screen.Select(screen.Group<FiltersGroup>().Children.Single(node => node.Item is SharpenFilter));
            SectionOf(screen.Editor, "Blend").IsExpanded = true;
            TestServiceProviderFactory.Pump();
            var comboBoxes = screen.Editor.GetVisualDescendants().OfType<ComboBoxCaptioned>().ToList();

            Assert.True(ShowsTrailingCell(comboBoxes.Single(comboBox => Equals(comboBox.Caption, "Combine"))));
            Assert.True(ShowsTrailingCell(comboBoxes.Single(comboBox => Equals(comboBox.Caption, "Blend Mode"))));
        }

        // The Opacity and the Transform values are outside the content of the filter, and they reach its modulators too.
        [AvaloniaTheory]
        [InlineData("Blend")]
        [InlineData("Transform")]
        public void Inspect_Sharpen_ShowsTheAssignButtonsOfASection(string header)
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Layer.TextureModifierManager.AddItem(typeof(SharpenFilter));
            TestServiceProviderFactory.Pump();
            screen.Select(screen.Group<FiltersGroup>().Children.Single(node => node.Item is SharpenFilter));
            var section = SectionOf(screen.Editor, header);
            section.IsExpanded = true;
            TestServiceProviderFactory.Pump();

            var buttons = section.GetVisualDescendants().OfType<ButtonModulatorAssign>().ToList();

            Assert.NotEmpty(buttons);
            Assert.All(buttons, button => Assert.True(button.IsVisible));
        }

        // A modulator card that the user drags to reorder goes out of its box, so no ContentControl of the panel clips it.
        [AvaloniaFact]
        public void Show_AFilterView_ClipsNoContentControl()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = provider.GetRequiredService<ControlFactory>().Create(typeof(BlurFilter));
            var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = blur };
            windows.Add(new Window { Content = view, Width = 500, Height = 1600 }).Show();
            Dispatcher.UIThread.RunJobs();

            var clipping = view.GetVisualDescendants().OfType<ContentControl>().Prepend(view).Where(control => control.ClipToBounds);

            Assert.Empty(clipping);
        }

        // The preset, the content, the Blend, the Transform with the Sample Mode and the sampler, then the modulators.
        [AvaloniaFact]
        public void Show_AFilterView_ShowsThePartsOfPanelFilterInTheirOrder()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = provider.GetRequiredService<ControlFactory>().Create(typeof(BlurFilter));
            var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = blur };
            windows.Add(new Window { Content = view, Width = 500, Height = 1600 }).Show();
            Dispatcher.UIThread.RunJobs();
            var transform = SectionOf(view, "Transform");
            transform.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            var parts = view.GetVisualDescendants().OfType<StackPanelSections>().First().Children.ToList();

            Assert.Equal(6, parts.Count);
            Assert.IsType<SelectorPreset>(parts[0]);
            Assert.Same(view.Content, ((ContentPresenter)parts[1]).Child);
            Assert.Same(SectionOf(view, "Blend"), ((ContentPresenter)parts[2]).Child);
            Assert.Same(transform, parts[3]);
            Assert.False(parts[4].IsVisible);
            Assert.IsType<ListModulators>(parts[5]);
            Assert.True(transform.IsVisualAncestorOf(view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Transform2D>().Single()));
            Assert.True(transform.IsVisualAncestorOf(view.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single(comboBox => Equals(comboBox.Caption, "Sample Mode"))));
            Assert.True(transform.IsVisualAncestorOf(view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.SamplerState>().Single()));
        }

        [AvaloniaFact]
        public void Layout_TheLastSectionOfAFilterAndTheBlendSection_AreSpacingItemApart()
        {
            var body = ShowFilterCardBody();
            var spacing = (double)Application.Current!.FindResource("SpacingItem")!;

            var map = SectionBoundsIn(SectionOf(body, "Map"), body);
            var blend = SectionBoundsIn(SectionOf(body, "Blend"), body);

            Assert.Equal(spacing, blend.Top - map.Bottom, 3);
        }
    }
}
