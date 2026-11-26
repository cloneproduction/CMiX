// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using CMiX.Core;
using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Session;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.ViewModels
{
    public class MainViewModel : ObservableObject, IControl
    {
        public MainViewModel(Project project,
                             ProjectSession session,
                             SyncPeer sync,
                             ControlRepository controlRepository,
                             AssetManager assetManager,
                             MainWindowController mainWindowController,
                             MainMenuViewModel mainMenu,
                             ProjectFileViewModel projectFile,
                             SettingsSyncViewModel settingsSync,
                             ControlRegistry registry,
                             UndoManager undoManager,
                             ShortcutMap shortcuts,
                             InterfaceState interfaceState,
                             PathDropRules pathDropRules,
                             ProjectTree projectTree,
                             Views.PanelFocusCycle panelFocus)
        {
            PanelFocus = panelFocus;
            _session = session;
            Project = project;
            Shortcuts = shortcuts;
            Interface = interfaceState;
            ShortcutSettings = new ShortcutSettings(shortcuts);
            UndoCommand = new RelayCommand(undoManager.Undo, () => undoManager.CanUndo);
            RedoCommand = new RelayCommand(undoManager.Redo, () => undoManager.CanRedo);
            undoManager.Changed += () =>
            {
                UndoCommand.NotifyCanExecuteChanged();
                RedoCommand.NotifyCanExecuteChanged();
            };
            PickLeftPanelCommand = new RelayCommand<PanelChoice>(PickLeftPanel);
            PickRightPanelCommand = new RelayCommand<PanelChoice>(PickRightPanel);
            LeftPanelRows = RowsOf(PickLeftPanelCommand, _leftPanel);
            RightPanelRows = RowsOf(PickRightPanelCommand, _rightPanel);
            ShowSettingsCommand = new RelayCommand(ShowSettings);
            ShowShortcutsCommand = new RelayCommand(ShowShortcuts);
            BeginUndoCaptureCommand = new RelayCommand(undoManager.BeginCapture);
            EndUndoCaptureCommand = new RelayCommand(undoManager.EndCapture);
            PathDropRules = pathDropRules;
            ProjectTree = projectTree;
            Sync = sync;
            MainWindowController = mainWindowController;
            AssetManager = assetManager;
            MainMenu = mainMenu;
            ProjectFile = projectFile;
            SettingsSync = settingsSync;
            ControlRepository = controlRepository;
            // This clear runs last. The session activates the six lists by hand, so a nested control must not activate them again.
            registry.Clear();
        }

        private readonly ProjectSession _session;

        public IControlModel ToModel()
        {
            throw new NotImplementedException();
        }

        public void FromModel(IControlModel model)
        {
            throw new NotImplementedException();
        }

        public SyncPeer Sync { get; set; }
        public PrefabManager ColorPaletteManager => _session.ColorPalettes;
        public PrefabManager BeatManager => _session.Beats;
        public PrefabManager LightManager => _session.Lights;
        public PrefabManager EntityManager => _session.Entities;
        public PrefabManager TextureManager => _session.Textures;
        public PrefabManager CameraManager => _session.Cameras;
        // The views bind ControlRepository from the window and from a manager with the same path.
        public ControlRepository ControlRepository { get; set; }
        public Project Project { get; set; }
        public ProjectTree ProjectTree { get; }

        // The rules of dropped files. The drop behaviors of the views take it from here.
        public PathDropRules PathDropRules { get; }

        // The keyboard shortcuts. The key bindings of the window and of the tree read their gestures here.
        public ShortcutMap Shortcuts { get; }

        // The panel keys of the window (Window.*, Tree.Focus) run its commands.
        public Views.PanelFocusCycle PanelFocus { get; }

        // The settings tab edits the shortcuts with this.
        public ShortcutSettings ShortcutSettings { get; }

        // The settings tab edits the interface settings with this. The tree uses the same object.
        public InterfaceState Interface { get; }

        public IRelayCommand UndoCommand { get; }
        public IRelayCommand RedoCommand { get; }

        public IRelayCommand BeginUndoCaptureCommand { get; }
        public IRelayCommand EndUndoCaptureCommand { get; }

        // What the left and the right panel of the window show. The tree can be on both sides.
        public System.Collections.Generic.IReadOnlyList<PanelChoice> PanelChoices => PanelChoice.All;

        private PanelChoice _leftPanel = PanelChoice.Tree;
        public PanelChoice LeftPanel
        {
            get => _leftPanel;
            set
            {
                if (SetProperty(ref _leftPanel, value))
                    Check(LeftPanelRows, value);
            }
        }

        private PanelChoice _rightPanel = PanelChoice.Tabs;
        public PanelChoice RightPanel
        {
            get => _rightPanel;
            set
            {
                if (SetProperty(ref _rightPanel, value))
                    Check(RightPanelRows, value);
            }
        }

        // The rows of the View menu: one per choice, the row of the current choice is checked.
        public System.Collections.Generic.IReadOnlyList<PanelChoiceRow> LeftPanelRows { get; }
        public System.Collections.Generic.IReadOnlyList<PanelChoiceRow> RightPanelRows { get; }

        public IRelayCommand<PanelChoice> PickLeftPanelCommand { get; }
        public IRelayCommand<PanelChoice> PickRightPanelCommand { get; }

        private void PickLeftPanel(PanelChoice? choice)
        {
            if (choice != null)
                LeftPanel = choice;
        }

        private void PickRightPanel(PanelChoice? choice)
        {
            if (choice != null)
                RightPanel = choice;
        }

        // The Settings tab of the tabs on the side that ShowTabs picks becomes the selected tab.
        public IRelayCommand ShowSettingsCommand { get; }

        // The same as ShowSettingsCommand, and the Shortcuts section opens and comes into view.
        public IRelayCommand ShowShortcutsCommand { get; }

        // The tabs of the side in the arguments answer (see PanelMainTabs).
        public event EventHandler<PanelSidePosition>? SettingsShowRequested;

        public event EventHandler<PanelSidePosition>? ShortcutsShowRequested;

        private void ShowSettings()
        {
            var position = ShowTabs();
            SettingsShowRequested?.Invoke(this, position);
        }

        private void ShowShortcuts()
        {
            var position = ShowTabs();
            ShortcutsShowRequested?.Invoke(this, position);
        }

        // The left side when it shows the tabs. Else the right side, which shows the tabs from now on.
        private PanelSidePosition ShowTabs()
        {
            if (LeftPanel == PanelChoice.Tabs)
                return PanelSidePosition.Left;

            RightPanel = PanelChoice.Tabs;
            return PanelSidePosition.Right;
        }

        private static System.Collections.Generic.IReadOnlyList<PanelChoiceRow> RowsOf(IRelayCommand<PanelChoice> pickCommand, PanelChoice current)
        {
            var rows = PanelChoice.All.Select(choice => new PanelChoiceRow(choice, pickCommand)).ToList();
            Check(rows, current);
            return rows;
        }

        private static void Check(System.Collections.Generic.IReadOnlyList<PanelChoiceRow> rows, PanelChoice current)
        {
            foreach (var row in rows)
                row.IsChecked = row.Choice == current;
        }
        public AssetManager AssetManager { get; set; }
        public MainMenuViewModel MainMenu { get; }
        public ProjectFileViewModel ProjectFile { get; }
        public SettingsSyncViewModel SettingsSync { get; }
        public MainWindowController MainWindowController { get; set; }
        public Guid ID { get; set; }
    }
}
