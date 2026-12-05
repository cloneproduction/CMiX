using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls;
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
    // The menu of a row never opens while the name of the row is in the edit mode. This holds for every kind of list.
    public class RowMenuInEditModeTests : IDisposable
    {
        public enum RowKind { LayerList, SlotList, RepositoryList }

        public static TheoryData<RowKind> Kinds => new() { RowKind.LayerList, RowKind.SlotList, RowKind.RepositoryList };

        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private Control FirstRow(RowKind kind)
        {
            var provider = TestServiceProviderFactory.Create();
            Control view;
            Func<Control> row;

            if (kind == RowKind.LayerList)
            {
                var compositions = provider.GetRequiredService<PrefabManager>();
                compositions.AddItem(typeof(Composition));
                var layers = ((Composition)compositions.SelectedItem).LayerManager;
                layers.AddItem(typeof(Layer));
                view = new ListComposable { ItemType = typeof(Layer), DataContext = layers };
                row = () => view.GetVisualDescendants().OfType<RowComposable>().First();
            }
            else
            {
                var manager = provider.GetRequiredService<PrefabManager>();
                view = kind == RowKind.SlotList
                    ? new ListPrefabSlot { DataContext = manager, RowMenu = RowMenuKind.Slot }
                    : new ListRepository { DataContext = manager, ItemsSource = manager.ManagerData.Items, RowMenu = RowMenuKind.Repository };
                windows.Add(new Window { Content = view, Width = 500, Height = 600 }).Show();
                Dispatcher.UIThread.RunJobs();
                manager.AddItem(typeof(Entity));
                Dispatcher.UIThread.RunJobs();
                row = () => view.GetVisualDescendants().OfType<ListBoxItem>().First();
            }

            if (kind == RowKind.LayerList)
            {
                windows.Add(new Window { Content = view, Width = 500, Height = 600 }).Show();
                Dispatcher.UIThread.RunJobs();
            }

            return row();
        }

        private static void RequestMenuFrom(Control row)
        {
            var input = row.GetVisualDescendants().OfType<TextBox>().First();
            input.RaiseEvent(new ContextRequestedEventArgs { Source = input });
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void ContextRequest_OnTheName_OpensTheMenuOfTheRow(RowKind kind)
        {
            var row = FirstRow(kind);

            RequestMenuFrom(row);

            Assert.True(row.ContextMenu!.IsOpen);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void ContextRequest_WhileTheNameIsEdited_OpensNoMenu(RowKind kind)
        {
            var row = FirstRow(kind);
            row.GetVisualDescendants().OfType<TextBoxEditable>().First().IsEditing = true;
            Dispatcher.UIThread.RunJobs();

            RequestMenuFrom(row);

            Assert.False(row.ContextMenu!.IsOpen);
        }
    }
}
