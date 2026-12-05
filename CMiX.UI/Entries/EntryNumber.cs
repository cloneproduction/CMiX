// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Entries
{
    // The place of an entry in the list, from 1. Track on an ItemsControl sets Value on each container,
    // so the template of the item can show it, for example Step 1. The number follows the moves.
    public static class EntryNumber
    {
        public static readonly AttachedProperty<bool> TrackProperty =
            AvaloniaProperty.RegisterAttached<ItemsControl, bool>(
                "Track",
                typeof(EntryNumber));

        public static bool GetTrack(ItemsControl obj) => obj.GetValue(TrackProperty);
        public static void SetTrack(ItemsControl obj, bool value) => obj.SetValue(TrackProperty, value);

        public static readonly AttachedProperty<int> ValueProperty =
            AvaloniaProperty.RegisterAttached<Control, int>(
                "Value",
                typeof(EntryNumber));

        public static int GetValue(Control obj) => obj.GetValue(ValueProperty);
        public static void SetValue(Control obj, int value) => obj.SetValue(ValueProperty, value);

        static EntryNumber()
        {
            TrackProperty.Changed.AddClassHandler<ItemsControl>(OnTrackChanged);
        }

        private static void OnTrackChanged(ItemsControl list, AvaloniaPropertyChangedEventArgs e)
        {
            list.ContainerPrepared -= OnContainerPrepared;
            list.ContainerIndexChanged -= OnContainerIndexChanged;

            if (!e.GetNewValue<bool>())
                return;

            list.ContainerPrepared += OnContainerPrepared;
            list.ContainerIndexChanged += OnContainerIndexChanged;

            foreach (var container in list.GetRealizedContainers())
                SetValue(container, list.IndexFromContainer(container) + 1);
        }

        private static void OnContainerPrepared(object? sender, ContainerPreparedEventArgs e) =>
            SetValue(e.Container, e.Index + 1);

        private static void OnContainerIndexChanged(object? sender, ContainerIndexChangedEventArgs e) =>
            SetValue(e.Container, e.NewIndex + 1);
    }
}
