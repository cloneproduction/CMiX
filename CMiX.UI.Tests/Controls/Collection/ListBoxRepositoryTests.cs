using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection
{
    // ListBoxRepository is a list with a delete button, an add area and the detail of the selected item.
    public class ListBoxRepositoryTests
    {
        private sealed class Entry
        {
            public Entry(string name) { Name = name; }
            public string Name { get; }
        }

        private static (Window window, ListBoxRepository detail, ObservableCollection<Entry> entries) Show(Action<ListBoxRepository>? configure = null)
        {
            var entries = new ObservableCollection<Entry> { new("one"), new("two") };
            var detail = new ListBoxRepository { ItemsSource = entries };
            detail.DataTemplates.Add(new FuncDataTemplate<Entry>((entry, _) => new TextBlock { Text = "entry " + entry.Name }));
            configure?.Invoke(detail);
            return (TestWindow.Show(detail, 400, 600), detail, entries);
        }

        private static ListBoxCMiX ListOf(ListBoxRepository detail) => detail.GetVisualDescendants().OfType<ListBoxCMiX>().Single();

        [AvaloniaFact]
        public void Show_TheRemoveButton_IsRoundedOnTheRightOnly()
        {
            var (_, detail, _) = Show();

            var remove = detail.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "removeButton");

            Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(remove));
        }

        [AvaloniaFact]
        public void ContainerPrepared_IsRaisedForEachEntry_WithTheItemAsDataContext()
        {
            var prepared = new List<object?>();

            var (_, _, entries) = Show(detail => detail.ContainerPrepared += (_, e) => prepared.Add(e.Container.DataContext));

            Assert.Equal(entries.Cast<object?>(), prepared);
        }

        [AvaloniaFact]
        public void Show_TheItems_UsesTheTemplatesOfTheApplication()
        {
            var (_, detail, _) = Show();

            var texts = detail.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();

            Assert.Contains("entry one", texts);
            Assert.Contains("entry two", texts);
        }

        [AvaloniaFact]
        public void ThePickOfAnEntry_IsWrittenToSelectedItem_AndBack()
        {
            var (_, detail, entries) = Show();

            ListOf(detail).SelectedItem = entries[1];
            Dispatcher.UIThread.RunJobs();
            Assert.Same(entries[1], detail.SelectedItem);

            detail.SelectedItem = entries[0];
            Dispatcher.UIThread.RunJobs();
            Assert.Same(entries[0], ListOf(detail).SelectedItem);
        }

        [AvaloniaFact]
        public void RemoveButton_ACommand_GetsTheSelectedItemAsItsParameter()
        {
            object? received = null;
            var command = new RelayCommand<object?>(p => received = p);
            var (_, detail, entries) = Show(d => d.DeleteCommand = command);
            detail.SelectedItem = entries[1];
            Dispatcher.UIThread.RunJobs();
            var delete = detail.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "removeButton");

            Assert.Same(command, delete.Command);
            Assert.Same(entries[1], delete.CommandParameter);

            delete.Command!.Execute(delete.CommandParameter);
            Assert.Same(entries[1], received);
        }

        [AvaloniaFact]
        public void Show_TheAddContent_IsUnderTheList()
        {
            var add = new Button { Content = "add here" };
            var (_, detail, _) = Show(d => d.AddContent = add);

            Assert.True(add.IsEffectivelyVisible);
            Assert.Contains(detail.GetVisualDescendants(), v => v == add);
        }

        [AvaloniaFact]
        public void TheDetail_ShowsOnlyWhileAnItemIsSelected_AndHasThatItemAsDataContext()
        {
            var content = new Button();
            content.Bind(ContentControl.ContentProperty, new Binding("Name"));
            var (_, detail, entries) = Show(d => d.DetailContent = content);

            detail.SelectedItem = entries[1];
            Dispatcher.UIThread.RunJobs();

            Assert.True(content.IsEffectivelyVisible);
            Assert.Equal("two", content.Content);

            detail.SelectedItem = null;
            Dispatcher.UIThread.RunJobs();
            Assert.False(content.IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void Show_TheDetail_StartsPaddingSectionInFromItsBody()
        {
            var content = new Border { Height = 40 };
            var (_, detail, entries) = Show(d => d.DetailContent = content);
            detail.SelectedItem = entries[0];
            Dispatcher.UIThread.RunJobs();

            var body = content.GetVisualAncestors().OfType<PanelSectionBody>().First();
            var padding = Tokens.Get<Thickness>("PaddingSection");
            Assert.Equal(new Point(padding.Left, padding.Top), content.TranslatePoint(new Point(0, 0), body));
        }
    }
}
