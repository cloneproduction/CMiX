using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Popups.Frames;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using Layer = CMiX.Core.Compositing.Layer;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;

namespace CMiX.Studio.Avalonia.Tests.Views.Menus
{
    // The context menu of an entry in the lists of entities, cameras and lights of a layer.
    // It acts on the entry that owns it, as the menu of the layer list does.
    public class SlotEntryMenuTests : IDisposable
    {
        public static IEnumerable<object[]> Kinds() =>
            new[] { typeof(Entity), typeof(Camera), typeof(LightEntity) }.Select(kind => new object[] { kind });

        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private sealed class Scene
        {
            public Window Window { get; init; } = null!;
            public Layer Layer { get; init; } = null!;
            public PrefabManager Manager { get; init; } = null!;
            public ListBoxCMiX List { get; init; } = null!;
            public UndoManager Undo { get; init; } = null!;

            public List<EntryIcon> Entries => List.GetVisualDescendants().OfType<EntryIcon>().ToList();
        }

        private static PrefabManager ManagerOf(Layer layer, Type kind) =>
            kind == typeof(Camera) ? layer.CameraManager
            : kind == typeof(LightEntity) ? layer.LightManager
            : layer.ModelEntityManager;

        private Scene Show(Type kind, int count = 3, IServiceProvider? provider = null)
        {
            provider ??= TestServiceProviderFactory.Create();
            var layer = (Layer)provider.GetRequiredService<ControlFactory>().Create(typeof(Layer));
            var manager = ManagerOf(layer, kind);
            for (var i = 0; i < count; i++)
                manager.AddItem(kind);

            Control tab = kind == typeof(Camera) ? new TabLayerCamera { DataContext = layer }
                : kind == typeof(LightEntity) ? new TabLayerLight { DataContext = layer }
                : new TabLayerEntity { DataContext = layer };
            var window = windows.Add(new Window { Content = tab, Width = 500, Height = 900 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var undo = provider.GetRequiredService<UndoManager>();
            undo.Clear();
            return new Scene
            {
                Window = window,
                Layer = layer,
                Manager = manager,
                List = tab.GetVisualDescendants().OfType<ListBoxCMiX>().First(),
                Undo = undo
            };
        }

        private static ContextMenu? MenuOf(Control entry) =>
            entry.GetSelfAndVisualAncestors().OfType<Control>().Select(control => control.ContextMenu).FirstOrDefault(menu => menu is not null);

        private static MenuItem Entry(Control entry, string header) =>
            MenuOf(entry)!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));

        // The right click of a user raises ContextRequested on the entry.
        private static void OpenMenu(Control entry)
        {
            entry.RaiseEvent(new ContextRequestedEventArgs { Source = entry });
            Dispatcher.UIThread.RunJobs();
        }

        private static void Click(Control entry, string header)
        {
            OpenMenu(entry);
            Entry(entry, header).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void Menu_OfAnItem_HasItsNameAsTitleAndListsTheSlotEntries(Type kind)
        {
            var screen = Show(kind, 1);
            var name = ((IPrefab)screen.Manager.ManagerData.Items[0]).Name.Value;
            var entry = screen.Entries.Single();

            OpenMenu(entry);
            var headers = MenuOf(entry)!.Items.OfType<MenuItem>().Select(item => item.Header).ToList();

            Assert.Equal(name, PopupTitle.GetText(MenuOf(entry)!));
            Assert.Equal(
                new object[] { "Duplicate", "Rename", "-", "Move Up", "Move Down", "Move to Top", "Move to Bottom", "-", "Remove" },
                headers);
        }

        [AvaloniaFact]
        public void Open_TheMenu_UsesTheSharedPopupTheme()
        {
            var screen = Show(typeof(Entity), 1);
            var entry = screen.Entries.Single();

            OpenMenu(entry);

            MenuLook.AssertHasTheCMiXLook(MenuOf(entry)!);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void RightClick_AnUnselectedEntry_SelectsItAndOpensTheMenuOnThePress(Type kind)
        {
            var screen = Show(kind);
            var entries = screen.Entries;
            Assert.Equal(2, screen.Manager.ManagerData.SelectedIndex);
            var point = screen.Window.CenterOf(entries[0]);

            screen.Window.MouseMove(point);
            Dispatcher.UIThread.RunJobs();
            screen.Window.MouseDown(point, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0, screen.Manager.ManagerData.SelectedIndex);
            Assert.True(MenuOf(entries[0])!.IsOpen);

            screen.Window.MouseUp(point, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            Assert.True(MenuOf(entries[0])!.IsOpen);
            Assert.False(entries[0].GetVisualDescendants().OfType<TextBoxEditable>().Single().IsEditing);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void Duplicate_OnAnEntryThatIsNotSelected_CopiesThatEntryAsOneUndoStep(Type kind)
        {
            var screen = Show(kind);
            var items = screen.Manager.ManagerData.Items.ToList();
            screen.Manager.SelectAt(2);
            screen.Undo.Clear();

            Click(screen.Entries[0], "Duplicate");

            Assert.Equal(4, screen.Manager.ManagerData.Items.Count);
            Assert.Same(items[0], screen.Manager.ManagerData.Items[0]);
            Assert.NotEqual(items[0].ID, screen.Manager.ManagerData.Items[1].ID);
            Assert.IsType(kind, screen.Manager.ManagerData.Items[1]);

            screen.Undo.Undo();

            Assert.Equal(items, screen.Manager.ManagerData.Items);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void Move_Entries_MoveTheItemAndStopAtTheEdges(Type kind)
        {
            var screen = Show(kind);
            var items = screen.Manager.ManagerData.Items.ToList();
            var entries = screen.Entries;

            OpenMenu(entries[0]);
            Assert.False(Entry(entries[0], "Move Up").IsEffectivelyEnabled);
            Assert.False(Entry(entries[0], "Move to Top").IsEffectivelyEnabled);
            Assert.True(Entry(entries[0], "Move Down").IsEffectivelyEnabled);
            MenuOf(entries[0])!.Close();

            OpenMenu(entries[2]);
            Assert.False(Entry(entries[2], "Move Down").IsEffectivelyEnabled);
            Assert.False(Entry(entries[2], "Move to Bottom").IsEffectivelyEnabled);
            MenuOf(entries[2])!.Close();

            Click(entries[0], "Move to Bottom");

            Assert.Equal(new[] { items[1], items[2], items[0] }, screen.Manager.ManagerData.Items);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void Rename_FromTheMenu_StartsTheEditModeOfTheNameBox(Type kind)
        {
            var screen = Show(kind, 1);
            var entry = screen.Entries.Single();

            Click(entry, "Rename");

            Assert.True(entry.GetVisualDescendants().OfType<TextBoxEditable>().Single().IsEditing);
        }

        [AvaloniaFact]
        public void Remove_OnAnEntry_TakesThatItemOutOfThisLayerOnly()
        {
            var provider = TestServiceProviderFactory.Create();
            var screen = Show(typeof(Entity), 3, provider);
            var items = screen.Manager.ManagerData.Items.ToList();
            var otherLayer = (Layer)provider.GetRequiredService<ControlFactory>().Create(typeof(Layer));
            otherLayer.ModelEntityManager.AddExistingItem(items[1]);

            Click(screen.Entries[1], "Remove");

            Assert.Equal(new[] { items[0], items[2] }, screen.Manager.ManagerData.Items);
            Assert.Same(items[1], Assert.Single(otherLayer.ModelEntityManager.ManagerData.Items));
        }

        [AvaloniaFact]
        public void RightClick_BelowTheEntries_OpensNoMenu()
        {
            var screen = Show(typeof(Entity), 1);
            var entry = screen.Entries.Single();
            var below = screen.Window.CenterOf(entry) + new Point(0, entry.Bounds.Height * 1.5);

            screen.Window.MouseMove(below);
            Dispatcher.UIThread.RunJobs();
            screen.Window.MouseDown(below, MouseButton.Right);
            screen.Window.MouseUp(below, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            Assert.False(MenuOf(entry)?.IsOpen ?? false);
        }
    }
}
