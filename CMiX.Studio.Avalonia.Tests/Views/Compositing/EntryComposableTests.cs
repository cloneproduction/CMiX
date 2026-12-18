// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Color = Avalonia.Media.Color;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Compositing
{
    // An entry of the layer and composition list has the same colors as every other entry of a list.
    // A double click on the text of the name renames it. A double click on the rest of the entry does nothing.
    // A right click on an entry selects it and opens its menu, as in the outliner of Blender. The menu acts on the entry that owns it.
    public class EntryComposableTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static Color Brush(string key) => ((ISolidColorBrush)Application.Current!.FindResource(key)!).Color;

        private ListBoxItem FirstEntry()
        {
            var list = new ListBox
            {
                Theme = (ControlTheme)Application.Current!.FindResource("ListBoxComposable")!,
                ItemsSource = new[] { "One", "Two" },
                ItemTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = text })
            };
            windows.Add(new Window { Content = list, Width = 300, Height = 300 }).Show();
            Dispatcher.UIThread.RunJobs();
            return list.GetVisualDescendants().OfType<ListBoxItem>().First();
        }

        private static Color? Background(ListBoxItem entry) =>
            (entry.GetVisualDescendants().OfType<Border>().First(border => border.Name == "Bd").Background as ISolidColorBrush)?.Color;

        private static void Pointer(ListBoxItem entry, bool over)
        {
            ((IPseudoClasses)entry.Classes).Set(":pointerover", over);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Pointer_OverAnEntry_MakesItGrey()
        {
            var entry = FirstEntry();

            Pointer(entry, true);

            Assert.Equal(Brush("EntryHoverBrush"), Background(entry));
        }

        [AvaloniaFact]
        public void Select_AnEntry_GivesItTheSelectedSurface()
        {
            var entry = FirstEntry();

            entry.IsSelected = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Brush("SurfaceSelectedBrush"), Background(entry));
        }

        [AvaloniaFact]
        public void Pointer_OverASelectedEntry_KeepsTheSelectedSurface()
        {
            var entry = FirstEntry();

            entry.IsSelected = true;
            Pointer(entry, true);

            Assert.Equal(Brush("SurfaceSelectedBrush"), Background(entry));
        }

        private static Color DrawnTextOf(EntryComposable entry) =>
            ((ISolidColorBrush)entry.GetVisualDescendants().OfType<TextBlockHighlighted>().Single().Foreground!).Color;

        // The name of a composition in the Composition tab has the text colors of an entry of the tree.
        [AvaloniaFact]
        public void Show_ANameInTheCompositionList_HasTheTextColorsOfTheTree()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var compositions = viewModel.Project.CompositionManager;
            compositions.AddItem(typeof(Composition));
            compositions.ClearSelection();
            TestServiceProviderFactory.SelectMainTab(window, "Composition");
            var entry = window.GetVisualDescendants().OfType<EntryComposable>().Single();
            var item = entry.FindAncestorOfType<ListBoxItem>()!;

            var rest = DrawnTextOf(entry);
            Pointer(item, true);
            var hover = DrawnTextOf(entry);
            Pointer(item, false);
            compositions.SelectAt(0);
            TestServiceProviderFactory.Pump();

            Assert.Equal(Brush("TextQuietBrush"), rest);
            Assert.Equal(Brush("ForegroundBrush"), hover);
            Assert.Equal(Brush("ActiveForegroundBrush"), DrawnTextOf(entry));
        }

        [AvaloniaFact]
        public void Show_AHiddenCompositionInTheCompositionList_MutesItsName()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var compositions = viewModel.Project.CompositionManager;
            compositions.AddItem(typeof(Composition));
            TestServiceProviderFactory.SelectMainTab(window, "Composition");
            var entry = window.GetVisualDescendants().OfType<EntryComposable>().Single();

            ((Composition)compositions.ManagerData.Items[0]).Hidden.Value = true;
            TestServiceProviderFactory.Pump();

            Assert.Equal(Brush("TextMutedBrush"), DrawnTextOf(entry));
        }

        private (Window Window, TextBoxEditable Name) ShowName()
        {
            var layer = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Layer));
            var entry = new CMiX.Studio.Avalonia.Views.Compositing.EntryComposable { DataContext = layer };
            var window = windows.Add(new Window { Content = entry, Width = 400, Height = 60 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return (window, entry.GetVisualDescendants().OfType<TextBoxEditable>().First());
        }

        private (EntryComposable Entry, AppIcon Icon, TextBoxEditable Name) ShowIcon(Action<EntryComposable> set)
        {
            var layer = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Layer));
            var entry = new CMiX.Studio.Avalonia.Views.Compositing.EntryComposable { DataContext = layer };
            set(entry);
            windows.Add(new Window { Content = entry, Width = 400, Height = 60 }).Show();
            Dispatcher.UIThread.RunJobs();
            var icon = entry.GetVisualDescendants().OfType<AppIcon>().Single(found => found.Name == "PART_KindIcon");
            return (entry, icon, entry.GetVisualDescendants().OfType<TextBoxEditable>().First());
        }

        [AvaloniaFact]
        public void Show_AnEntryWithoutIconKey_HidesTheIconAndTakesItsGap()
        {
            var (entry, icon, name) = ShowIcon(_ => { });

            Assert.False(icon.IsEffectivelyVisible);
            Assert.Equal(((Thickness)Application.Current!.FindResource("PaddingContent")!).Left, name.TranslatePoint(new Point(0, 0), entry)!.Value.X);
        }

        // The icon is the first part of the box, SpacingContent before the name.
        [AvaloniaFact]
        public void Show_AnEntryWithIconKey_ShowsTheKeyAndTheBrushBeforeTheName()
        {
            var brush = new SolidColorBrush(Colors.Orange);
            var (entry, icon, name) = ShowIcon(set => { set.IconKey = "LayerScene"; set.IconBrush = brush; });

            Assert.True(icon.IsVisible);
            Assert.Equal("LayerScene", icon.IconKey);
            Assert.Same(brush, icon.Foreground);
            var padding = (Thickness)Application.Current!.FindResource("PaddingContent")!;
            var gap = (double)Application.Current!.FindResource("SpacingContent")!;
            Assert.Equal(padding.Left, icon.TranslatePoint(new Point(0, 0), entry)!.Value.X, 3);
            Assert.Equal(icon.TranslatePoint(new Point(icon.Bounds.Width, 0), entry)!.Value.X + gap, name.TranslatePoint(new Point(0, 0), entry)!.Value.X, 3);
        }

        [AvaloniaFact]
        public void Press_OnAToggle_DoesNotStartTheDrag()
        {
            var (entry, _, name) = ShowIcon(_ => { });
            var window = (Window)TopLevel.GetTopLevel(entry)!;
            var toggle = entry.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.IsEffectivelyVisible);

            window.MouseDown(toggle.TranslatePoint(new Point(toggle.Bounds.Width / 2, toggle.Bounds.Height / 2), window)!.Value, MouseButton.Left);
            Assert.False(entry.DragHandleIsPressed);

            window.MouseUp(toggle.TranslatePoint(new Point(toggle.Bounds.Width / 2, toggle.Bounds.Height / 2), window)!.Value, MouseButton.Left);
            window.MouseDown(name.TranslatePoint(new Point(name.Bounds.Width - 2, name.Bounds.Height / 2), window)!.Value, MouseButton.Left);
            Assert.True(entry.DragHandleIsPressed);
        }

        private static bool IsRenaming(TextBoxEditable name) => name.GetVisualDescendants().OfType<TextBox>().Any(input => input.IsVisible);

        private static void DoubleClick(Window window, Point point)
        {
            window.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void DoubleClick_OnTheTextOfTheName_StartsTheRename()
        {
            var (window, name) = ShowName();
            var text = name.GetVisualDescendants().OfType<TextBlock>().First(block => block.Name == "textDisplay");

            DoubleClick(window, text.TranslatePoint(new Point(text.Bounds.Width / 2, text.Bounds.Height / 2), window)!.Value);

            Assert.True(IsRenaming(name));
        }

        [AvaloniaFact]
        public void DoubleClick_AwayFromTheText_DoesNothing()
        {
            var (window, name) = ShowName();

            DoubleClick(window, name.TranslatePoint(new Point(name.Bounds.Width - 12, name.Bounds.Height / 2), window)!.Value);

            Assert.False(IsRenaming(name));
        }

        private sealed class Scene
        {
            public Window Window { get; init; } = null!;
            public PrefabManager Layers { get; init; } = null!;
            public ListBox List { get; init; } = null!;
            public List<EntryComposable> Entries { get; init; } = null!;
            public UndoManager Undo { get; init; } = null!;

            public int UndoSteps => UndoCounts.StepsOf(Undo);

            public bool AMenuIsOpen => Entries.Any(entry => entry.ContextMenu?.IsOpen == true);

            public void RightDown(int entry)
            {
                var point = Window.CenterOf(Entries[entry]);
                Window.MouseMove(point);
                Dispatcher.UIThread.RunJobs();
                Window.MouseDown(point, MouseButton.Right);
                Dispatcher.UIThread.RunJobs();
            }

            public void RightUp(int entry)
            {
                Window.MouseUp(Window.CenterOf(Entries[entry]), MouseButton.Right);
                Dispatcher.UIThread.RunJobs();
            }
        }

        private Scene ShowForRightClick()
        {
            var provider = TestServiceProviderFactory.Create();
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var layers = ((Composition)compositions.SelectedItem).LayerManager;
            for (var i = 0; i < 3; i++)
                layers.AddItem(typeof(Layer));

            var view = new ListComposable { ItemType = typeof(Layer), DataContext = layers };
            var window = windows.Add(new Window { Content = view, Width = 400, Height = 300 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var undo = provider.GetRequiredService<UndoManager>();
            undo.Clear();
            return new Scene
            {
                Window = window,
                Layers = layers,
                List = view.GetVisualDescendants().OfType<ListBox>().First(),
                Entries = view.GetVisualDescendants().OfType<EntryComposable>().ToList(),
                Undo = undo
            };
        }

        [AvaloniaFact]
        public void RightClick_AnUnselectedEntry_SelectsItAndOpensTheMenuOnThePress()
        {
            var screen = ShowForRightClick();
            Assert.Equal(2, screen.Layers.ManagerData.SelectedIndex);

            screen.RightDown(0);

            Assert.Equal(0, screen.Layers.ManagerData.SelectedIndex);
            Assert.Equal(0, screen.List.SelectedIndex);
            Assert.True(screen.Entries[0].ContextMenu!.IsOpen);

            screen.RightUp(0);

            Assert.True(screen.Entries[0].ContextMenu!.IsOpen);
            Assert.Equal(0, screen.Layers.ManagerData.SelectedIndex);
        }

        [AvaloniaFact]
        public void RightClick_AnUnselectedEntry_IsOneUndoStepLikeALeftClick()
        {
            var screen = ShowForRightClick();

            screen.RightDown(0);
            screen.RightUp(0);

            Assert.Equal(1, screen.UndoSteps);
        }

        [AvaloniaFact]
        public void RightClick_TheSelectedEntry_KeepsTheSelectionAndAddsNoUndoStep()
        {
            var screen = ShowForRightClick();

            screen.RightDown(2);
            screen.RightUp(2);

            Assert.Equal(2, screen.Layers.ManagerData.SelectedIndex);
            Assert.Equal(0, screen.UndoSteps);
            Assert.True(screen.Entries[2].ContextMenu!.IsOpen);
        }

        private (PrefabManager Manager, List<EntryComposable> Entries, Window Window) ShowEntries(int layerCount = 3)
        {
            var provider = TestServiceProviderFactory.Create();
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var manager = ((Composition)compositions.SelectedItem).LayerManager;
            for (var i = 0; i < layerCount; i++)
                manager.AddItem(typeof(Layer));

            var view = new ListComposable { ItemType = typeof(Layer), DataContext = manager };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 800 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            return (manager, view.GetVisualDescendants().OfType<EntryComposable>().ToList(), window);
        }

        private static MenuItem Entry(EntryComposable item, string header) =>
            item.ContextMenu!.Items.OfType<MenuItem>().Single(entry => Equals(entry.Header, header));

        // The right click of a user raises ContextRequested on the entry.
        private static void OpenMenu(EntryComposable item)
        {
            item.RaiseEvent(new ContextRequestedEventArgs { Source = item });
            Dispatcher.UIThread.RunJobs();
        }

        private static void Click(EntryComposable item, string header)
        {
            OpenMenu(item);
            Entry(item, header).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Menu_OfAnItem_HasItsNameAsTitleAndListsTheEntries()
        {
            var (manager, entries, _) = ShowEntries(1);
            var name = ((Layer)manager.ManagerData.Items[0]).Name.Value;

            OpenMenu(entries[0]);
            var headers = entries[0].ContextMenu!.Items.OfType<MenuItem>().Select(entry => entry.Header).ToList();

            Assert.Equal(name, PopupTitle.GetText(entries[0].ContextMenu!));
            Assert.Equal(
                new object[] { "Duplicate", "Rename", "-", "Move Up", "Move Down", "Move to Top", "Move to Bottom", "-", "Delete" },
                headers);
        }

        [AvaloniaFact]
        public void Open_TheMenu_UsesTheSharedPopupTheme()
        {
            var (_, entries, _) = ShowEntries(1);

            OpenMenu(entries[0]);

            MenuLook.AssertHasTheCMiXLook(entries[0].ContextMenu!);
        }

        [AvaloniaFact]
        public void Rename_AnItem_ChangesTheTitleOfTheMenu()
        {
            var (manager, entries, _) = ShowEntries(1);
            ((Layer)manager.ManagerData.Items[0]).Name.Value = "Hero";

            OpenMenu(entries[0]);

            Assert.Equal("Hero", PopupTitle.GetText(entries[0].ContextMenu!));
        }

        [AvaloniaFact]
        public void Open_TheMenu_PutsDuplicateThenTheEntryUsedLastUnderThePointer()
        {
            var (_, entries, _) = ShowEntries();
            OpenMenu(entries[0]);
            Assert.True(MenuAnchor.GetIsAnchor(Entry(entries[0], "Duplicate")));

            Click(entries[0], "Move to Bottom");
            OpenMenu(entries[1]);

            Assert.True(MenuAnchor.GetIsAnchor(Entry(entries[1], "Move to Bottom")));
            Assert.False(MenuAnchor.GetIsAnchor(Entry(entries[1], "Duplicate")));
        }

        [AvaloniaFact]
        public void Duplicate_OnAnEntryThatIsNotSelected_CopiesThatEntry()
        {
            var (manager, entries, _) = ShowEntries();
            var first = manager.ManagerData.Items[0];
            manager.SelectAt(2);

            Click(entries[0], "Duplicate");

            Assert.Equal(4, manager.ManagerData.Items.Count);
            Assert.Same(first, manager.ManagerData.Items[0]);
            Assert.NotEqual(first.ID, manager.ManagerData.Items[1].ID);
        }

        [AvaloniaFact]
        public void Remove_OnAnEntry_RemovesThatEntry()
        {
            var (manager, entries, _) = ShowEntries();
            var items = manager.ManagerData.Items.ToList();

            Click(entries[1], "Delete");

            Assert.Equal(new[] { items[0], items[2] }, manager.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Move_Entries_MoveTheItemAndStopAtTheEdges()
        {
            var (manager, entries, _) = ShowEntries();
            var items = manager.ManagerData.Items.ToList();

            OpenMenu(entries[0]);
            Assert.False(Entry(entries[0], "Move Up").IsEffectivelyEnabled);
            Assert.False(Entry(entries[0], "Move to Top").IsEffectivelyEnabled);
            Assert.True(Entry(entries[0], "Move Down").IsEffectivelyEnabled);
            entries[0].ContextMenu!.Close();

            OpenMenu(entries[2]);
            Assert.False(Entry(entries[2], "Move Down").IsEffectivelyEnabled);
            Assert.False(Entry(entries[2], "Move to Bottom").IsEffectivelyEnabled);
            entries[2].ContextMenu!.Close();

            Click(entries[0], "Move to Bottom");
            Assert.Equal(new[] { items[1], items[2], items[0] }, manager.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Rename_FromTheMenu_StartsTheEditModeOfTheNameBox()
        {
            var (_, entries, _) = ShowEntries(1);

            Click(entries[0], "Rename");

            Assert.True(entries[0].GetVisualDescendants().OfType<TextBoxEditable>().Single().IsEditing);
        }

        [AvaloniaFact]
        public void Move_OverTheEmptyAreaOfAnEntry_ShowsSelectMoveAndMenu()
        {
            var screen = ShowForRightClick();
            var entry = screen.Entries[0];

            screen.Window.MouseMove(entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), screen.Window)!.Value);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { "select", "move", "menu" }, KeyHintPointer.GetContent(screen.Window)!.Hints.Select(hint => hint.Words));
        }

        [AvaloniaFact]
        public void Move_OverTheNameOfAnEntry_ShowsSelectMoveRenameAndMenu()
        {
            var screen = ShowForRightClick();
            var name = screen.Entries[0].GetVisualDescendants().OfType<TextBlock>().First(text => text.Name == "textDisplay");

            screen.Window.MouseMove(name.TranslatePoint(new Point(2, name.Bounds.Height / 2), screen.Window)!.Value);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { "select", "move", "rename", "menu" }, KeyHintPointer.GetContent(screen.Window)!.Hints.Select(hint => hint.Words));
        }

        [AvaloniaFact]
        public void Move_OverTheSoloToggleOfAnEntry_ShowsItsOwnHint()
        {
            var screen = ShowForRightClick();
            var solo = screen.Entries[0].GetVisualDescendants().OfType<ToggleButton>().Single(toggle => toggle.Name == "soloToggle");

            screen.Window.MouseMove(solo.TranslatePoint(new Point(solo.Bounds.Width / 2, solo.Bounds.Height / 2), screen.Window)!.Value);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(TogglesComposable.SoloHints, KeyHintPointer.GetContent(screen.Window)?.Hints);
        }
    }
}
