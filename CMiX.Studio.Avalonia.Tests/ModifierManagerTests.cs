using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The modifier list of the Studio shows one PanelItem for each item of its manager.
    public class ModifierManagerTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (PrefabManager manager, Window window, Views.ModifierManager view) Show(int modulators = 2)
        {
            var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
            for (var i = 0; i < modulators; i++)
                blur.ModulatorManager.AddItem(typeof(FFTModulator));

            var view = new Views.ModifierManager { DataContext = blur.ModulatorManager, Caption = "Add Modulator" };
            var window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return (blur.ModulatorManager, window, view);
        }

        private static List<PanelItem> Items(Control view) => view.GetVisualDescendants().OfType<PanelItem>().ToList();

        private static Button ButtonWithIcon(PanelItem item, string iconKey) =>
            item.GetVisualDescendants().OfType<AppIcon>().Single(i => i.IconKey == iconKey).GetVisualAncestors().OfType<Button>().First();

        private static ToggleButton EyeOf(PanelItem item) =>
            item.GetVisualDescendants().OfType<AppIcon>().Single(i => i.IconKey is "Visible" or "NotVisible")
                .GetVisualAncestors().OfType<ToggleButton>().First();

        [AvaloniaFact]
        public void Show_TheItems_GivesOnePanelItemWithItsNameForEachItem()
        {
            var (manager, _, view) = Show(2);

            var items = Items(view);

            Assert.Equal(2, items.Count);
            Assert.Equal(manager.ManagerData.Items.Cast<IModulator>().Select(m => m.PrefabService.Name.Value), items.Select(i => i.Title));
        }

        [AvaloniaFact]
        public void Click_TheEye_WritesTheVisibilityOfTheItem()
        {
            var (manager, window, view) = Show(1);
            var modulator = manager.ManagerData.Items.Cast<IModulator>().Single();
            var before = modulator.PrefabService.Visibility.Value;

            PointerInput.Click(window, EyeOf(Items(view).Single()), MouseButton.Left);

            Assert.Equal(!before, modulator.PrefabService.Visibility.Value);
        }

        // Opens the menu of a card, as a click on its Menu button does. A menu that is still open closes first.
        private static MenuItem MenuRow(Window window, PanelItem item, string header)
        {
            foreach (var other in window.GetVisualDescendants().OfType<PanelItem>())
                ButtonWithIcon(other, "Menu").Flyout!.Hide();
            Dispatcher.UIThread.RunJobs();
            var menuButton = ButtonWithIcon(item, "Menu");
            PointerInput.Click(window, menuButton, MouseButton.Left);
            return ((MenuFlyout)menuButton.Flyout!).Items.OfType<MenuItem>().Single(row => Equals(row.Header, header));
        }

        private static Point NameOf(Window window, PanelItem item) =>
            item.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "dragCell").TranslatePoint(new Point(20, 13), window)!.Value;

        [AvaloniaFact]
        public void Click_RemoveInTheMenu_RemovesTheItemAsOneUndoStep()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(FFTModulator));
            blur.ModulatorManager.AddItem(typeof(FFTModulator));
            var manager = blur.ModulatorManager;
            var view = new Views.ModifierManager { DataContext = manager, Caption = "Add Modulator" };
            var window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var undo = provider.GetRequiredService<UndoManager>();
            undo.Clear();

            MenuRow(window, Items(view).First(), "Remove").Command!.Execute(Items(view).First().CommandParameter);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(manager.ManagerData.Items);
            Assert.Single(Items(view));

            undo.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, manager.ManagerData.Items.Count);
            Assert.False(undo.CanUndo);
        }

        [AvaloniaFact]
        public void Click_DuplicateAndMoveInTheMenu_DuplicateAndMoveTheItem()
        {
            var (manager, window, view) = Show(1);
            var first = manager.ManagerData.Items.Single();

            var duplicate = MenuRow(window, Items(view).Single(), "Duplicate");
            duplicate.Command!.Execute(duplicate.CommandParameter);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, manager.ManagerData.Items.Count);
            Assert.Same(first, manager.ManagerData.Items[0]);

            var down = MenuRow(window, Items(view).First(), "Move down");
            down.Command!.Execute(down.CommandParameter);
            Dispatcher.UIThread.RunJobs();
            Assert.Same(first, manager.ManagerData.Items[1]);

            var up = MenuRow(window, Items(view).Last(), "Move up");
            up.Command!.Execute(up.CommandParameter);
            Dispatcher.UIThread.RunJobs();
            Assert.Same(first, manager.ManagerData.Items[0]);
        }

        [AvaloniaFact]
        public void Drag_TheNamePastTheThreshold_MovesTheItemAndLeavesTheCardAsItWas()
        {
            var (manager, window, view) = Show(2);
            var first = manager.ManagerData.Items[0];
            var panels = Items(view);
            panels.ForEach(panel => panel.IsExpanded = false);
            Dispatcher.UIThread.RunJobs();
            var wasExpanded = panels[0].IsExpanded;
            var start = NameOf(window, panels[0]);
            var end = panels[1].TranslatePoint(new Point(20, panels[1].Bounds.Height - 2), window)!.Value;

            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            window.MouseMove(new Point(start.X, start.Y + 6), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            window.MouseUp(end, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(first, manager.ManagerData.Items[1]);
            Assert.Equal(wasExpanded, Items(view).Single(p => ReferenceEquals(p.DataContext, first)).IsExpanded);
        }

        [AvaloniaFact]
        public void Click_TheName_OpensAndClosesTheCardAndMovesNothing()
        {
            var (manager, window, view) = Show(2);
            var order = manager.ManagerData.Items.ToList();
            var panel = Items(view)[0];
            var wasExpanded = panel.IsExpanded;

            PointerInput.Click(window, NameOf(window, panel));

            Assert.Equal(!wasExpanded, panel.IsExpanded);
            Assert.Equal(order, manager.ManagerData.Items);
        }

        private static List<PanelItem> SelectedCards(Control view) => Items(view).Where(panel => panel.IsSelected).ToList();

        [AvaloniaFact]
        public void Click_TheNameOfACard_SelectsThatItemInTheManagerAndOpensTheCard()
        {
            var (manager, window, view) = Show(2);
            var first = manager.ManagerData.Items[0];
            var panel = Items(view).Single(p => ReferenceEquals(p.DataContext, first));
            var wasExpanded = panel.IsExpanded;
            Assert.NotSame(first, manager.SelectedItem);

            PointerInput.Click(window, NameOf(window, panel));

            Assert.Same(first, manager.SelectedItem);
            Assert.Same(first, view.GetVisualDescendants().OfType<ListPanelItem>().Single().SelectedItem);
            Assert.Equal(0, manager.ManagerData.SelectedIndex);
            Assert.Equal(new[] { panel }, SelectedCards(view));
            Assert.Equal(!wasExpanded, panel.IsExpanded);
        }

        [AvaloniaFact]
        public void SelectAtAndUndo_OnTheManager_MoveTheSelectedCard()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(FFTModulator));
            blur.ModulatorManager.AddItem(typeof(FFTModulator));
            var manager = blur.ModulatorManager;
            var view = new Views.ModifierManager { DataContext = manager, Caption = "Add Modulator" };
            var window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var undo = provider.GetRequiredService<UndoManager>();
            undo.Clear();
            PanelItem CardOf(int index) => Items(view).Single(p => ReferenceEquals(p.DataContext, manager.ManagerData.Items[index]));
            Assert.Equal(new[] { CardOf(1) }, SelectedCards(view));

            PointerInput.Click(window, NameOf(window, CardOf(0)));
            Assert.Equal(new[] { CardOf(0) }, SelectedCards(view));

            undo.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Same(manager.ManagerData.Items[1], manager.SelectedItem);
            Assert.Equal(new[] { CardOf(1) }, SelectedCards(view));
            Assert.False(undo.CanUndo);

            manager.ClearSelection();
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(SelectedCards(view));
        }

        [AvaloniaFact]
        public void SelectedItem_SetOnTheManager_OutlinesOnlyTheCardOfThatItem()
        {
            var (manager, _, view) = Show(3);
            var first = manager.ManagerData.Items[0];

            manager.SelectedItem = first;
            Dispatcher.UIThread.RunJobs();

            var card = Assert.Single(SelectedCards(view));
            Assert.Same(first, card.DataContext);
            Assert.True(card.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_SelectedOutline").IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void Click_TheMenuOrTheEyeOfACard_SelectsNothing()
        {
            var (manager, window, view) = Show(2);
            var first = manager.ManagerData.Items[0];
            var selected = manager.SelectedItem;
            var panel = Items(view).Single(p => ReferenceEquals(p.DataContext, first));

            PointerInput.Click(window, EyeOf(panel), MouseButton.Left);
            PointerInput.Click(window, ButtonWithIcon(panel, "Menu"), MouseButton.Left);

            Assert.Same(selected, manager.SelectedItem);
            Assert.NotSame(first, manager.SelectedItem);
            Assert.DoesNotContain(panel, SelectedCards(view));
        }

        [AvaloniaFact]
        public void OutlineBrush_OfTheList_IsTheOutlineOfEachCard()
        {
            var (_, _, view) = Show(2);

            view.OutlineBrush = Brushes.Crimson;
            Dispatcher.UIThread.RunJobs();

            Assert.All(Items(view), panel => Assert.Same(Brushes.Crimson, panel.OutlineBrush));
        }

        [AvaloniaFact]
        public void MouseMove_OverAPanel_HoversItsModulator()
        {
            var (manager, window, view) = Show(2);
            var panels = Items(view);
            var modulators = manager.ManagerData.Items.Cast<IModulator>().ToList();
            var second = panels[1];

            window.MouseMove(second.TranslatePoint(new Point(second.Bounds.Width / 2, second.Bounds.Height / 2), window)!.Value);
            Dispatcher.UIThread.RunJobs();

            Assert.False(modulators[0].IsHovered);
            Assert.True(modulators[1].IsHovered);
        }

        [AvaloniaFact]
        public void AFilterAddedToAComposition_IsOpenWhenItIsCreated_AndFollowsTheModel()
        {
            var composition = (Composition)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Composition));
            composition.TextureModifierManager.AddItem(typeof(Blur));
            var view = new Views.ModifierManager { DataContext = composition.TextureModifierManager, Caption = "Add Filter" };
            windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
            Dispatcher.UIThread.RunJobs();
            var filter = (Blur)composition.TextureModifierManager.ManagerData.Items.Single();
            var panel = Items(view).Single();

            Assert.True(filter.IsExpanded);
            Assert.True(panel.IsExpanded);

            panel.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(filter.IsExpanded);

            filter.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(panel.IsExpanded);
        }

        [AvaloniaFact]
        public void AModulator_IsOpenWhenItIsCreated_AndFollowsTheModel()
        {
            var (manager, _, view) = Show(1);
            var modulator = manager.ManagerData.Items.Cast<IModulator>().Single();
            var panel = Items(view).Single();

            Assert.True(modulator.IsExpanded);
            Assert.True(panel.IsExpanded);

            panel.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(modulator.IsExpanded);
        }

        [AvaloniaFact]
        public void ThePanelOfTheAddButton_GetsItsBindings_BeforeThePopupOpens()
        {
            var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
            var panel = new Button();
            panel.Bind(Button.CommandProperty, new Binding("AddItemCommand"));
            var view = new Views.ModifierManager { DataContext = blur.ModulatorManager, Caption = "Add Modulator", AddContent = panel };
            windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
            Dispatcher.UIThread.RunJobs();

            Assert.NotNull(panel.Command);
        }

        [AvaloniaFact]
        public void Click_TheAddButton_OpensThePopupThatHoldsThePanel()
        {
            var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
            var panel = new Button { Content = "the panel" };
            var view = new Views.ModifierManager { DataContext = blur.ModulatorManager, Caption = "Add Modulator", AddContent = panel };
            var window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var toggle = view.GetVisualDescendants().OfType<ToggleButton>().Single(t => Equals(t.Content, "Add Modulator"));
            var popup = view.GetVisualDescendants().OfType<Popup>().Single();
            Assert.False(popup.IsOpen);

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsOpen);
            Assert.Same(panel, ((ContentControl)((ContentControl)popup.Child!).Content!).Content);
        }
    }
}
