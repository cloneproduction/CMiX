// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.UI.Areas;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Settings
{
    // The interface settings of the Studio (StudioSettings.Interface), live, for the views and the Settings panel.
    // A change is kept in StudioSettingsFile.Current and saved when the window closes.
    public sealed partial class InterfaceState : ObservableObject
    {
        private readonly StudioSettingsFile? file;

        // With no file, nothing is read or saved.
        public InterfaceState()
        {
        }

        public InterfaceState(StudioSettingsFile file) => this.file = file;

        // The default values come from InterfaceSettings.
        private static readonly InterfaceSettings Defaults = new();

        // The hint strip of the keys under the tree. On by default.
        [ObservableProperty]
        private bool showKeyHints = Defaults.ShowKeyHints;

        // The tree of areas of the window. A change of a node writes the tree into the settings. Maximized is not saved.
        [ObservableProperty]
        private AreaTree areas = TreeOfSidePanels(Defaults);

        private readonly HashSet<AreaNode> watchedNodes = new();

        // A missing or broken file gives the defaults. A share that is not between 0 and 1 gives the default share.
        public void Load()
        {
            if (file == null)
                return;

            var settings = file.Load().Interface ?? new InterfaceSettings();
            ShowKeyHints = settings.ShowKeyHints;
            if (settings.Areas != null)
                Areas = new AreaTree(settings.Areas.ToNode(PanelChoice.Tree.Name));
            else
                Areas = TreeOfSidePanels(settings);
        }

        // The tree of the keys of the two side panels: the left panel side by side with the right panel.
        private static AreaTree TreeOfSidePanels(InterfaceSettings settings)
        {
            var ratio = Defaults.LeftColumnShare;
            if (AreaSplitShare.IsShare(settings.LeftColumnShare))
                ratio = settings.LeftColumnShare;

            var left = new AreaLeaf(PanelChoice.NamedOr(settings.LeftPanel, PanelChoice.Tree).Name);
            var right = new AreaLeaf(PanelChoice.NamedOr(settings.RightPanel, PanelChoice.Inspector).Name);
            return new AreaTree(new AreaSplit(SplitDirection.Horizontal, ratio, left, right));
        }

        partial void OnAreasChanged(AreaTree? oldValue, AreaTree newValue)
        {
            if (oldValue != null)
                oldValue.PropertyChanged -= OnTreeChanged;

            newValue.PropertyChanged += OnTreeChanged;
            WatchNodesOf(newValue);
        }

        private void OnTreeChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AreaTree.Root))
                WriteAreas();
        }

        private void OnNodeChanged(object? sender, PropertyChangedEventArgs e) => WriteAreas();

        private void WriteAreas()
        {
            WatchNodesOf(Areas);
            Change(settings => settings.Areas = AreaSettings.From(Areas.Root));
        }

        // Watches the nodes in the tree and stops to watch the nodes that left it.
        private void WatchNodesOf(AreaTree tree)
        {
            var nodes = new HashSet<AreaNode>();
            CollectNodes(tree.Root, nodes);
            foreach (var node in watchedNodes)
            {
                if (!nodes.Contains(node))
                    node.PropertyChanged -= OnNodeChanged;
            }

            foreach (var node in nodes)
            {
                if (!watchedNodes.Contains(node))
                    node.PropertyChanged += OnNodeChanged;
            }

            watchedNodes.Clear();
            watchedNodes.UnionWith(nodes);
        }

        private static void CollectNodes(AreaNode node, HashSet<AreaNode> nodes)
        {
            nodes.Add(node);
            if (node is AreaSplit split)
            {
                CollectNodes(split.First, nodes);
                CollectNodes(split.Second, nodes);
            }
        }

        partial void OnShowKeyHintsChanged(bool value) => Change(settings => settings.ShowKeyHints = value);

        // Changes one key of the current interface settings. The other keys keep their values.
        private void Change(Action<InterfaceSettings> change)
        {
            if (file == null)
                return;

            file.Current.Interface ??= new InterfaceSettings();
            change(file.Current.Interface);
        }
    }
}
