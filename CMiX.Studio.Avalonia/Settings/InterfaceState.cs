// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Settings
{
    // The interface settings of the Studio (StudioSettings.Interface), live, for the views and the Settings panel. A change is saved at once.
    // The save keeps the other parts of the file.
    public sealed partial class InterfaceState : ObservableObject
    {
        private bool loading;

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

        // The Name of the PanelChoice of the left side panel. MainViewModel gives the tree for a name that it does not know.
        [ObservableProperty]
        private string leftPanel = Defaults.LeftPanel;

        // The Name of the PanelChoice of the right side panel. MainViewModel gives the inspector for a name that it does not know.
        [ObservableProperty]
        private string rightPanel = Defaults.RightPanel;

        // The part of the width of the two side panels that the left panel takes, from 0 to 1. MainWindow applies it.
        [ObservableProperty]
        private double leftColumnShare = Defaults.LeftColumnShare;

        // A missing or broken file gives the defaults. A share that is not between 0 and 1 gives the default share.
        public void Load()
        {
            if (file == null)
                return;

            var settings = file.Load().Interface ?? new InterfaceSettings();
            loading = true;
            try
            {
                ShowKeyHints = settings.ShowKeyHints;
                LeftPanel = settings.LeftPanel;
                RightPanel = settings.RightPanel;
                LeftColumnShare = Defaults.LeftColumnShare;
                if (IsShare(settings.LeftColumnShare))
                    LeftColumnShare = settings.LeftColumnShare;
            }
            finally
            {
                loading = false;
            }
        }

        public static bool IsShare(double value) => value > 0 && value < 1;

        partial void OnShowKeyHintsChanged(bool value) => Save(settings => settings.ShowKeyHints = value);

        partial void OnLeftPanelChanged(string value) => Save(settings => settings.LeftPanel = value);

        partial void OnRightPanelChanged(string value) => Save(settings => settings.RightPanel = value);

        partial void OnLeftColumnShareChanged(double value) => Save(settings => settings.LeftColumnShare = value);

        // Changes one key of the saved interface settings. The other keys keep their saved values.
        private void Save(Action<InterfaceSettings> change)
        {
            if (loading || file == null)
                return;

            var settings = file.Load();
            settings.Interface ??= new InterfaceSettings();
            change(settings.Interface);
            try
            {
                file.Save(settings);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The value stays in use until the Studio closes.
            }
        }
    }
}
