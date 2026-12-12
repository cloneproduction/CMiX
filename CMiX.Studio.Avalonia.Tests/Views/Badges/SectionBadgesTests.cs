// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Badges;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views.Badges;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Panels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Badges
{
    // A closed section shows the badge of the tree for its items: the icon of the kind with the number of items.
    public class SectionBadgesTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private StackPanel Show(ExpanderIndented section)
        {
            var stack = new StackPanel { Children = { section } };
            windows.Add(new Window { Content = stack, Width = 400, Height = 400 }).Show();
            Dispatcher.UIThread.RunJobs();
            return stack;
        }

        private static ExpanderIndented ClosedFilters(IEnumerable items)
        {
            var section = new ExpanderIndented { Header = "Filter", IsExpanded = false, Content = new Border() };
            SectionBadges.SetCategory(section, TreeCategory.Filter);
            SectionBadges.SetItems(section, items);
            return section;
        }

        private static BadgesKindCount BadgesOf(ExpanderIndented section) =>
            section.GetVisualDescendants().OfType<BadgesKindCount>().Single();

        [AvaloniaFact]
        public void Items_ThreeFilters_ShowsAFilterBadgeWithThree()
        {
            var section = ClosedFilters(new ObservableCollection<string> { "a", "b", "c" });
            Show(section);
            var badges = BadgesOf(section);

            Assert.True(badges.IsEffectivelyVisible);
            Assert.Equal(new[] { new KindCount(TreeCategory.Filter, 3) }, SectionBadges.GetState(section)!.ShownKindCounts);
            Assert.Equal(TreeIcons.OfCategory(TreeCategory.Filter), badges.GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.IsEffectivelyVisible).IconKey);
            Assert.Equal("3", badges.GetVisualDescendants().OfType<TextOutlined>().Single().Text);
        }

        [AvaloniaFact]
        public void Items_AddAFilter_CountsFour()
        {
            var items = new ObservableCollection<string> { "a", "b", "c" };
            var section = ClosedFilters(items);
            Show(section);

            items.Add("d");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { new KindCount(TreeCategory.Filter, 4) }, SectionBadges.GetState(section)!.ShownKindCounts);
            Assert.Equal("4", BadgesOf(section).GetVisualDescendants().OfType<TextOutlined>().Single().Text);
        }

        [AvaloniaFact]
        public void Open_TheSection_HidesTheBadge()
        {
            var section = ClosedFilters(new ObservableCollection<string> { "a", "b", "c" });
            Show(section);

            section.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(SectionBadges.GetState(section)!.IsOpen);
            Assert.False(BadgesOf(section).IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void Unload_TheSection_KeepsNoSubscription()
        {
            var items = new CountedItems();
            var section = ClosedFilters(items);
            var stack = Show(section);
            Assert.Equal(1, items.Subscriptions);

            stack.Children.Remove(section);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, items.Subscriptions);

            stack.Children.Add(section);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, items.Subscriptions);
        }

        // A list that counts the handlers of CollectionChanged.
        private sealed class CountedItems : Collection<string>, INotifyCollectionChanged
        {
            public int Subscriptions { get; private set; }

            public event NotifyCollectionChangedEventHandler? CollectionChanged
            {
                add => Subscriptions++;
                remove => Subscriptions--;
            }
        }
    }
}
