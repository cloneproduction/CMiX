using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Entries;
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

        private static AppIcon KindIconOf(EntryIcon item) => Assert.IsType<AppIcon>(item.GetVisualDescendants().OfType<EntryContent>().Single().KindIcon);

        [AvaloniaFact]
        public void Show_AnIconKey_ShowsTheIcon()
        {
            var item = Show(new EntryIcon { Icon = "Folder" });

            Assert.Equal("Folder", KindIconOf(item).IconKey);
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
            var toggle = Support.Parts.Find<ToggleButton>(item, "visibilityToggle");

            item.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(toggle.IsChecked);

            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(item.IsChecked);
        }

        [AvaloniaFact]
        public void TheSoloToggle_FollowsIsSolo_AndWritesIt()
        {
            var item = Show(new EntryIcon());
            var toggle = Support.Parts.Find<ToggleButton>(item, "soloToggle");

            item.IsSolo = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(toggle.IsChecked);

            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(item.IsSolo);
        }

        [AvaloniaFact]
        public void Show_AnItem_PutsTheSoloToggleSpacingIconsBeforeTheEye()
        {
            var item = Show(new EntryIcon { Icon = "Folder", Title = "Beach", Width = 200 });
            var solo = Support.Parts.Find<ToggleButton>(item, "soloToggle");
            var eye = Support.Parts.Find<ToggleButton>(item, "visibilityToggle");

            Assert.Equal(Token("SpacingIcons"), LeftIn(item, eye) - RightIn(item, solo));
        }

        private static double Token(string key) => (double)Application.Current!.FindResource(key)!;

        private static Thickness Inset(string key) => (Thickness)Application.Current!.FindResource(key)!;

        private static double LeftIn(Visual root, Visual part) => part.TranslatePoint(new Point(0, 0), root)!.Value.X;

        private static double RightIn(Visual root, Control part) => part.TranslatePoint(new Point(part.Bounds.Width, 0), root)!.Value.X;

        private static double TextLeftIn(Visual root, TextBlock text) => LeftIn(root, text) + text.Padding.Left;

        [AvaloniaFact]
        public void Show_AnItem_PutsTheIconAndTheNameAsTheContentPanelDoes()
        {
            var item = Show(new EntryIcon { Icon = "Folder", Title = "Beach", Width = 200 });
            var icon = KindIconOf(item);
            var text = Support.Parts.Find<TextBlock>(item, "textDisplay");

            Assert.Equal(Inset("PaddingContent").Left, LeftIn(item, icon));
            Assert.Equal(RightIn(item, icon) + Token("SpacingContent") + Inset("PaddingText").Left, TextLeftIn(item, text));
        }

        [AvaloniaFact]
        public void Show_AnItem_EndsTheEyeSpacingContentAndSpacingIconsBeforeTheEdge()
        {
            var item = Show(new EntryIcon { Icon = "Folder", Title = "Beach", Width = 200 });
            var eye = Support.Parts.Find<ToggleButton>(item, "visibilityToggle");

            Assert.Equal(Token("SpacingContent") + Token("SpacingIcons"), item.Bounds.Width - RightIn(item, eye));
        }

        [AvaloniaFact]
        public void Show_AListItemAndATreeEntryWithAnIcon_PutTheIconAndTheTextAtTheSameX()
        {
            var listItem = new EntryIcon { Icon = "Folder", Title = "Entry", Width = 200 };
            var treeEntry = new EntryContent { IconKey = "Folder", Text = "Entry", Width = 200 };
            TestWindow.Show(listItem, 300, 100);
            TestWindow.Show(treeEntry, 300, 100);

            var listIcon = KindIconOf(listItem);
            var listText = Support.Parts.Find<TextBlock>(listItem, "textDisplay");
            var treeText = Support.Parts.Find<TextBlock>(treeEntry, "textDisplay");

            Assert.Equal(LeftIn(treeEntry, treeEntry.KindIcon!), LeftIn(listItem, listIcon), 0.5);
            Assert.Equal(TextLeftIn(treeEntry, treeText), TextLeftIn(listItem, listText), 0.5);
        }

        [AvaloniaFact]
        public void IsChecked_True_MutesTheNameAndTheIcon()
        {
            var item = Show(new EntryIcon { Icon = "Folder", Title = "Beach" });
            var name = item.GetVisualDescendants().OfType<TextBoxEditable>().Single();

            item.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(item.Classes.Contains(":hidden"));
            Assert.True(IconState.GetIsMuted(KindIconOf(item)));
            Assert.Equal(Tokens.Color("TextMutedBrush"), ((ISolidColorBrush)name.Foreground!).Color);
        }
    }
}
