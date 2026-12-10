// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;

namespace CMiX.Studio.Avalonia.Views
{
    // The entry controls of the tree by the key of their entry. Only the entries in the entry window of the panel have a control.
    internal sealed class TreeEntryControls
    {
        private readonly PanelTreeEntries panel;
        private readonly TreeSurfaces surfaces;
        private readonly Dictionary<TreeEntryKey, EntryTree> entriesByKey = new();
        private readonly Dictionary<TreeEntryKey, TreeEntry> shownEntries = new();
        private readonly Dictionary<TreeNode, TreeEntryKey> keyByNode = new(ReferenceEqualityComparer.Instance);
        private readonly TreeSpareControls<EntryTree> spareEntries = new();

        private TreeLayout layout = TreeArrangement.Empty.Layout;
        private TreeDragLook? dragLook;

        public TreeEntryControls(PanelTreeEntries panel, TreeSurfaces surfaces)
        {
            this.panel = panel;
            this.surfaces = surfaces;
        }

        public TreeEntryWindow Window { get; private set; } = TreeEntryWindow.All;

        public IEnumerable<EntryTree> RealizedEntries => entriesByKey.Values;

        public EntryTree? RealizedEntryOf(TreeEntryKey key) => entriesByKey.GetValueOrDefault(key);

        // A shown entry outside the window gets its control now, so a reveal, a focus or a rename finds it.
        public EntryTree? EntryOf(TreeEntryKey key) => RealizedEntryOf(key) ?? RealizeOutsideWindow(key);

        public EntryTree? EntryOf(TreeNode node) => keyByNode.TryGetValue(node, out var key) ? EntryOf(key) : null;

        public TreePlace? PlaceOf(TreeNode node) => keyByNode.TryGetValue(node, out var key) ? layout.PlaceOf(key) : null;

        public void Show(IReadOnlyList<TreeEntry> entries, TreeLayout shown)
        {
            dragLook = null;
            ShowEntries(entries, shown);
        }

        public void ShowDrag(TreeDragLook look)
        {
            dragLook = look;
            ShowEntries(look.Entries, look.Layout);
        }

        // An entry that leaves the window slides out before its control goes. An entry that comes in slides from its last place.
        private void ShowEntries(IReadOnlyList<TreeEntry> entries, TreeLayout shown)
        {
            var before = layout;
            layout = shown;
            Window = panel.EntryWindow;
            Remember(entries);
            KeepSpare(TakeLeavingEntries(shown));
            foreach (var entry in entries)
            {
                var place = shown.PlaceOf(entry.Key)!;
                var control = entriesByKey.GetValueOrDefault(entry.Key);
                if (control == null && !Window.Overlaps(place.Y, place.EntryHeight))
                    continue;

                ShowEntry(control ?? TakeEntry(entry.Key, before.PlaceOf(entry.Key) ?? place), entry, place);
            }
        }

        // A control with the focus goes, so the focus keeper sees the lost focus. Every other control waits hidden for an entry.
        private void KeepSpare(List<EntryTree> leaving)
        {
            foreach (var control in leaving)
            {
                if (control.IsKeyboardFocusWithin)
                {
                    DropControl(control);
                    continue;
                }

                TreeEntrySlide.Snap(control);
                control.StopFlash();
                control.Place = null;
                spareEntries.Keep(control);
            }
        }

        private bool IsKept(EntryTree control, TreePlace place) =>
            Window.Overlaps(place.Y, place.EntryHeight) || Window.Overlaps(TreeEntrySlide.ShownTopOf(control), place.EntryHeight) || control.IsKeyboardFocusWithin;

        // A control whose entry is gone or leaves the window loses its key and can take an entry that comes into the window.
        private List<EntryTree> TakeLeavingEntries(TreeLayout shown)
        {
            var leaving = entriesByKey.Where(entry => !shownEntries.ContainsKey(entry.Key) || !IsKept(entry.Value, shown.PlaceOf(entry.Key)!)).ToList();
            foreach (var entry in leaving)
                entriesByKey.Remove(entry.Key);
            return leaving.Select(entry => entry.Value).ToList();
        }

        private void Remember(IReadOnlyList<TreeEntry> entries)
        {
            shownEntries.Clear();
            keyByNode.Clear();
            foreach (var entry in entries)
            {
                shownEntries[entry.Key] = entry;
                if (entry.Node != null)
                    keyByNode.TryAdd(entry.Node, entry.Key);
            }
        }

        private EntryTree? RealizeOutsideWindow(TreeEntryKey key)
        {
            if (!shownEntries.TryGetValue(key, out var entry) || layout.PlaceOf(key) is not { } place)
                return null;

            var control = TakeEntry(key, place);
            ShowEntry(control, entry, place);
            panel.PlaceEntryNow(control);
            surfaces.ShowMarks();
            return control;
        }

        // The dragged entry snaps into its landing place. Another entry slides from where it shows, unless its top stays.
        private void ShowEntry(EntryTree control, TreeEntry entry, TreePlace place)
        {
            var light = dragLook?.LightOf(entry.Key) ?? TreeEntryLight.Rest;
            var shownTop = TreeEntrySlide.ShownTopOf(control);
            var moves = PanelTreeEntries.GetTop(control) != place.Y;

            control.DataContext = entry.Node;
            control.IconKey = TreeEntryIcons.KeyOf(entry);
            control.ItemCount = entry.Node?.Children.Count ?? 0;
            control.Place = place;
            control.Padding = new Thickness(0, panel.EntryGap / 2);
            control.ShowLight(light);
            PanelTreeEntries.SetTop(control, place.Y);
            if (light == TreeEntryLight.Dragged)
                TreeEntrySlide.Snap(control);
            else if (moves)
                TreeEntrySlide.From(control, shownTop, panel.MoveDuration);
        }

        // A spare control, else a new control. It starts at the place its entry had in the last layout, or at its place when the entry is new in the tree.
        private EntryTree TakeEntry(TreeEntryKey key, TreePlace start)
        {
            var control = spareEntries.Take() ?? NewControl();
            PanelTreeEntries.SetTop(control, start.Y);
            entriesByKey[key] = control;
            return control;
        }

        private EntryTree NewControl()
        {
            var control = new EntryTree();
            panel.Children.Add(control);
            return control;
        }

        private void DropControl(EntryTree control)
        {
            panel.Children.Remove(control);
        }
    }
}
