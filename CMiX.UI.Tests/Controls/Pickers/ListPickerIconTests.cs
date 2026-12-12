using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Pickers
{
    // An entry of the list can have the icon of its item before its text.
    public class ListPickerIconTests
    {
        private sealed record Item(string Name, string Icon);

        private static (Window Window, ListPicker List) Show(string iconPath)
        {
            var list = new ListPicker
            {
                ItemsSource = new[] { new Item("Tree", "Folder"), new Item("Assets", "Settings") },
                TextPath = nameof(Item.Name),
                IconPath = iconPath,
                Width = 200
            };
            return (TestWindow.Show(list, 300, 300), list);
        }

        [AvaloniaFact]
        public void Show_WithAnIconPath_GivesEachEntryTheIconAndTheText()
        {
            var (_, list) = Show(nameof(Item.Icon));

            var entries = list.GetVisualDescendants().OfType<Button>().ToList();

            Assert.Equal(new[] { "Folder", "Settings" }, entries.Select(entry => entry.GetVisualDescendants().OfType<AppIcon>().Single().IconKey));
            Assert.Equal(new[] { "Tree", "Assets" }, entries.Select(entry => entry.GetVisualDescendants().OfType<TextBlock>().Single().Text));
        }

        [AvaloniaFact]
        public void Show_WithoutAnIconPath_GivesTheEntriesTheTextOnly()
        {
            var (_, list) = Show(string.Empty);

            var entries = list.GetVisualDescendants().OfType<Button>().ToList();

            Assert.Equal(new[] { "Tree", "Assets" }, entries.Select(entry => (string)entry.Content!));
            Assert.All(entries, entry => Assert.Empty(entry.GetVisualDescendants().OfType<AppIcon>()));
        }

        [AvaloniaFact]
        public void Show_TheIconEntries_KeepTheSizeOfTheOtherEntries()
        {
            var (_, withIcons) = Show(nameof(Item.Icon));
            var (_, textOnly) = Show(string.Empty);

            Assert.Equal(
                textOnly.GetVisualDescendants().OfType<Button>().First().Bounds.Height,
                withIcons.GetVisualDescendants().OfType<Button>().First().Bounds.Height);
        }
    }
}
