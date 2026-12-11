using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Toggles;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modifiers.Compositing
{
    public class ComposableVisibilityModifierViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (ComposableVisibilityModifier Modifier, CMiX.Studio.Avalonia.Views.ComposableVisibilityModifier View) Open()
        {
            var modifier = (ComposableVisibilityModifier)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ComposableVisibilityModifier));
            var view = new CMiX.Studio.Avalonia.Views.ComposableVisibilityModifier { DataContext = modifier };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 400 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return (modifier, view);
        }

        [AvaloniaFact]
        public void Show_TheView_HasTheVisibleToggleWithAnAssignButton()
        {
            var (modifier, view) = Open();

            var toggle = view.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single(t => (t.Content as string) == "Visible");
            var assign = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().First();

            Assert.True(toggle.IsChecked);
            Assert.Same(modifier.ModulatorManager, assign.ModulatorManager);
        }

        [AvaloniaFact]
        public void Click_TheToggle_WritesTheVisibleValue()
        {
            var (modifier, view) = Open();
            var toggle = view.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single(t => (t.Content as string) == "Visible");

            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            Assert.False(modifier.Visible.Value);
        }

        [AvaloniaFact]
        public void Show_TheView_HasTheAddModulatorList()
        {
            var (_, view) = Open();

            Assert.Contains(view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier>(), m => m.Caption == "Add Modulator");
        }

        [AvaloniaTheory]
        [InlineData(typeof(CMiX.Core.Compositing.Composition))]
        [InlineData(typeof(CMiX.Core.Compositing.Layer))]
        public void Show_TheAddList_OffersAlphaAndVisibility(System.Type owner)
        {
            var panel = new CMiX.Studio.Avalonia.Views.Menus.PanelAddTypes { PanelOwner = owner };
            var window = windows.Add(new Window { Content = panel, Width = 400, Height = 400 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var labels = panel.List.Groups!.SelectMany(group => group.Items).Select(item => item.Text).ToList();

            Assert.Contains("Alpha", labels);
            Assert.Contains("Visibility", labels);
        }
    }
}
