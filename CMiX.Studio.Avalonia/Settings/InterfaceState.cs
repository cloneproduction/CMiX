// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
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

        // The part of the height that the Tempo area takes in the default tree, from 0 to 1.
        private const double TempoRowShare = 0.12;

        // The hint strip of the keys under the tree. On by default.
        [ObservableProperty]
        private bool showKeyHints = Defaults.ShowKeyHints;

        // The tree of areas of the window. The Changed event of the tree writes the tree into the settings. Maximized is not saved.
        // The default tree has no handler. Only a tree from Load writes into the settings.
        [ObservableProperty]
        private AreaTree areas = TreeOfSidePanels(Defaults);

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

        // The tree of the keys of the two side panels under the Tempo area: the left panel side by side with the right panel.
        private static AreaTree TreeOfSidePanels(InterfaceSettings settings)
        {
            var ratio = Defaults.LeftColumnShare;
            if (AreaSplitShare.IsShare(settings.LeftColumnShare))
                ratio = settings.LeftColumnShare;

            var left = new AreaLeaf(PanelChoice.OfAreaKey(settings.LeftPanel).Name);
            var right = new AreaLeaf(PanelChoice.NamedOr(settings.RightPanel, PanelChoice.Inspector).Name);
            var sidePanels = new AreaSplit(SplitDirection.Horizontal, ratio, left, right);
            var tempo = new AreaLeaf(PanelChoice.Tempo.Name);
            return new AreaTree(new AreaSplit(SplitDirection.Vertical, TempoRowShare, tempo, sidePanels));
        }

        partial void OnAreasChanged(AreaTree? oldValue, AreaTree newValue)
        {
            if (oldValue != null)
                oldValue.Changed -= OnAreasTreeChanged;

            newValue.Changed += OnAreasTreeChanged;
        }

        private void OnAreasTreeChanged(object? sender, EventArgs e) => Change(settings => settings.Areas = AreaSettings.From(Areas.Root));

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
