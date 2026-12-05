using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Colors.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Lists;
using CMiX.UI.Controls.Collection;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A list entry of CheckerBoard, TouchBlob and ColorPaletteModifier is an EntryIcon, as for every other prefab type, not the full editor.
    public class ListTemplateRegressionTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private ListRepository CreateShownListRepository()
        {
            var repositoryManager = new ListRepository();
            var window = windows.Add(new Window { Content = repositoryManager, Width = 400, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return repositoryManager;
        }

        [AvaloniaFact]
        public void Build_CheckerBoardTouchBlobAndColorPaletteModifier_RealizeAsEntryIcon()
        {
            var provider = TestServiceProviderFactory.Create();
            var controlFactory = provider.GetRequiredService<ControlFactory>();

            var checkerBoard = controlFactory.Create(typeof(CheckerBoard));
            var touchBlob = controlFactory.Create(typeof(TouchBlob));
            var colorPalette = controlFactory.Create(typeof(ColorPaletteModifier));

            var repositoryManager = CreateShownListRepository();
            var listBox = repositoryManager.GetVisualDescendants().OfType<ListBoxCMiX>().Single();

            var items = new List<IControl> { checkerBoard, touchBlob, colorPalette };
            listBox.ItemsSource = items;
            TestServiceProviderFactory.Pump();

            foreach (var item in items)
            {
                var container = listBox.ContainerFromItem(item);
                Assert.True(container != null, $"{item.GetType().Name} did not realize a list container.");

                var realizedAsListItem = container.GetVisualDescendants().OfType<EntryIcon>().Any();
                Assert.True(
                    realizedAsListItem,
                    $"{item.GetType().Name} did not realize as an EntryIcon; it likely fell through " +
                    "to the reflection view locator and rendered its full editing view instead.");
            }
        }

        [AvaloniaFact]
        public void AnEntry_ShowsThePrefabName_AndItsToggleWritesTheVisibility()
        {
            var checkerBoard = (CheckerBoard)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(CheckerBoard));
            var listBox = CreateShownListRepository().GetVisualDescendants().OfType<ListBoxCMiX>().Single();
            listBox.ItemsSource = new List<IControl> { checkerBoard };
            TestServiceProviderFactory.Pump();

            var entry = listBox.ContainerFromItem(checkerBoard)!.GetVisualDescendants().OfType<EntryIcon>().Single();
            Assert.Equal(checkerBoard.PrefabService.Name.Value, entry.Title);

            var before = checkerBoard.PrefabService.Visibility.Value;
            entry.IsChecked = !before;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(!before, checkerBoard.PrefabService.Visibility.Value);
        }
    }
}
