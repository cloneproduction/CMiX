using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection
{
    // EntryIcon is an entry with an icon, a name and a toggle. It reads only its own properties.
    public class EntryIconTests
    {
        private static EntryIcon Show(EntryIcon item)
        {
            TestWindow.Show(item, 300, 60);
            return item;
        }

        [AvaloniaFact]
        public void Show_AnIconKey_ShowsTheIcon()
        {
            var item = Show(new EntryIcon { Icon = "Folder" });

            Assert.Equal("Folder", item.GetVisualDescendants().OfType<AppIcon>().First().IconKey);
        }

        [AvaloniaFact]
        public void TheTitle_IsShownInTheEditableName_AndWrittenBack()
        {
            var item = Show(new EntryIcon { Title = "Beach" });
            var name = item.GetVisualDescendants().OfType<TextBoxEditable>().Single();
            Assert.Equal("Beach", name.Text);

            name.Text = "Forest";
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Forest", item.Title);
        }

        [AvaloniaFact]
        public void TheToggle_FollowsIsChecked_AndWritesIt()
        {
            var item = Show(new EntryIcon());
            var toggle = item.GetVisualDescendants().OfType<ToggleButton>().First();

            item.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(toggle.IsChecked);

            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(item.IsChecked);
        }
    }
}
