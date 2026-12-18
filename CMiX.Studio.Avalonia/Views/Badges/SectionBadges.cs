// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Modulation;
using CMiX.Studio.Avalonia.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;

namespace CMiX.Studio.Avalonia.Views.Badges
{
    // Shows the badges of the tree after the name of a closed section (ExpanderIndented) or a closed Card.
    // Items gives the count of the kind Category. CountsModulated adds the count of the modulated values:
    // a section counts the editors in its body, nested sections included, and a card counts the values of its model.
    // Each host keeps its own BadgesState. The host lets go of Items and of the values when it leaves the visual tree.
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

        public static readonly AttachedProperty<bool> CountsModulatedProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("CountsModulated", typeof(SectionBadges));

        public static void SetCountsModulated(Control host, bool value) => host.SetValue(CountsModulatedProperty, value);
        public static bool GetCountsModulated(Control host) => host.GetValue(CountsModulatedProperty);

        private static readonly AttachedProperty<Badged?> BadgedProperty =
            AvaloniaProperty.RegisterAttached<Control, Badged?>("Badged", typeof(SectionBadges));

        static SectionBadges()
        {
            ItemsProperty.Changed.AddClassHandler<Control>((host, e) => BadgedOf(host)?.FollowItems());
            CategoryProperty.Changed.AddClassHandler<Control>((host, e) => BadgedOf(host)?.Publish());
            CountsModulatedProperty.Changed.AddClassHandler<Control>((host, e) => BadgedOf(host)?.FollowValues());
            Expander.IsExpandedProperty.Changed.AddClassHandler<ExpanderIndented>((section, e) => OnIsExpandedChanged(section));
            Card.IsExpandedProperty.Changed.AddClassHandler<Card>((card, e) => OnIsExpandedChanged(card));
            Control.LoadedEvent.AddClassHandler<UserControlModulatable>((editor, e) => OnEditorLoaded(editor));
        }

        // A new editor makes each counting section around it scan its body again.
        private static void OnEditorLoaded(UserControlModulatable editor)
        {
            foreach (var host in editor.GetLogicalAncestors().OfType<ExpanderIndented>())
            {
                if (GetCountsModulated(host))
                    host.GetValue(BadgedProperty)?.ScheduleScan();
            }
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

        // The sources of one host and their subscriptions.
        private sealed class Badged
        {
            private readonly Control host;
            private INotifyCollectionChanged? followedItems;
            private readonly List<UserControlModulatable> followedEditors = new();
            private readonly List<IModulatorBindable> followedValues = new();
            private bool scanScheduled;

            public Badged(Control host, BadgesState state)
            {
                this.host = host;
                State = state;
                host.AttachedToVisualTree += OnAttached;
                host.DetachedFromVisualTree += OnDetached;
                host.DataContextChanged += OnBodyChanged;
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

            public void FollowValues()
            {
                ReleaseValues();
                if (IsInVisualTree)
                    SubscribeValues();

                Publish();
            }

            // One scan for all the editors that change in one pass of the dispatcher.
            public void ScheduleScan()
            {
                if (scanScheduled)
                    return;

                scanScheduled = true;
                Dispatcher.UIThread.Post(() =>
                {
                    scanScheduled = false;
                    FollowValues();
                });
            }

            // The kind counts of all sources, one per kind.
            public void Publish()
            {
                var counts = ItemsCounts()
                    .Append(ModulatedCount())
                    .GroupBy(count => count.Category)
                    .Select(group => new KindCount(group.Key, group.Sum(count => count.Count)))
                    .Where(count => count.Count > 0)
                    .ToList();
                State.SetKindCounts(counts);
            }

            private IEnumerable<KindCount> ItemsCounts()
            {
                var items = GetItems(host);
                if (items is null)
                    yield break;

                yield return new KindCount(GetCategory(host), CountOf(items));
            }

            private KindCount ModulatedCount() =>
                new(TreeCategory.Modulator, followedValues.Count(value => value.IsModulated));

            private static int CountOf(IEnumerable items)
            {
                if (items is ICollection collection)
                    return collection.Count;

                return items.Cast<object>().Count();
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

            private void SubscribeValues()
            {
                if (!GetCountsModulated(host))
                    return;

                if (host is Card)
                    SubscribeModel();
                else
                    SubscribeEditors();
            }

            // The model holds each part of a vector as one value.
            private void SubscribeModel()
            {
                if (host.DataContext is not IModulatable model)
                    return;

                foreach (var value in model.Modulators.Bindables)
                    FollowValue(value);
            }

            // The editors of a vector hold one editor per part, so each part counts once.
            private void SubscribeEditors()
            {
                foreach (var editor in host.GetLogicalDescendants().OfType<UserControlModulatable>())
                {
                    editor.DataContextChanged += OnBodyChanged;
                    editor.DetachedFromLogicalTree += OnEditorDetached;
                    followedEditors.Add(editor);

                    if (editor.DataContext is IModulatorBindable value)
                        FollowValue(value);
                }
            }

            private void FollowValue(IModulatorBindable value)
            {
                if (followedValues.Contains(value))
                    return;

                followedValues.Add(value);
                if (value is INotifyPropertyChanged notifying)
                    notifying.PropertyChanged += OnValueChanged;
            }

            private void ReleaseValues()
            {
                foreach (var editor in followedEditors)
                {
                    editor.DataContextChanged -= OnBodyChanged;
                    editor.DetachedFromLogicalTree -= OnEditorDetached;
                }

                foreach (var value in followedValues.OfType<INotifyPropertyChanged>())
                    value.PropertyChanged -= OnValueChanged;

                followedEditors.Clear();
                followedValues.Clear();
            }

            private void OnValueChanged(object? sender, PropertyChangedEventArgs e)
            {
                if (e.PropertyName == nameof(IModulatorBindable.IsModulated))
                    Publish();
            }

            private void OnBodyChanged(object? sender, EventArgs e) => ScheduleScan();

            private void OnEditorDetached(object? sender, LogicalTreeAttachmentEventArgs e) => ScheduleScan();

            private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
            {
                ReleaseItems();
                SubscribeItems();
                ReleaseValues();
                SubscribeValues();
                Publish();
            }

            private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
            {
                ReleaseItems();
                ReleaseValues();
            }
        }
    }
}
