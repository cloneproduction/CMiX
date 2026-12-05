using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Prefabs;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using Composition = CMiX.Core.Compositing.Composition;
using Entity = CMiX.Core.Compositing.Entity;
using Layer = CMiX.Core.Compositing.Layer;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;
using Project = CMiX.Core.Compositing.Project;

namespace CMiX.Studio.Avalonia.Tests.Tree.Views
{
    // The toolbar over the tree: add, duplicate, move up, move down and remove, for the selected node.
    // A button that has nothing to do for the selected node is disabled.
    public class ToolbarProjectTreeTests : IDisposable
    {
        private readonly List<Window> windows = new();

        public void Dispose()
        {
            foreach (var window in windows)
            {
                foreach (var view in window.GetVisualDescendants().OfType<PanelProjectTree>())
                    view.MenuAddPanel.Close();

                foreach (var button in window.GetVisualDescendants().OfType<Button>())
                    button.ContextMenu?.Close();

                window.Close();
            }
        }

        // The toolbar on screen.
        private sealed class Shown
        {
            public Window Window { get; init; } = null!;
            public PanelProjectTree View { get; init; } = null!;
            public Scene Scene { get; init; } = null!;

            public Button ButtonOf(string name) => View.GetVisualDescendants().OfType<Button>().First(button => button.Name == name);

            public ToolbarProjectTree Toolbar => View.GetVisualDescendants().OfType<ToolbarProjectTree>().First();
            public PanelAdd Panel => View.MenuAddPanel;

            // The headers of the groups in the panel of the Add button that have an entry the target can take.
            public string[] GroupHeaders() => Panel.List.Groups!.Where(group => group.HasEnabledItems).Select(group => group.Header).ToArray();

            // The box of the card of the panel, in the window.
            public Rect CardBox()
            {
                var box = Panel.Card.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Surface");
                return new Rect(box.TranslatePoint(default, Window)!.Value, box.Bounds.Size);
            }

            // A click on an entry of the panel.
            public void PickEntry(string text)
            {
                Window.UpdateLayout();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                Dispatcher.UIThread.RunJobs();
                // A header can have the same text as its only entry, such as Layer, so the entry is the first one that is not a header.
                var texts = Panel.List.VisibleTexts;
                var entry = Panel.List.EntryVisuals.Where((visual, index) => !visual.Classes.Contains("header") && texts[index] == text).First();
                // Every group is open, so the list can be longer than the panel: the entry scrolls into view first.
                entry.BringIntoView();
                Window.UpdateLayout();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                var point = entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), Window)!.Value;
                Window.MouseMove(point);
                Dispatcher.UIThread.RunJobs();
                Window.MouseDown(point, MouseButton.Left);
                Window.MouseUp(point, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
            }

            public void Click(Control control) => Window.Click(control);
        }

        private Shown Show(double leftRoom = 0, double topRoom = 0, double height = 900)
        {
            var scene = CreateScene();
            var view = new PanelProjectTree { DataContext = scene.Tree, Margin = new Thickness(leftRoom, topRoom, 0, 0) };
            var window = new Window { Content = view, Width = 400, Height = height };
            window.Show();
            windows.Add(window);
            Dispatcher.UIThread.RunJobs();
            return new Shown { Window = window, View = view, Scene = scene };
        }

        [AvaloniaFact]
        public void Show_TheToolbar_IsOverTheTreeWithFiveButtons()
        {
            var screen = Show();
            var tree = screen.View.Scroller;
            var buttons = new[] { "addButton", "duplicateButton", "moveUpButton", "moveDownButton", "removeButton" }.Select(screen.ButtonOf).ToList();
            var height = Convert.ToDouble(Application.Current!.FindResource("ControlHeightMD"));

            Assert.All(buttons, button => Assert.Equal(height, button.Bounds.Height));
            var treeTop = tree.TranslatePoint(new Point(0, 0), screen.Window)!.Value.Y;
            Assert.All(buttons, button => Assert.True(button.TranslatePoint(new Point(0, button.Bounds.Height), screen.Window)!.Value.Y <= treeTop + 1));
        }

        [AvaloniaFact]
        public void Show_ANodeWithNothingToDo_DisablesTheButtons()
        {
            var screen = Show();
            var entityParent = screen.Scene.LayerOfA(0);
            entityParent.ModelEntityManager.AddItem(typeof(Entity));
            Dispatcher.UIThread.RunJobs();

            screen.Scene.Tree.SelectedNode = screen.Scene.Group<EntitiesGroup>(0).Children[0];
            // A composition can be added whatever is selected, so Add is never disabled.
            Assert.True(screen.ButtonOf("addButton").IsEffectivelyEnabled);
            Assert.True(screen.ButtonOf("duplicateButton").IsEffectivelyEnabled);
            Assert.False(screen.ButtonOf("moveUpButton").IsEffectivelyEnabled);

            screen.Scene.Tree.SelectedNode = screen.Scene.Group<EntitiesGroup>(0);
            Assert.True(screen.ButtonOf("addButton").IsEffectivelyEnabled);
            Assert.False(screen.ButtonOf("duplicateButton").IsEffectivelyEnabled);
            Assert.False(screen.ButtonOf("removeButton").IsEffectivelyEnabled);
        }

        [AvaloniaFact]
        public void Click_AddWithACompositionSelected_OpensAPanelWithLayerAndTheProject()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.Tree.CompositionNodes()[1];

            screen.Click(screen.ButtonOf("addButton"));

            Assert.True(screen.Panel.IsOpen);
            Assert.Equal(new[] { "Layer", "Filter", "Modifier", "Project" }, screen.GroupHeaders());
            Assert.Equal(PanelAdd.Title, screen.Panel.ShownTitle);
            Assert.Equal(1, screen.Scene.B.LayerManager.ManagerData.Items.Count);
            Assert.Equal(2, screen.Scene.Project.CompositionManager.ManagerData.Items.Count);

            screen.PickEntry("Composition");

            Assert.Equal(3, screen.Scene.Project.CompositionManager.ManagerData.Items.Count);
            Assert.Equal(1, screen.Scene.B.LayerManager.ManagerData.Items.Count);
        }

        [AvaloniaFact]
        public void Click_TheLayerEntry_AddsALayerToTheSelectedComposition()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.Tree.CompositionNodes()[1];
            screen.Click(screen.ButtonOf("addButton"));

            screen.PickEntry("Layer");

            Assert.Equal(2, screen.Scene.B.LayerManager.ManagerData.Items.Count);
            Assert.Equal(2, screen.Scene.Project.CompositionManager.ManagerData.Items.Count);
        }

        [AvaloniaFact]
        public void Click_AddWithAnEntitySelected_EnablesTheEntityGroupsAndTheProject()
        {
            var screen = Show();
            screen.Scene.LayerOfA(0).ModelEntityManager.AddItem(typeof(Entity));
            Dispatcher.UIThread.RunJobs();
            screen.Scene.Tree.SelectedNode = screen.Scene.Group<EntitiesGroup>(0).Children[0];

            screen.Click(screen.ButtonOf("addButton"));

            Assert.True(screen.Panel.IsOpen);
            Assert.Equal(new[] { "Texture", "Modifier", "Project" }, screen.GroupHeaders());
            Assert.Equal(2, screen.Scene.Project.CompositionManager.ManagerData.Items.Count);
        }

        [AvaloniaFact]
        public void Click_AddWithACamerasGroupSelected_OpensAPanelThatAddsACamera()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.Group<CamerasGroup>(0);

            screen.Click(screen.ButtonOf("addButton"));
            screen.PickEntry("Camera");

            Assert.IsType<Camera>(Assert.Single(screen.Scene.LayerOfA(0).CameraManager.ManagerData.Items));
        }

        [AvaloniaFact]
        public void Click_AddWithALayerSelected_OpensAPanelOfContentFilterModifierAndTheProject()
        {
            var screen = Show();
            var layer = screen.Scene.LayerNodeOfA(0);
            screen.Scene.Tree.SelectedNode = layer;

            screen.Click(screen.ButtonOf("addButton"));

            Assert.True(screen.Panel.IsOpen);
            Assert.Equal(new[] { "Content", "Filter", "Modifier", "Project" }, screen.GroupHeaders());
            Assert.Equal(PanelAdd.Title, screen.Panel.ShownTitle);
            Assert.Equal(new[] { "Entity", "Fullscreen Quad", "Text", "Camera", "Light" }, screen.Panel.List.Groups!.Single(group => group.Header == "Content").Items.Where(item => item.IsEnabled).Select(item => item.Text));
            Assert.Empty(screen.Scene.LayerOfA(0).ModelEntityManager.ManagerData.Items);
        }

        private const double ScreenHeight = 1280;

        private static double Stitched => Convert.ToDouble(Application.Current!.FindResource("SpacingStitched"));

        private static void ClickAdd(Shown screen, bool fromTheKeyboard)
        {
            var button = screen.ButtonOf("addButton");
            screen.Window.UpdateLayout();
            if (fromTheKeyboard)
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            else
                screen.Click(button);

            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }

        // A click with the pointer or from the keyboard opens the one Add panel of the tree, joined under the button, with no tip.
        [AvaloniaTheory]
        [InlineData(false)]
        [InlineData(true)]
        public void Click_Add_OpensTheAddPanelOfTheTreeUnderTheButton(bool fromTheKeyboard)
        {
            var screen = Show(leftRoom: 150);
            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);
            var button = screen.ButtonOf("addButton");

            ClickAdd(screen, fromTheKeyboard);

            var origin = button.TranslatePoint(new Point(0, 0), screen.Window)!.Value;
            var box = screen.CardBox();
            Assert.Same(screen.View.Context.PanelAdd, screen.Toolbar.Panel);
            Assert.True(screen.Panel.IsOpen);
            Assert.True(screen.View.Context.IsMenuOpen);
            Assert.Equal(PanelAdd.Title, screen.Panel.ShownTitle);
            Assert.Equal(origin.X, box.X, 0.51);
            Assert.Equal(origin.Y + button.Bounds.Height + Stitched, box.Y, 0.51);
            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(screen.Panel.Card));
            Assert.False(screen.Panel.Card.ShowsTip);
        }

        private static Control PartOf(PanelAdd panel, string name) =>
            panel.List.GetVisualDescendants().OfType<Control>().First(control => control.Name == name);

        // A key goes to the focused element of the panel, as the keyboard sends it.
        private static void KeyOnPanelFocus(PanelAdd panel, RoutedEventArgs e)
        {
            var focused = TopLevel.GetTopLevel(panel.List)!.FocusManager!.GetFocusedElement() as Interactive;
            Assert.NotNull(focused);
            focused!.RaiseEvent(e);
            Dispatcher.UIThread.RunJobs();
        }

        private static void PressOnPanelFocus(PanelAdd panel, Key key) =>
            KeyOnPanelFocus(panel, new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });

        // The + opens the panel with no search field, as the Add menu in the header of the Blender 3D view. The entries start under the title.
        [AvaloniaFact]
        public void Click_Add_ShowsNoSearchFieldAndTheEntriesUnderTheTitle()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);

            ClickAdd(screen, fromTheKeyboard: false);

            var list = screen.Panel.List;
            var listTop = list.TranslatePoint(default, screen.Window)!.Value.Y;
            Assert.True(screen.Panel.IsOpen);
            Assert.False(list.FindControl<Control>("PART_Search")!.IsVisible);
            Assert.Equal(listTop, PartOf(screen.Panel, "PART_Scroll").TranslatePoint(default, screen.Window)!.Value.Y, 0.51);
            Assert.True(list.IsFocused);
        }

        [AvaloniaFact]
        public void Type_ALetterInThePanelOfTheAdd_FiltersNothing()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);
            ClickAdd(screen, fromTheKeyboard: false);
            var before = screen.Panel.List.VisibleTexts;

            KeyOnPanelFocus(screen.Panel, new TextInputEventArgs { RoutedEvent = InputElement.TextInputEvent, Text = "c" });

            Assert.Equal(string.Empty, screen.Panel.List.SearchText);
            Assert.Equal(before, screen.Panel.List.VisibleTexts);
        }

        [AvaloniaFact]
        public void Press_DownAndEnterInThePanelOfTheAdd_AddsTheEntryOfTheHighlight()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);
            ClickAdd(screen, fromTheKeyboard: false);

            // Entity is highlighted first. Camera is the fourth entry of Content.
            PressOnPanelFocus(screen.Panel, Key.Down);
            PressOnPanelFocus(screen.Panel, Key.Down);
            PressOnPanelFocus(screen.Panel, Key.Down);
            PressOnPanelFocus(screen.Panel, Key.Enter);
            Dispatcher.UIThread.RunJobs();

            Assert.False(screen.Panel.IsOpen);
            Assert.IsType<Camera>(Assert.Single(screen.Scene.LayerOfA(0).CameraManager.ManagerData.Items));
        }

        // The + opens the panel on the press. The release on the + itself keeps the panel open.
        [AvaloniaFact]
        public void Press_Add_OpensThePanelAndTheReleaseOnTheButtonKeepsItOpen()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);
            var button = screen.ButtonOf("addButton");
            screen.Window.UpdateLayout();
            var point = screen.Window.CenterOf(button);

            screen.Window.MouseMove(point);
            screen.Window.MouseDown(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(screen.Panel.IsOpen);

            screen.Window.MouseUp(point, MouseButton.Left);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();

            Assert.True(screen.Panel.IsOpen);
        }

        // Space on the focused + opens the panel under the button.
        [AvaloniaFact]
        public void Space_OnTheFocusedAdd_OpensThePanelUnderTheButton()
        {
            const PhysicalKey key = PhysicalKey.Space;
            var screen = Show(leftRoom: 150);
            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);
            var button = screen.ButtonOf("addButton");
            screen.Window.UpdateLayout();
            button.Focus();

            screen.Window.KeyPressQwerty(key, RawInputModifiers.None);
            screen.Window.KeyReleaseQwerty(key, RawInputModifiers.None);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();

            var origin = button.TranslatePoint(new Point(0, 0), screen.Window)!.Value;
            var box = screen.CardBox();
            Assert.True(screen.Panel.IsOpen);
            Assert.Equal(origin.X, box.X, 0.51);
            Assert.Equal(origin.Y + button.Bounds.Height + Stitched, box.Y, 0.51);
            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(screen.Panel.Card));
        }

        [AvaloniaFact]
        public void Click_AddWithNoRoomBelow_OpensThePanelAboveTheButton()
        {
            var screen = Show(leftRoom: 150, topRoom: ScreenHeight - 60, height: ScreenHeight);
            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);
            var button = screen.ButtonOf("addButton");

            ClickAdd(screen, fromTheKeyboard: false);

            var origin = button.TranslatePoint(new Point(0, 0), screen.Window)!.Value;
            var box = screen.CardBox();
            Assert.True(screen.Panel.IsOpen);
            Assert.Equal(origin.X, box.X, 0.51);
            Assert.Equal(origin.Y - Stitched, box.Bottom, 0.51);
            Assert.Equal(PopupSide.Top, PopupAnchoring.GetJoinedSide(screen.Panel.Card));
            Assert.Contains(TogglePopup.DropdownUpClass, button.Classes);
        }

        [AvaloniaFact]
        public void Click_APanelEntry_AddsThatThingToTheSelectedLayer()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(1);
            screen.Click(screen.ButtonOf("addButton"));

            screen.PickEntry("Light");

            Assert.IsType<LightEntity>(Assert.Single(screen.Scene.LayerOfA(1).LightManager.ManagerData.Items));
            Assert.Empty(screen.Scene.LayerOfA(0).LightManager.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Click_AddWithTheEntitiesGroupSelected_OpensAPanelOfThreeKinds()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.Group<EntitiesGroup>(0);

            screen.Click(screen.ButtonOf("addButton"));

            Assert.Equal(new[] { "Content", "Project" }, screen.GroupHeaders());
            Assert.Equal(new[] { "Entity", "Fullscreen Quad", "Text" }, screen.Panel.List.Groups!.Single(group => group.Header == "Content").Items.Where(item => item.IsEnabled).Select(item => item.Text));
        }

        [AvaloniaFact]
        public void Click_TheOtherButtons_ActOnTheSelectedNode()
        {
            var screen = Show();
            var first = screen.Scene.LayerOfA(0);
            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);

            screen.Click(screen.ButtonOf("duplicateButton"));
            Assert.Equal(3, screen.Scene.A.LayerManager.ManagerData.Items.Count);

            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);
            screen.Click(screen.ButtonOf("moveDownButton"));
            Assert.NotSame(first, screen.Scene.A.LayerManager.ManagerData.Items[0]);

            screen.Click(screen.ButtonOf("removeButton"));
            Assert.Equal(2, screen.Scene.A.LayerManager.ManagerData.Items.Count);
        }

        // The buttons act on the entry of the arrow keys, not on the selected entry (ProjectTree.TargetNode).
        [AvaloniaFact]
        public void Click_RemoveWithTheCursorOnAnotherEntry_RemovesTheCursorEntry()
        {
            var screen = Show();
            var first = screen.Scene.LayerOfA(0);
            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);
            screen.Scene.Tree.CursorNode = screen.Scene.LayerNodeOfA(1);

            screen.Click(screen.ButtonOf("removeButton"));

            Assert.Equal(new IControl[] { first }, screen.Scene.A.LayerManager.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Show_EveryToolbarButton_HasATip()
        {
            var screen = Show();
            var expected = new Dictionary<string, string>
            {
                ["addButton"] = "Add",
                ["duplicateButton"] = "Duplicate",
                ["moveUpButton"] = "Move up",
                ["moveDownButton"] = "Move down",
                ["removeButton"] = "Remove"
            };

            foreach (var (name, tip) in expected)
                Assert.Equal(tip, ToolTip.GetTip(screen.ButtonOf(name))?.ToString());
        }

        [AvaloniaFact]
        public void Show_TheToolbarButtons_ShowTheShortcutsOfTheMapInTheirTips()
        {
            var screen = Show();
            var expected = new Dictionary<string, string>
            {
                ["addButton"] = "Shift+A",
                ["duplicateButton"] = "Shift+D",
                ["moveUpButton"] = "Alt+Up",
                ["moveDownButton"] = "Alt+Down",
                ["removeButton"] = "Delete"
            };

            foreach (var (name, shortcut) in expected)
                Assert.Equal(shortcut, Assert.IsType<CMiX.UI.Popups.Frames.TipContent>(ToolTip.GetTip(screen.ButtonOf(name))).Shortcut);
        }

        [AvaloniaFact]
        public void Set_AnotherGestureInTheMap_ChangesTheShortcutInTheTip()
        {
            var screen = Show();

            screen.Scene.Tree.Shortcuts.Set("List.Add", new KeyGesture(Key.N, KeyModifiers.Control | KeyModifiers.Shift));

            Assert.Equal("Ctrl+Shift+N", Assert.IsType<CMiX.UI.Popups.Frames.TipContent>(ToolTip.GetTip(screen.ButtonOf("addButton"))).Shortcut);
        }

        [AvaloniaFact]
        public void Show_ASoloOnALayer_ShowsTheLitClearSoloButton()
        {
            var screen = Show();
            var button = screen.View.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Name == "clearSoloButton");
            Assert.False(button.IsVisible);

            screen.Scene.LayerOfA(0).PrefabService.Solo.Value = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(button.IsVisible);
            Assert.True(button.IsChecked);
            Assert.Equal("Clear solo", ToolTip.GetTip(button)?.ToString());
        }

        [AvaloniaFact]
        public void Click_TheClearSoloButton_ClearsTheSoloAndLightsAgainOnTheNextSolo()
        {
            var screen = Show();
            screen.Scene.LayerOfA(0).PrefabService.Solo.Value = true;
            Dispatcher.UIThread.RunJobs();
            var button = screen.View.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Name == "clearSoloButton");

            screen.Click(button);
            Dispatcher.UIThread.RunJobs();

            Assert.False(screen.Scene.LayerOfA(0).PrefabService.Solo.Value);
            Assert.False(button.IsVisible);

            screen.Scene.LayerOfA(1).PrefabService.Solo.Value = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(button.IsVisible);
            Assert.True(button.IsChecked);
        }

        [AvaloniaFact]
        public void Select_NothingToDuplicate_ShowsWhyInTheTipOfTheDisabledButton()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.Group<EntitiesGroup>(0);
            Dispatcher.UIThread.RunJobs();

            var button = screen.ButtonOf("duplicateButton");
            var tip = Assert.IsType<CMiX.UI.Popups.Frames.TipContent>(ToolTip.GetTip(button));

            Assert.False(button.IsEffectivelyEnabled);
            Assert.Equal("Select an entry to duplicate.", tip.Reason);
            Assert.True(ToolTip.GetShowOnDisabled(button));
        }

        [AvaloniaFact]
        public void Select_AnEntryToDuplicate_ClearsTheReasonFromTheTip()
        {
            var screen = Show();
            screen.Scene.Tree.SelectedNode = screen.Scene.Group<EntitiesGroup>(0);
            Dispatcher.UIThread.RunJobs();

            screen.Scene.Tree.SelectedNode = screen.Scene.LayerNodeOfA(0);
            Dispatcher.UIThread.RunJobs();

            Assert.Null(Assert.IsType<CMiX.UI.Popups.Frames.TipContent>(ToolTip.GetTip(screen.ButtonOf("duplicateButton"))).Reason);
        }
    }
}
