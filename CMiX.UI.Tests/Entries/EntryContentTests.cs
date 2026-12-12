// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Entries;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Entries
{
    // The content of an entry: the parts, the one rule that names the pressed part, and the gap before the name.
    public class EntryContentTests
    {
        private static EntryContent Show(EntryContent content)
        {
            TestWindow.Show(content, 400, 100);
            return content;
        }

        private static EntryContent ShowACard() =>
            Show(new EntryContent { HasDisclosureCell = true, CanOpen = true, IconKey = "Close", Text = "Layer 1", Toggles = new ToggleButton() });

        private static TextBlock TextOf(EntryContent content) => Parts.Find<TextBlock>(content, "textDisplay");

        private static Border IconsOf(EntryContent content) => Parts.Find<Border>(content, "PART_Icons");

        [AvaloniaFact]
        public void Show_ACard_HasTheChevronTheIconTheNameAndTheTogglesInThisOrder()
        {
            var content = ShowACard();
            double LeftOf(Control part) => part.TranslatePoint(new Point(0, 0), content)!.Value.X;

            var lefts = new[] { LeftOf(content.DisclosureCell!), LeftOf(content.KindIcon!), LeftOf(TextOf(content)), LeftOf((Control)content.Toggles!) };

            Assert.Equal(lefts.OrderBy(left => left), lefts);
            Assert.Equal(lefts.Length, lefts.Distinct().Count());
            Assert.Equal("Layer 1", TextOf(content).Text);
        }

        [AvaloniaFact]
        public void PartOf_EachPartOfACard_IsThatPart()
        {
            var content = ShowACard();
            var chevron = content.GetVisualDescendants().OfType<Chevron>().Single();

            Assert.Equal(EntryPart.Toggle, content.PartOf(content.Toggles));
            Assert.Equal(EntryPart.Disclosure, content.PartOf(chevron));
            Assert.Equal(EntryPart.KindIcon, content.PartOf(content.KindIcon));
            Assert.Equal(EntryPart.Name, content.PartOf(TextOf(content)));
            Assert.Equal(EntryPart.Empty, content.PartOf(content.NameBox));
            Assert.Equal(EntryPart.Empty, content.PartOf(null));
        }

        [AvaloniaFact]
        public void PartOf_TheIconsOfAnEntryThatCanNotOpen_AreTheEmptyArea()
        {
            var content = ShowACard();
            content.CanOpen = false;

            Assert.Equal(EntryPart.Empty, content.PartOf(content.DisclosureCell));
            Assert.Equal(EntryPart.Empty, content.PartOf(content.KindIcon));
            Assert.Equal(EntryPart.Name, content.PartOf(TextOf(content)));
        }

        [AvaloniaFact]
        public void Show_AnEntryWithoutACellAndWithoutAnIcon_HasNoGapBeforeTheName()
        {
            var content = Show(new EntryContent { Text = "Blur" });

            Assert.False(IconsOf(content).IsVisible);
            Assert.Equal(0, content.NameBox!.TranslatePoint(new Point(0, 0), content)!.Value.X);
        }

        [AvaloniaFact]
        public void Show_AnIconKey_ShowsTheIconCellAndHidesItAgainWithoutTheKey()
        {
            var content = Show(new EntryContent { Text = "Blur" });

            content.IconKey = "Close";
            Dispatcher.UIThread.RunJobs();
            Assert.True(IconsOf(content).IsVisible);
            Assert.True(content.KindIcon!.IsVisible);
            Assert.False(content.DisclosureCell!.IsVisible);

            content.IconKey = null;
            Dispatcher.UIThread.RunJobs();
            Assert.False(IconsOf(content).IsVisible);
        }

        [AvaloniaFact]
        public void Text_IsTwoWay_WithTheNameBox()
        {
            var content = ShowACard();

            content.NameBox!.Text = "Renamed";
            Assert.Equal("Renamed", content.Text);

            content.Text = "Again";
            Assert.Equal("Again", content.NameBox.Text);
        }

        [AvaloniaFact]
        public void IsReadOnly_StartRename_StartsNoEdit()
        {
            var content = ShowACard();
            content.IsReadOnly = true;

            content.StartRename();
            Dispatcher.UIThread.RunJobs();

            Assert.False(content.NameBox!.IsEditing);
            Assert.False(Parts.Find<TextBox>(content, "inputValue").IsVisible);
        }

        [AvaloniaFact]
        public void StartRename_AnEditableEntry_ShowsTheInput()
        {
            var content = ShowACard();

            content.StartRename();
            Dispatcher.UIThread.RunJobs();

            Assert.True(Parts.Find<TextBox>(content, "inputValue").IsVisible);
        }

        [AvaloniaFact]
        public void Show_TheIconCell_HasTheMarginAndTheIconSizeOfATreeEntry()
        {
            var content = ShowACard();
            var margin = (Thickness)Application.Current!.FindResource("IconCellMargin")!;
            var size = (double)Application.Current!.FindResource("IconSize")!;
            var chevron = (double)Application.Current!.FindResource("ChevronSize")!;
            var gap = (double)Application.Current!.FindResource("SpacingIcons")!;
            double LeftOf(Control part) => part.TranslatePoint(new Point(0, 0), content)!.Value.X;

            Assert.Equal(margin.Left, LeftOf(content.DisclosureCell!));
            Assert.Equal(chevron, content.DisclosureCell!.Bounds.Width);
            Assert.Equal(margin.Left + chevron + gap, LeftOf(content.KindIcon!));
            Assert.Equal(size, ((AppIcon)content.KindIcon!).Size);
        }
    }
}
