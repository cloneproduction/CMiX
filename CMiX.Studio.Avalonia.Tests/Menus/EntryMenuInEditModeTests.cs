using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls.Composable;
using CMiX.Studio.Avalonia.Views.Lists;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Texts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Menus
{
    // The menu of an entry never opens while the name of the entry is in the edit mode. This holds for every kind of list.
    public class EntryMenuInEditModeTests : IDisposable
    {
        public enum EntryKind { LayerList, SlotList, RepositoryList }

        public static TheoryData<EntryKind> Kinds => new() { EntryKind.LayerList, EntryKind.SlotList, EntryKind.RepositoryList };

        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private Control FirstEntry(EntryKind kind)
        {
            var provider = TestServiceProviderFactory.Create();
            Control view;
            Func<Control> entry;

            if (kind == EntryKind.LayerList)
            {
                var compositions = provider.GetRequiredService<PrefabManager>();
                compositions.AddItem(typeof(Composition));
                var layers = ((Composition)compositions.SelectedItem).LayerManager;
                layers.AddItem(typeof(Layer));
                view = new ListComposable { ItemType = typeof(Layer), DataContext = layers };
                entry = () => view.GetVisualDescendants().OfType<EntryComposable>().First();
            }
            else
            {
                var manager = provider.GetRequiredService<PrefabManager>();
                view = kind == EntryKind.SlotList
                    ? new ListPrefabSlot { DataContext = manager, EntryMenu = EntryMenuKind.Slot }
                    : new ListRepository { DataContext = manager, ItemsSource = manager.ManagerData.Items, EntryMenu = EntryMenuKind.Repository };
                windows.Add(new Window { Content = view, Width = 500, Height = 600 }).Show();
                Dispatcher.UIThread.RunJobs();
                manager.AddItem(typeof(Entity));
                Dispatcher.UIThread.RunJobs();
                entry = () => view.GetVisualDescendants().OfType<ListBoxItem>().First();
            }

            if (kind == EntryKind.LayerList)
            {
                windows.Add(new Window { Content = view, Width = 500, Height = 600 }).Show();
                Dispatcher.UIThread.RunJobs();
            }

            return entry();
        }

        private static void RequestMenuFrom(Control entry)
        {
            var input = entry.GetVisualDescendants().OfType<TextBox>().First();
            input.RaiseEvent(new ContextRequestedEventArgs { Source = input });
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void ContextRequest_OnTheName_OpensTheMenuOfTheEntry(EntryKind kind)
        {
            var entry = FirstEntry(kind);

            RequestMenuFrom(entry);

            Assert.True(entry.ContextMenu!.IsOpen);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void ContextRequest_WhileTheNameIsEdited_OpensNoMenu(EntryKind kind)
        {
            var entry = FirstEntry(kind);
            entry.GetVisualDescendants().OfType<TextBoxEditable>().First().IsEditing = true;
            Dispatcher.UIThread.RunJobs();

            RequestMenuFrom(entry);

            Assert.False(entry.ContextMenu!.IsOpen);
        }
    }
}
