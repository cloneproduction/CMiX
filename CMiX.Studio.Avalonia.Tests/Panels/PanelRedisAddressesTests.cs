using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Animations;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Studio.Avalonia.Editing;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Settings;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Panels
{
    // The list of Redis addresses in the Settings tab.
    public class PanelRedisAddressesTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (RedisAddressRegistry Registry, PanelRedisAddresses Panel, IServiceProvider Provider) Show(int addressCount)
        {
            var provider = TestServiceProviderFactory.Create();
            var registry = provider.GetRequiredService<RedisAddressRegistry>();
            var panel = new PanelRedisAddresses { DataContext = registry };
            windows.Add(new Window { Content = panel, Width = 400, Height = 400 }).Show();
            Dispatcher.UIThread.RunJobs();

            for (var i = 0; i < addressCount; i++)
                registry.AddressManager.AddItem(typeof(RedisAddress));
            Dispatcher.UIThread.RunJobs();
            return (registry, panel, provider);
        }

        [AvaloniaFact]
        public void Show_EachAddress_IsAClickToEditText()
        {
            var (_, panel, _) = Show(2);

            Assert.Equal(2, panel.GetVisualDescendants().OfType<TextBoxEditable>().Count());
        }

        // Two addresses in the Settings of the main window. The first address is selected.
        private List<TextBlockHighlighted> ShowAddressTextsInSettings()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var registry = viewModel.Project.RedisAddressRegistry;
            registry.AddressManager.AddItem(typeof(RedisAddress));
            registry.AddressManager.AddItem(typeof(RedisAddress));
            registry.AddressManager.SelectAt(0);
            TestServiceProviderFactory.ShowChoice(window, PanelChoice.Settings, PanelSidePosition.Right);
            // An expander makes its content when it opens, so one more pass finds the controls inside.
            for (var pass = 0; pass < 4; pass++)
            {
                foreach (var expander in window.GetVisualDescendants().OfType<Expander>())
                    expander.IsExpanded = true;
                TestServiceProviderFactory.Pump();
            }
            var panel = window.GetVisualDescendants().OfType<PanelRedisAddresses>().Single();
            return panel.GetVisualDescendants().OfType<TextBoxEditable>()
                .Select(box => box.GetVisualDescendants().OfType<TextBlockHighlighted>().Single())
                .ToList();
        }

        private static Color Token(string key) => ((ISolidColorBrush)Application.Current!.FindResource(key)!).Color;

        private static Color ColorOf(TextBlock text) => Assert.IsAssignableFrom<ISolidColorBrush>(text.Foreground).Color;

        [AvaloniaFact]
        public void Show_AnAddressInAnEntryThatIsNotSelected_DrawsItsTextInTheQuietColor()
        {
            var texts = ShowAddressTextsInSettings();

            Assert.Equal(Token("TextQuietBrush"), ColorOf(texts.Last()));
        }

        [AvaloniaFact]
        public void Select_AnAddress_DrawsItsTextInWhite()
        {
            var texts = ShowAddressTextsInSettings();

            Assert.Equal(Token("ActiveForegroundBrush"), ColorOf(texts.First()));
        }

        [AvaloniaFact]
        public void Show_TheList_HasAddRemoveAndMoveCommands()
        {
            var (_, panel, _) = Show(2);
            var list = panel.GetVisualDescendants().OfType<ListBoxEditable>().Single();

            Assert.NotNull(list.AddCommand);
            Assert.NotNull(list.RemoveCommand);
            Assert.NotNull(list.MoveUpCommand);
            Assert.NotNull(list.MoveDownCommand);
        }

        [AvaloniaFact]
        public void Show_TheList_HoldsTheMoveCommandsOfTheAddressManager()
        {
            var (registry, panel, _) = Show(2);
            var list = panel.GetVisualDescendants().OfType<ListBoxEditable>().Single();

            Assert.Same(registry.AddressManager.MoveItemUpCommand, list.MoveUpCommand);
            Assert.Same(registry.AddressManager.MoveItemDownCommand, list.MoveDownCommand);
        }

        [AvaloniaFact]
        public void Show_TheList_HoldsAManagerReorderThatMovesItsItems()
        {
            var (registry, panel, _) = Show(2);
            var first = registry.Addresses.First();

            var list = panel.GetVisualDescendants().OfType<ListBoxEditable>().Single();
            Assert.IsType<ManagerReorder>(list.ReorderTarget).Dropped(0, 2);

            Assert.Same(first, registry.Addresses.Last());
        }

        [AvaloniaFact]
        public void MoveItemDown_AnAddress_ChangesTheOrderOfTheAddresses()
        {
            var (registry, panel, provider) = Show(0);
            foreach (var text in new[] { "cmix:a", "cmix:b" })
            {
                registry.AddressManager.AddItem(typeof(RedisAddress));
                ((RedisAddress)registry.AddressManager.SelectedItem).Value = text;
            }
            var list = panel.GetVisualDescendants().OfType<ListBoxEditable>().Single();

            list.MoveDownCommand!.Execute(registry.AddressManager.ManagerData.Items[0]);

            Assert.Equal(new[] { "cmix:b", "cmix:a" }, registry.Addresses.Select(address => address.Value));
        }

        [AvaloniaFact]
        public void RemoveItem_AnAddress_UnbindsTheValuesBoundToIt()
        {
            var (registry, panel, provider) = Show(1);
            var factory = provider.GetRequiredService<ControlFactory>();
            var blur = (Core.Texturing.Filters.Blur)factory.Create(typeof(Core.Texturing.Filters.Blur));
            blur.ModulatorManager.AddItem(typeof(RedisFloatModulator));
            var modulator = blur.ModulatorManager.ManagerData.Items.OfType<RedisFloatModulator>().Single();
            modulator.SelectedAddress = registry.Addresses.Single();
            blur.Radius.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));
            var list = panel.GetVisualDescendants().OfType<ListBoxEditable>().Single();

            list.RemoveCommand!.Execute(registry.AddressManager.ManagerData.Items[0]);

            Assert.Null(blur.Radius.ModulatorID);
        }
    }
}
