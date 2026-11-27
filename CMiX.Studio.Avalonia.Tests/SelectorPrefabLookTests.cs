using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    public class SelectorPrefabLookTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Show_TheClearButton_IsRoundedOnTheRightOnly()
        {
            var outliner = new SelectorPrefab();
            windows.Add(new Window { Content = outliner, Width = 400, Height = 100 }).Show();
            Dispatcher.UIThread.RunJobs();

            var clear = outliner.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "deleteItemButton");

            Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(clear));
        }

        [AvaloniaFact]
        public void Show_APrefabSelected_JoinsTheDropDownTheNameAndRemoveInOneStitchedRow()
        {
            var compositions = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var outliner = new SelectorPrefab { DataContext = compositions, ItemsSource = compositions.ManagerData.Items };
            windows.Add(new Window { Content = outliner, Width = 400, Height = 100 }).Show();
            Dispatcher.UIThread.RunJobs();

            var row = outliner.GetVisualDescendants().OfType<DockPanelPositioned>().Single();
            var comboBox = outliner.GetVisualDescendants().OfType<ComboBox>().Single(box => box.Name == "comboBox");
            var clear = outliner.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "deleteItemButton");
            var name = row.Children.OfType<Panel>().Single();

            Assert.Same(row, comboBox.Parent);
            Assert.Same(row, clear.Parent);
            Assert.True(clear.IsVisible);
            Assert.True(PositionedControl.GetStitched(clear));
            Assert.Equal(ControlPosition.Left, PositionedControl.GetPosition(comboBox));
            Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(clear));
            Assert.Equal(0, row.HorizontalSpacing);
            Assert.Equal(comboBox.Bounds.Right, name.Bounds.Left);
            Assert.Equal(name.Bounds.Right, clear.Bounds.Left);
        }
    }
}
