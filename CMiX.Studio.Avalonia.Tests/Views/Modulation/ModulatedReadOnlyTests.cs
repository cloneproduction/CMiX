using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation
{
    // Hosts real filter views and checks that a bound modulator makes the value editor read only.
    public class ModulatedReadOnlyTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (TModel Model, TView View) Show<TModel, TView>()
            where TModel : TextureFilterBase
            where TView : Control, new()
        {
            var provider = TestServiceProviderFactory.Create();
            var model = (TModel)provider.GetRequiredService<ControlFactory>().Create(typeof(TModel));

            var view = new TView { DataContext = model };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 800 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return (model, view);
        }

        private static void Bind(TextureFilterBase filter, ModulatableValue<float> target)
        {
            filter.ModulatorManager.AddItem(typeof(RandomModulator));
            var modulator = (RandomModulator)filter.ModulatorManager.ManagerData.Items[0];
            target.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));
            TestServiceProviderFactory.Pump();
        }

        private static void Unbind(ModulatableValue<float> target)
        {
            target.SetModulatorCommand.Execute(null);
            TestServiceProviderFactory.Pump();
        }

        private static T Find<T>(Control view, object dataContext) where T : Control =>
            view.GetVisualDescendants().OfType<T>().Single(c => c.DataContext == dataContext);

        private static T TemplatePart<T>(TemplatedControl owner, string name) where T : Control =>
            owner.GetVisualDescendants().OfType<T>().Single(c => c.Name == name && c.TemplatedParent == owner);

        private static Button AssignButton(Control view, object dataContext) =>
            Find<ButtonModulatorAssign>(view, dataContext).FindControl<Button>("assignButton")!;

        [AvaloniaFact]
        public void Slider_Unbound_IsEditable()
        {
            var (invert, view) = Show<Invert, CMiX.Studio.Avalonia.Views.Invert>();
            var slider = Find<SliderCMiX>(view, invert.Factor);

            Assert.False(slider.IsReadOnly);
            Assert.True(TemplatePart<Border>(slider, "mainBorder").IsEnabled);
            Assert.True(TemplatePart<Border>(slider, "mainBorder").IsEffectivelyEnabled);
        }

        [AvaloniaFact]
        public void Slider_Bound_DisablesTheTrack()
        {
            var (invert, view) = Show<Invert, CMiX.Studio.Avalonia.Views.Invert>();
            var slider = Find<SliderCMiX>(view, invert.Factor);

            Bind(invert, invert.Factor);

            Assert.True(slider.IsReadOnly);
            Assert.False(TemplatePart<Border>(slider, "mainBorder").IsEffectivelyEnabled);
        }

        [AvaloniaFact]
        public void Slider_Bound_KeepsTheAssignButtonEnabled()
        {
            var (blur, view) = Show<Blur, CMiX.Studio.Avalonia.Views.Blur>();

            Bind(blur, blur.Amount);

            Assert.True(Find<ButtonModulatorAssign>(view, blur.Amount).IsEffectivelyEnabled);
            Assert.True(AssignButton(view, blur.Amount).IsEffectivelyEnabled);
        }

        [AvaloniaFact]
        public void Slider_UnboundAfterBinding_EnablesTheTrackAgain()
        {
            var (invert, view) = Show<Invert, CMiX.Studio.Avalonia.Views.Invert>();
            var slider = Find<SliderCMiX>(view, invert.Factor);
            Bind(invert, invert.Factor);

            Unbind(invert.Factor);

            Assert.False(slider.IsReadOnly);
            Assert.True(TemplatePart<Border>(slider, "mainBorder").IsEffectivelyEnabled);
        }

        [AvaloniaFact]
        public void FloatValue_AModulatorBinding_SetsIsReadOnly()
        {
            var (kaleidoscope, view) = Show<Kaleidoscope, CMiX.Studio.Avalonia.Views.Kaleidoscope>();
            var dragValue = Find<DragValue>(view, kaleidoscope.Rotation);
            Assert.False(dragValue.IsReadOnly);

            Bind(kaleidoscope, kaleidoscope.Rotation);
            Assert.True(dragValue.IsReadOnly);
            Assert.False(TemplatePart<Border>(dragValue, "mainBorder").IsEffectivelyEnabled);

            Unbind(kaleidoscope.Rotation);
            Assert.False(dragValue.IsReadOnly);
            Assert.True(TemplatePart<Border>(dragValue, "mainBorder").IsEffectivelyEnabled);
        }

        [AvaloniaFact]
        public void FloatValue_Bound_KeepsTheAssignButtonEnabled()
        {
            var (kaleidoscope, view) = Show<Kaleidoscope, CMiX.Studio.Avalonia.Views.Kaleidoscope>();

            Bind(kaleidoscope, kaleidoscope.Rotation);

            Assert.True(Find<ButtonModulatorAssign>(view, kaleidoscope.Rotation).IsEffectivelyEnabled);
            Assert.True(AssignButton(view, kaleidoscope.Rotation).IsEffectivelyEnabled);
        }

        // Dither sets Minimum="1" on Levels and Size.
        [AvaloniaFact]
        public void FloatValue_AMinimum_GoesToTheDragValue()
        {
            var (dither, view) = Show<Dither, CMiX.Studio.Avalonia.Views.Dither>();

            foreach (var bindable in new[] { dither.Levels, dither.Bias, dither.DitherAmount, dither.DitherNoise, dither.Size, dither.Softness })
            {
                var floatValue = Find<DragValueModulatable>(view, bindable);
                var dragValue = Find<DragValue>(floatValue, bindable);
                Assert.Equal(floatValue.Minimum, dragValue.Minimum);
                Assert.Equal(floatValue.Maximum, dragValue.Maximum);
            }

            Assert.Equal(1.0, Find<DragValue>(view, dither.Levels).Minimum);
            Assert.Equal(1.0, Find<DragValue>(view, dither.Size).Minimum);
        }
    }
}
