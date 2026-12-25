// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;

namespace CMiX.Studio.Avalonia.Views.Tree.Badges;

// Shows the count of Items, of the kind Category, after the name of a closed section (ExpanderIndented) or a closed Card.
// Each host keeps its own BadgesState. The host lets go of Items when it leaves the visual tree.
public static class SectionBadges
{
    public static readonly AttachedProperty<IEnumerable?> ItemsProperty =
        AvaloniaProperty.RegisterAttached<Control, IEnumerable?>("Items", typeof(SectionBadges));

    public static void SetItems(Control host, IEnumerable? value) => host.SetValue(ItemsProperty, value);
    public static IEnumerable? GetItems(Control host) => host.GetValue(ItemsProperty);

    public static readonly AttachedProperty<TreeCategory> CategoryProperty =
        AvaloniaProperty.RegisterAttached<Control, TreeCategory>("Category", typeof(SectionBadges));

    public static void SetCategory(Control host, TreeCategory value) => host.SetValue(CategoryProperty, value);
    public static TreeCategory GetCategory(Control host) => host.GetValue(CategoryProperty);

    private static readonly AttachedProperty<Badged?> BadgedProperty =
        AvaloniaProperty.RegisterAttached<Control, Badged?>("Badged", typeof(SectionBadges));

    static SectionBadges()
    {
        ItemsProperty.Changed.AddClassHandler<Control>((host, e) => BadgedOf(host)?.FollowItems());
        CategoryProperty.Changed.AddClassHandler<Control>((host, e) => BadgedOf(host)?.Publish());
        Expander.IsExpandedProperty.Changed.AddClassHandler<ExpanderIndented>((section, e) => OnIsExpandedChanged(section));
        Card.IsExpandedProperty.Changed.AddClassHandler<Card>((card, e) => OnIsExpandedChanged(card));
    }

    // The state that the badges of the host show.
    public static BadgesState? GetState(Control host) => host.GetValue(BadgedProperty)?.State;

    private static void OnIsExpandedChanged(Control host)
    {
        var badged = host.GetValue(BadgedProperty);
        if (badged is not null)
            badged.State.IsOpen = IsOpenOf(host);
    }

    private static bool IsOpenOf(Control host)
    {
        if (host is Card card)
            return card.IsExpanded;

        return host is ExpanderIndented section && section.IsExpanded;
    }

    // The badges follow the name of the host. Null when the host is not a section or a card.
    private static Badged? BadgedOf(Control host)
    {
        var badged = host.GetValue(BadgedProperty);
        if (badged is not null)
            return badged;

        if (host is not (Card or ExpanderIndented))
            return null;

        badged = new Badged(host, new BadgesState { IsOpen = IsOpenOf(host) });
        host.SetValue(BadgedProperty, badged);
        ShowAfterName(host, new BadgesKindCount { DataContext = badged.State });
        return badged;
    }

    private static void ShowAfterName(Control host, BadgesKindCount badges)
    {
        if (host is Card card)
            card.Suffix = badges;
        else if (host is ExpanderIndented section)
            section.Suffix = badges;
    }

    // The items of one host and their subscription.
    private sealed class Badged
    {
        private readonly Control host;
        private INotifyCollectionChanged? followedItems;

        public Badged(Control host, BadgesState state)
        {
            this.host = host;
            State = state;
            host.AttachedToVisualTree += OnAttached;
            host.DetachedFromVisualTree += OnDetached;
        }

        public BadgesState State { get; }

        private bool IsInVisualTree => host.GetVisualRoot() is not null;

        public void FollowItems()
        {
            ReleaseItems();
            if (IsInVisualTree)
                SubscribeItems();

            Publish();
        }

        public void Publish() => State.SetKindCounts(ItemsCounts());

        // One count, or none when the host has no item.
        private List<KindCount> ItemsCounts()
        {
            var items = GetItems(host);
            if (items is null)
                return [];

            var count = KindCount.OfItems(GetCategory(host), items);
            if (count.Count == 0)
                return [];

            return [count];
        }

        private void SubscribeItems()
        {
            followedItems = GetItems(host) as INotifyCollectionChanged;
            if (followedItems is not null)
                followedItems.CollectionChanged += OnItemsChanged;
        }

        private void ReleaseItems()
        {
            if (followedItems is not null)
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
