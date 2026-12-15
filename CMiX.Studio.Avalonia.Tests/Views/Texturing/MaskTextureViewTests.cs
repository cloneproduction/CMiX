using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CoreMaskTexture = CMiX.Core.Texturing.MaskTexture;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing
{
    // The mask panel. Filter and Transform only make sense once the slot holds a texture.
    public class MaskTextureViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private List<object?> VisibleHeaders(CoreMaskTexture mask)
        {
            var view = new CMiX.Studio.Avalonia.Views.MaskTexture { DataContext = mask };
            windows.Add(new Window { Content = view, Width = 400, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();

            return view.GetVisualDescendants().OfType<ExpanderIndented>()
                .Where(expander => expander.IsEffectivelyVisible)
                .Select(expander => expander.Header)
                .ToList();
        }

        private static CoreMaskTexture CreateMask() =>
            (CoreMaskTexture)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(CoreMaskTexture));

        // An expander of the mask. The panel of a shader source has a Transform of its own.
        private static ExpanderIndented ExpanderWithHeader(Control view, string header) =>
            view.GetVisualDescendants().OfType<ExpanderIndented>()
                .Single(expander => Equals(expander.Header, header) && expander.FindAncestorOfType<CMiX.Studio.Avalonia.Views.Texturing.PanelShader>() == null);

        private (CoreMaskTexture Mask, CMiX.Studio.Avalonia.Views.MaskTexture View) ShowWithATexture()
        {
            var mask = CreateMask();
            mask.TextureManager.AddItem(typeof(Gradient));
            var view = new CMiX.Studio.Avalonia.Views.MaskTexture { DataContext = mask };
            windows.Add(new Window { Content = view, Width = 400, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();
            return (mask, view);
        }

        private static double TopOf(Control control, Control view) => control.TranslatePoint(new Point(0, 0), view)!.Value.Y;

        private static (ComboBoxCaptioned MaskChannel, ToggleButtonCaptioned Invert, ListPrefabSlot Slot) SlotAndMaskControls(Control view) =>
            (view.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single(combo => combo.Caption == "MaskChannel"),
             view.GetVisualDescendants().OfType<ToggleButtonCaptioned>().Single(toggle => toggle.Caption == "Invert"),
             view.GetVisualDescendants().OfType<ListPrefabSlot>().Single());

        [AvaloniaFact]
        public void MaskChannelAndInvert_SitUnderTheSlot_AndAboveFilterAndTransform()
        {
            var (_, view) = ShowWithATexture();
            var (maskChannel, invert, slot) = SlotAndMaskControls(view);
            var below = new Control[] { ExpanderWithHeader(view, "Filter"), ExpanderWithHeader(view, "Mask Transform") };

            Assert.True(TopOf(slot, view) < TopOf(maskChannel, view));
            Assert.True(TopOf(maskChannel, view) < TopOf(invert, view));
            Assert.All(below, control => Assert.True(TopOf(invert, view) < TopOf(control, view)));
        }

        [AvaloniaFact]
        public void Show_AnEmptySlot_ShowsMaskChannelAndInvertUnderTheSlot()
        {
            var mask = CreateMask();
            var view = new CMiX.Studio.Avalonia.Views.MaskTexture { DataContext = mask };
            windows.Add(new Window { Content = view, Width = 400, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();
            var (maskChannel, invert, slot) = SlotAndMaskControls(view);

            Assert.True(maskChannel.IsEffectivelyVisible);
            Assert.True(invert.IsEffectivelyVisible);
            Assert.True(TopOf(slot, view) < TopOf(maskChannel, view));
        }

        [AvaloniaFact]
        public void Show_TheTextureSettings_AreNotInAnExpander()
        {
            var (_, view) = ShowWithATexture();

            Assert.DoesNotContain(view.GetVisualDescendants().OfType<ExpanderIndented>(), expander => Equals(expander.Header, "Settings"));
        }

        [AvaloniaFact]
        public void Show_FilterAndTransform_HaveTheSameIndentation()
        {
            var (_, view) = ShowWithATexture();

            var indentations = new[] { "Filter", "Mask Transform" }
                .Select(header => ExpanderWithHeader(view, header).Indentation)
                .Distinct()
                .ToList();

            Assert.Equal(new[] { 4 }, indentations);
        }

        [AvaloniaFact]
        public void Transform_HasItsOwnExpandedState_ApartFromTheMaskExpander()
        {
            var mask = CreateMask();
            mask.TextureManager.AddItem(typeof(Gradient));
            mask.IsExpanded = true;
            var view = new CMiX.Studio.Avalonia.Views.MaskTexture { DataContext = mask };
            windows.Add(new Window { Content = view, Width = 400, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();
            var transform = ExpanderWithHeader(view, "Mask Transform");

            // The transform is open, as every panel is when it is new.
            Assert.True(transform.IsExpanded);

            transform.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();

            Assert.True(mask.IsExpanded);
            Assert.False(mask.TransformIsExpanded);

            transform.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(mask.IsExpanded);
            Assert.True(mask.TransformIsExpanded);
        }

        [AvaloniaFact]
        public void Show_AnEmptySlot_HidesFilterAndTransform()
        {
            var headers = VisibleHeaders(CreateMask());

            Assert.DoesNotContain("Filter", headers);
            Assert.DoesNotContain("Mask Transform", headers);
        }

        [AvaloniaFact]
        public void Show_ASlotWithATexture_ShowsFilterAndTransform()
        {
            var mask = CreateMask();
            mask.TextureManager.AddItem(typeof(Gradient));

            var headers = VisibleHeaders(mask);

            Assert.Contains("Filter", headers);
            Assert.Contains("Mask Transform", headers);
        }
    }
}
