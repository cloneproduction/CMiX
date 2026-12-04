using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Managers;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // Every button that removes an item shows the same trash can, and the Add button of a slot is not rounded.
    public class ButtonsRemoveLookTests : IDisposable
    {
        private const string TrashCan = "Remove";

        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static PrefabManager CreateManager() => TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();

        private void Show(Control view)
        {
            windows.Add(new Window { Content = view, Width = 500, Height = 500 }).Show();
            Dispatcher.UIThread.RunJobs();
        }

        private static string? IconOf(Button button) => (button as CMiX.UI.Controls.Buttons.ButtonIcon)?.IconKey;

        private static Button RemoveButtonIn(Control view) =>
            view.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "removeButton");

        [AvaloniaFact]
        public void Show_TheRemoveButtonOfASlot_HasTheTrashCan()
        {
            var view = new ListPrefabSlot { DataContext = CreateManager() };
            Show(view);

            Assert.Equal(TrashCan, IconOf(RemoveButtonIn(view)));
        }

        [AvaloniaFact]
        public void Show_TheRemoveButtonOfTheRepository_HasTheTrashCan()
        {
            var manager = CreateManager();
            var view = new ListRepository { DataContext = manager, ItemsSource = manager.ManagerData.Items };
            Show(view);

            Assert.Equal(TrashCan, IconOf(RemoveButtonIn(view)));
        }

        [AvaloniaFact]
        public void Show_TheRemoveButtonOfTheRepository_IsRaised()
        {
            var manager = CreateManager();
            var view = new ListRepository { DataContext = manager, ItemsSource = manager.ManagerData.Items };
            Show(view);

            Assert.Equal(ButtonSurface.Raised, ButtonLook.GetSurface(RemoveButtonIn(view)));
        }

        [AvaloniaFact]
        public void Show_TheRemoveButtonOfASlot_IsFlat()
        {
            var view = new ListPrefabSlot { DataContext = CreateManager() };
            Show(view);

            Assert.Equal(ButtonSurface.Flat, ButtonLook.GetSurface(RemoveButtonIn(view)));
        }

        [AvaloniaFact]
        public void Show_TheRemoveButtonOfTheToolbar_HasTheTrashCan()
        {
            var view = new Views.Controls.ToolbarComposable { DataContext = CreateManager() };
            Show(view);

            Assert.Equal(TrashCan, IconOf(RemoveButtonIn(view)));
        }

        [AvaloniaFact]
        public void ToolbarRemoveButton_IsDisabledWithoutItems_AndEnabledWithOne()
        {
            var manager = CreateManager();
            var view = new Views.Controls.ToolbarComposable { DataContext = manager };
            Show(view);
            var button = RemoveButtonIn(view);

            Assert.False(button.IsEnabled);

            manager.AddItem(typeof(Layer));
            Dispatcher.UIThread.RunJobs();

            Assert.True(button.IsEnabled);
        }

        private static ToggleButton ToggleOf(ToggleButtonPopup popup) =>
            popup.GetVisualDescendants().OfType<ToggleButton>().Single(toggle => toggle.Name == "popupToggle");

        [AvaloniaFact]
        public void Show_AToggleButtonPopupOutsideTheSlot_StaysRounded()
        {
            var popup = new ToggleButtonPopup { Caption = "Add Filter" };
            Show(popup);

            Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(ToggleOf(popup)));
        }
    }
}
