// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.UI.Panels;

namespace CMiX.Studio.Avalonia.Views.Badges
{
    // Shows the badges of the tree after the name of a closed section: Items gives the count of the kind Category.
    // Each section keeps its own BadgesState. The section lets go of Items when it leaves the visual tree.
    public static class SectionBadges
    {
        public static readonly AttachedProperty<IEnumerable?> ItemsProperty =
            AvaloniaProperty.RegisterAttached<ExpanderIndented, IEnumerable?>("Items", typeof(SectionBadges));

        public static void SetItems(ExpanderIndented section, IEnumerable? value) => section.SetValue(ItemsProperty, value);
        public static IEnumerable? GetItems(ExpanderIndented section) => section.GetValue(ItemsProperty);

        public static readonly AttachedProperty<TreeCategory> CategoryProperty =
            AvaloniaProperty.RegisterAttached<ExpanderIndented, TreeCategory>("Category", typeof(SectionBadges));

        public static void SetCategory(ExpanderIndented section, TreeCategory value) => section.SetValue(CategoryProperty, value);
        public static TreeCategory GetCategory(ExpanderIndented section) => section.GetValue(CategoryProperty);

        private static readonly AttachedProperty<Badged?> BadgedProperty =
            AvaloniaProperty.RegisterAttached<ExpanderIndented, Badged?>("Badged", typeof(SectionBadges));

        static SectionBadges()
        {
            ItemsProperty.Changed.AddClassHandler<ExpanderIndented>((section, e) => BadgedOf(section).FollowItems());
            CategoryProperty.Changed.AddClassHandler<ExpanderIndented>((section, e) => BadgedOf(section).Publish());
            Expander.IsExpandedProperty.Changed.AddClassHandler<ExpanderIndented>(OnIsExpandedChanged);
        }

        // The state that the badges of the section show.
        public static BadgesState? GetState(ExpanderIndented section) => section.GetValue(BadgedProperty)?.State;

        private static void OnIsExpandedChanged(ExpanderIndented section, AvaloniaPropertyChangedEventArgs e)
        {
            var badged = section.GetValue(BadgedProperty);
            if (badged != null)
                badged.State.IsOpen = section.IsExpanded;
        }

        private static Badged BadgedOf(ExpanderIndented section)
        {
            var badged = section.GetValue(BadgedProperty);
            if (badged != null)
                return badged;

            badged = new Badged(section, new BadgesState { IsOpen = section.IsExpanded });
            section.SetValue(BadgedProperty, badged);
            section.Suffix = new BadgesKindCount { DataContext = badged.State };
            return badged;
        }

        // The sources of one section and their subscriptions.
        private sealed class Badged
        {
            private readonly ExpanderIndented section;
            private INotifyCollectionChanged? followedItems;

            public Badged(ExpanderIndented section, BadgesState state)
            {
                this.section = section;
                State = state;
                section.AttachedToVisualTree += OnAttached;
                section.DetachedFromVisualTree += OnDetached;
            }

            public BadgesState State { get; }

            private bool IsInVisualTree => section.GetVisualRoot() != null;

            public void FollowItems()
            {
                ReleaseItems();
                if (IsInVisualTree)
                    SubscribeItems();

                Publish();
            }

            // The kind counts of all sources, one per kind.
            public void Publish()
            {
                var counts = ItemsCounts()
                    .GroupBy(count => count.Category)
                    .Select(group => new KindCount(group.Key, group.Sum(count => count.Count)))
                    .Where(count => count.Count > 0)
                    .ToList();
                State.SetKindCounts(counts);
            }

            private IEnumerable<KindCount> ItemsCounts()
            {
                var items = GetItems(section);
                if (items == null)
                    yield break;

                yield return new KindCount(GetCategory(section), CountOf(items));
            }

            private static int CountOf(IEnumerable items)
            {
                if (items is ICollection collection)
                    return collection.Count;

                return items.Cast<object>().Count();
            }

            private void SubscribeItems()
            {
                followedItems = GetItems(section) as INotifyCollectionChanged;
                if (followedItems != null)
                    followedItems.CollectionChanged += OnItemsChanged;
            }

            private void ReleaseItems()
            {
                if (followedItems != null)
                    followedItems.CollectionChanged -= OnItemsChanged;

                followedItems = null;
            }

            private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Publish();

            private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
            {
                ReleaseItems();
                SubscribeItems();
                Publish();
            }

            private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => ReleaseItems();
        }
    }
}
