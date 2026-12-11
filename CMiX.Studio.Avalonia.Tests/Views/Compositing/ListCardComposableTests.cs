// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Drag;
using CMiX.UI.Positioning;
using CMiX.UI.Entries;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Compositing
{
    // The list of cards shows one card per layer, with the name of the layer as title and its Alpha as body.
    public class ListCardComposableTests : IDisposable
    {
        private readonly TestWindows windows = new();
        private UndoManager? undo;

        public void Dispose() => windows.Dispose();

        private (PrefabManager Layers, ListCardComposable View) Show(int count) => Show(count, out _);

        private (PrefabManager Layers, ListCardComposable View) Show(int count, out Window window)
        {
            var provider = TestServiceProviderFactory.Create();
            undo = provider.GetRequiredService<UndoManager>();
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var layers = ((Composition)compositions.SelectedItem).LayerManager;
            for (var i = 0; i < count; i++)
                layers.AddItem(typeof(Layer));

            var view = new ListCardComposable { ItemType = typeof(Layer), AddCaption = "Add Layer", DataContext = layers };
            window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return (layers, view);
        }

        private static List<Card> Cards(ListCardComposable view) =>
            view.GetVisualDescendants().OfType<Card>().ToList();

        private static Button AddButton(ListCardComposable view) =>
            view.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "addButton");

        [AvaloniaFact]
        public void Show_ACompositionWithThreeLayers_ShowsOneCardPerLayer()
        {
            var (layers, view) = Show(3);

            Assert.Equal(layers.ManagerData.Items.Count, Cards(view).Count);
        }

        [AvaloniaFact]
        public void Show_ACard_UsesTheCardTheme()
        {
            var (_, view) = Show(1);

            var theme = (ControlTheme)Application.Current!.FindResource("CardComposable")!;
            Assert.Same(theme, Cards(view).Single().Theme);
        }

        [AvaloniaFact]
        public void Show_ACard_ShowsTogglesComposableInTheSlot()
        {
            var (layers, view) = Show(1);
            var card = Cards(view).Single();

            var header = card.GetVisualDescendants().OfType<EntryContent>().Single(entry => entry.Name == "PART_Header");
            var toggles = Assert.IsType<TogglesComposable>(header.Toggles);

            Assert.True(toggles.IsEffectivelyVisible);
            Assert.Same(layers.ManagerData.Items.Single(), toggles.DataContext);
        }

        [AvaloniaFact]
        public void Show_EachCard_IsBoundToItsLayer()
        {
            var (layers, view) = Show(3);

            var cards = Cards(view);

            Assert.Equal(layers.ManagerData.Items.Cast<object>(), cards.Select(card => card.DataContext));
            Assert.Equal(layers.ManagerData.Items.Cast<Layer>().Select(layer => layer.Name.Value), cards.Select(card => card.Title));
        }

        [AvaloniaFact]
        public void Show_AListWithAnIcon_GivesEachCardHeaderTheKeyAndTheBrush()
        {
            var (_, view) = Show(2);
            var brush = new SolidColorBrush(Colors.Orange);

            view.IconKey = "LayerScene";
            view.IconBrush = brush;
            Dispatcher.UIThread.RunJobs();

            var cards = Cards(view);
            Assert.All(cards, card => Assert.Equal("LayerScene", card.IconKey));
            Assert.All(cards, card => Assert.Same(brush, card.IconBrush));
        }

        [AvaloniaFact]
        public void Show_TheBodyOfACard_IsTheSettingsOfItsLayer()
        {
            var (layers, view) = Show(1);
            var layer = (Layer)layers.ManagerData.Items.Single();

            var settings = Assert.IsType<SettingsComposable>(Cards(view).Single().Content);

            Assert.Same(layer, settings.DataContext);
            var alpha = settings.GetVisualDescendants().OfType<SliderCMiX>().Single(slider => slider.Caption == "Alpha");
            layer.Compositing.Opacity.Value = 0.25f;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0.25, alpha.Value, 3);
        }

        [AvaloniaFact]
        public void Show_TheList_HoldsAManagerReorderThatMovesItsItems()
        {
            var (layers, view) = Show(2);
            var first = layers.ManagerData.Items[0];

            var items = view.GetVisualDescendants().OfType<ItemsControl>().First();
            Assert.IsType<ManagerReorder>(ListBoxReorder.GetTarget(items)).Dropped(0, 2);

            Assert.Same(first, layers.ManagerData.Items[1]);
        }

        [AvaloniaFact]
        public void DragHandleIsPressed_OfACard_ReachesTheReorderTarget()
        {
            var (_, view) = Show(2);
            var items = view.GetVisualDescendants().OfType<ItemsControl>().First();
            var card = view.GetVisualDescendants().OfType<Card>().First();

            card.DragHandleIsPressed = true;

            Assert.True(ListBoxReorder.GetTarget(items).DragHandleIsPressed);
        }

        [AvaloniaFact]
        public void Click_TheAddButton_AddsALayer()
        {
            var (layers, view) = Show(1);
            var button = AddButton(view);

            Assert.Equal("Add Layer", ToolTip.GetTip(button));
            button.Command!.Execute(button.CommandParameter);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, layers.ManagerData.Items.Count);
            Assert.IsType<Layer>(layers.ManagerData.Items[1]);
            Assert.Equal(2, Cards(view).Count);
        }

        [AvaloniaFact]
        public void Click_TheHeaderOfACard_SelectsItsLayer()
        {
            var (layers, view) = Show(2, out var window);
            var card = Cards(view)[1];
            var name = card.GetVisualDescendants().OfType<TextBoxEditable>().First();

            var point = name.TranslatePoint(new Point(2, 2), window)!.Value;
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(layers.ManagerData.Items[1], layers.SelectedItem);
            Assert.Contains(":selected", card.Classes);
        }

        [AvaloniaFact]
        public void Click_TheHeaderOfACard_FillsItsHeaderWithTheSelectedFill()
        {
            var (_, view) = Show(2, out var window);
            var cards = Cards(view);
            var name = cards[1].GetVisualDescendants().OfType<TextBoxEditable>().First();
            var point = name.TranslatePoint(new Point(2, 2), window)!.Value;
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            window.MouseMove(new Point(395, 595));
            Dispatcher.UIThread.RunJobs();

            Color Fill(Card card) => Assert.IsAssignableFrom<ISolidColorBrush>(
                card.GetVisualDescendants().OfType<BorderPositioned>().Single(part => part.Name == "mainBorder").Background).Color;

            Assert.Equal(((ISolidColorBrush)Application.Current!.FindResource("EntrySelectedBrush")!).Color, Fill(cards[1]));
            Assert.Equal(Colors.Transparent, Fill(cards[0]));
        }

        [AvaloniaFact]
        public void RightClick_ACard_OpensTheEntryMenu()
        {
            var (_, view) = Show(1);
            var card = Cards(view).Single();

            card.RaiseEvent(new ContextRequestedEventArgs { Source = card });
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(card.ContextMenu!.Items.OfType<MenuItem>(), entry => Equals(entry.Header, "Duplicate"));
        }

        // Presses the name of the first card and moves the pointer onto the lower half of the last card.
        private static Point DragFirstCardUnderLast(Window window, ListCardComposable view)
        {
            var cards = Cards(view);
            var name = cards[0].GetVisualDescendants().OfType<TextBoxEditable>().First();
            var last = cards[^1];
            var press = name.TranslatePoint(new Point(2, 2), window)!.Value;
            var under = last.TranslatePoint(new Point(last.Bounds.Width / 2, last.Bounds.Height - 2), window)!.Value;

            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            window.MouseMove(press);
            window.MouseDown(press, MouseButton.Left);
            window.MouseMove(new Point(press.X, press.Y + 20), RawInputModifiers.LeftMouseButton);
            window.MouseMove(under, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            return under;
        }

        [AvaloniaFact]
        public void Drop_TheFirstCardUnderTheLast_MovesItsLayerAsOneUndoStep()
        {
            var (layers, view) = Show(3, out var window);
            var first = layers.ManagerData.Items[0];
            var steps = undo!.StepCount;

            var under = DragFirstCardUnderLast(window, view);
            window.MouseUp(under, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(first, layers.ManagerData.Items[2]);
            Assert.Equal(steps + 1, undo.StepCount);
        }

        [AvaloniaFact]
        public void Escape_DuringACardDrag_MovesNothingAndAddsNoUndoStep()
        {
            var (layers, view) = Show(3, out var window);
            var order = layers.ManagerData.Items.ToList();
            var steps = undo!.StepCount;

            var under = DragFirstCardUnderLast(window, view);
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.LeftMouseButton);
            window.MouseUp(under, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(order, layers.ManagerData.Items);
            Assert.Equal(steps, undo.StepCount);
        }

        [AvaloniaFact]
        public void RightPress_DuringACardDrag_MovesNothingAndOpensNoEntryMenu()
        {
            var (layers, view) = Show(3, out var window);
            var order = layers.ManagerData.Items.ToList();
            var steps = undo!.StepCount;

            var under = DragFirstCardUnderLast(window, view);
            window.MouseDown(under, MouseButton.Right);
            window.MouseUp(under, MouseButton.Right);
            window.MouseUp(under, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(order, layers.ManagerData.Items);
            Assert.Equal(steps, undo.StepCount);
            Assert.All(Cards(view), card => Assert.NotEqual(true, card.ContextMenu?.IsOpen));
        }

        // The layers in a window with the shortcuts of the Studio.
        private (PrefabManager Layers, ListCardComposable View) ShowWithKeys(int count, out Window window)
        {
            var (layers, view) = Show(count, out window);
            CMiX.Studio.Avalonia.Views.Windows.WindowContext.SetContext(window, TestServiceProviderFactory.Create().GetRequiredService<CMiX.Studio.Avalonia.Views.Windows.WindowContext>());
            Dispatcher.UIThread.RunJobs();
            return (layers, view);
        }

        // A click on the name of the card gives its header the focus.
        private static void FocusCard(Window window, Card card)
        {
            var point = card.GetVisualDescendants().OfType<TextBoxEditable>().First().TranslatePoint(new Point(2, 2), window)!.Value;
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void CtrlR_OnAFocusedLayerCard_StartsItsRename()
        {
            var (_, view) = ShowWithKeys(2, out var window);
            var card = Cards(view)[1];
            FocusCard(window, card);

            window.Press(PhysicalKey.R, RawInputModifiers.Control);

            Assert.True(card.GetVisualDescendants().OfType<TextBoxEditable>().First().IsEditing);
        }

        [AvaloniaFact]
        public void Delete_DuringTheRenameOfALayerCard_RemovesNothing()
        {
            var (layers, view) = ShowWithKeys(2, out var window);
            var card = Cards(view)[0];
            FocusCard(window, card);
            window.Press(PhysicalKey.R, RawInputModifiers.Control);
            Assert.True(card.GetVisualDescendants().OfType<TextBoxEditable>().First().IsEditing);

            window.Press(PhysicalKey.Delete);

            Assert.Equal(2, layers.ManagerData.Items.Count);
        }

        [AvaloniaFact]
        public void Delete_DuringACardDrag_RemovesNothing()
        {
            var (layers, view) = ShowWithKeys(3, out var window);
            var order = layers.ManagerData.Items.ToList();

            var under = DragFirstCardUnderLast(window, view);
            window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(3, layers.ManagerData.Items.Count);
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.LeftMouseButton);
            window.MouseUp(under, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(order, layers.ManagerData.Items);
        }

        [AvaloniaFact]
        public void ShiftA_OnAFocusedLayerCard_AddsALayer()
        {
            var (layers, view) = ShowWithKeys(1, out var window);
            FocusCard(window, Cards(view)[0]);

            window.Press(PhysicalKey.A, RawInputModifiers.Shift);

            Assert.Equal(2, layers.ManagerData.Items.Count);
            Assert.IsType<Layer>(layers.ManagerData.Items[1]);
        }
    }
}
