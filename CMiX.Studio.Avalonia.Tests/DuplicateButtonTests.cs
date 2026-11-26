using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Managers;
using CMiX.UI.Controls;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The Duplicate button sits next to the Add button of the layer and composition list, and before the move buttons of a slot.
    public class DuplicateButtonTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static PrefabManager CreateManager() => TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();

        private void Show(Control view)
        {
            windows.Add(new Window { Content = view, Width = 500, Height = 500 }).Show();
            Dispatcher.UIThread.RunJobs();
        }

        private static Button ButtonIn(Control view, string name) =>
            view.GetVisualDescendants().OfType<Button>().Single(button => button.Name == name);

        private static double LeftOf(Control control, Control view) => control.TranslatePoint(new Point(0, 0), view)!.Value.X;

        private static string? IconOf(Button button) => (button.Content as AppIcon)?.IconKey;

        [AvaloniaFact]
        public void ToolbarDuplicateButton_ShowsTheDuplicateIcon_AndIsDisabledWithoutItems()
        {
            var manager = CreateManager();
            var view = new Views.ToolbarComposable { DataContext = manager };
            Show(view);
            var button = ButtonIn(view, "duplicateButton");

            Assert.Equal("Duplicate", IconOf(button));
            Assert.False(button.IsEnabled);

            manager.AddItem(typeof(Layer));
            Dispatcher.UIThread.RunJobs();

            Assert.True(button.IsEnabled);
        }

        [AvaloniaFact]
        public void Show_TheDuplicateButtonOfTheToolbar_SitsRightNextToTheAddButton()
        {
            var manager = CreateManager();
            manager.AddItem(typeof(Layer));
            var view = new Views.ToolbarComposable { DataContext = manager };
            Show(view);

            var add = view.GetVisualDescendants().OfType<Button>().First(button => (button.Content as AppIcon)?.IconKey == "Add");
            var duplicate = ButtonIn(view, "duplicateButton");
            var moveUp = view.GetVisualDescendants().OfType<Button>().First(button => (button.Content as AppIcon)?.IconKey == "ArrowUp");

            Assert.True(LeftOf(add, view) < LeftOf(duplicate, view));
            Assert.True(LeftOf(duplicate, view) < LeftOf(moveUp, view));
        }

        [AvaloniaFact]
        public void Click_TheDuplicateButtonOfTheToolbar_DuplicatesTheSelectedItem()
        {
            var manager = CreateManager();
            manager.AddItem(typeof(Layer));
            var view = new Views.ToolbarComposable { DataContext = manager };
            Show(view);
            var button = ButtonIn(view, "duplicateButton");

            button.Command!.Execute(button.CommandParameter);

            Assert.Equal(2, manager.ManagerData.Items.Count);
        }

        [AvaloniaFact]
        public void SlotDuplicateButton_ShowsTheDuplicateIcon_AndIsDisabledWithoutItems()
        {
            var manager = CreateManager();
            var view = new ListPrefabSlot { DataContext = manager };
            Show(view);
            var button = ButtonIn(view, "duplicateButton");

            Assert.Equal("Duplicate", IconOf(button));
            Assert.False(button.IsEnabled);

            manager.AddItem(typeof(Entity));
            Dispatcher.UIThread.RunJobs();

            Assert.True(button.IsEnabled);
        }

        [AvaloniaFact]
        public void Show_TheButtonsOfASlot_ReadSwapAddDuplicateMoveUpMoveDownRemove()
        {
            var add = new Button { Content = "Add" };
            var view = new ListPrefabSlot { DataContext = CreateManager(), AddContent = add };
            Show(view);

            var row = new Control[] { ButtonIn(view, "swapToggle"), add }
                .Concat(new[] { "duplicateButton", "moveUpButton", "moveDownButton", "removeButton" }.Select(name => ButtonIn(view, name)))
                .ToList();

            for (int i = 1; i < row.Count; i++)
                Assert.Equal(1, LeftOf(row[i], view) - (LeftOf(row[i - 1], view) + row[i - 1].Bounds.Width));
        }

        [AvaloniaFact]
        public void Click_TheDuplicateButtonOfASlot_DuplicatesTheSelectedItem()
        {
            var manager = CreateManager();
            var view = new ListPrefabSlot { DataContext = manager };
            Show(view);
            manager.AddItem(typeof(Entity));
            Dispatcher.UIThread.RunJobs();
            var button = ButtonIn(view, "duplicateButton");

            button.Command!.Execute(button.CommandParameter);

            Assert.Equal(2, manager.ManagerData.Items.Count);
        }
    }
}
