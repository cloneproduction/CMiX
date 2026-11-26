// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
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
            _undoManager = undoManager;
            Project = project;
            Shortcuts = shortcuts;
            Interface = interfaceState;
            interfaceState.PropertyChanged += OnInterfacePropertyChanged;
            ShortcutSettings = new ShortcutSettings(shortcuts);
            UndoCommand = new RelayCommand(undoManager.Undo, () => undoManager.CanUndo);
            RedoCommand = new RelayCommand(undoManager.Redo, () => undoManager.CanRedo);
            undoManager.Changed += () =>
            {
                UndoCommand.NotifyCanExecuteChanged();
                RedoCommand.NotifyCanExecuteChanged();
            };
            ShowSettingsCommand = new RelayCommand(ShowSettings);
            ShowShortcutsCommand = new RelayCommand(ShowShortcuts);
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
        private readonly UndoManager _undoManager;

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

        // The settings panel edits the shortcuts with this.
        public ShortcutSettings ShortcutSettings { get; }

        // The settings panel edits the interface settings with this. The tree uses the same object.
        public InterfaceState Interface { get; }

        public IRelayCommand UndoCommand { get; }
        public IRelayCommand RedoCommand { get; }

        public IDisposable BeginUndoCapture() => _undoManager.Capture();

        // What the left and the right panel of the window show. The tree can be on both sides.
        public System.Collections.Generic.IReadOnlyList<PanelChoice> PanelChoices => PanelChoice.All;

        // The saved choice of the side, from InterfaceState. A change is saved there.
        public PanelChoice LeftPanel
        {
            get => PanelChoice.NamedOr(Interface.LeftPanel, PanelChoice.Tree);
            set
            {
                if (value != null)
                    Interface.LeftPanel = value.Name;
            }
        }

        public PanelChoice RightPanel
        {
            get => PanelChoice.NamedOr(Interface.RightPanel, PanelChoice.Inspector);
            set
            {
                if (value != null)
                    Interface.RightPanel = value.Name;
            }
        }

        // A change of a saved side choice raises the change of the panel choice.
        private void OnInterfacePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(InterfaceState.LeftPanel))
                OnPropertyChanged(nameof(LeftPanel));

            if (e.PropertyName == nameof(InterfaceState.RightPanel))
                OnPropertyChanged(nameof(RightPanel));
        }

        // A side panel shows the settings: the side that shows them already, else the right side.
        public IRelayCommand ShowSettingsCommand { get; }

        // The same as ShowSettingsCommand, and the Shortcuts section opens and comes into view.
        public IRelayCommand ShowShortcutsCommand { get; }

        // True until a TabSettings opens its Shortcuts section (see TabSettings).
        private bool _isShortcutsSectionRequested;
        public bool IsShortcutsSectionRequested
        {
            get => _isShortcutsSectionRequested;
            set => SetProperty(ref _isShortcutsSectionRequested, value);
        }

        private void ShowSettings() => ShowChoice(PanelChoice.Settings);

        private void ShowShortcuts()
        {
            ShowChoice(PanelChoice.Settings);
            IsShortcutsSectionRequested = true;
        }

        // A side that shows the choice keeps it. Else the right side shows it from now on.
        private void ShowChoice(PanelChoice choice)
        {
            if (LeftPanel == choice || RightPanel == choice)
                return;

            RightPanel = choice;
        }

        public AssetManager AssetManager { get; set; }
        public MainMenuViewModel MainMenu { get; }
        public ProjectFileViewModel ProjectFile { get; }
        public SettingsSyncViewModel SettingsSync { get; }
        public MainWindowController MainWindowController { get; set; }
        public Guid ID { get; set; }
    }
}
