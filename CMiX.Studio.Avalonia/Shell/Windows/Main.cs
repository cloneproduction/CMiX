// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tree;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Windows;

public class Main : ObservableObject
{
    public Main(Project project,
                         ProjectSession session,
                         ControlRepository controlRepository,
                         AssetManager assetManager,
                         MainMenu mainMenu,
                         ProjectFile projectFile,
                         StartPage startPage,
                         NetworkStatus networkStatus,
                         Preferences preferences,
                         UndoManager undoManager,
                         TransactionManager transactions,
                         ShortcutMap shortcuts,
                         InterfaceState interfaceState,
                         RecentAddsState recentAdds,
                         ProjectTree projectTree,
                         MasterBeatTempo tempo,
                         Log log,
                         PreviewReceivers previewReceivers,
                         PreviewSources previewSources,
                         PreviewSelection previewSelection)
    {
        Tempo = tempo;
        Log = log;
        PreviewReceivers = previewReceivers;
        PreviewSources = previewSources;
        PreviewSelection = previewSelection;
        _session = session;
        _undoManager = undoManager;
        Project = project;
        Shortcuts = shortcuts;
        Interface = interfaceState;
        interfaceState.PropertyChanged += OnInterfacePropertyChanged;
        RecentAdds = recentAdds;
        UndoCommand = new RelayCommand(transactions.Undo, () => undoManager.CanUndo && !startPage.IsOpen);
        RedoCommand = new RelayCommand(transactions.Redo, () => undoManager.CanRedo && !startPage.IsOpen);
        undoManager.Changed += UpdateUndoAndRedo;
        startPage.PropertyChanged += OnStartPagePropertyChanged;
        ProjectTree = projectTree;
        AssetManager = assetManager;
        MainMenu = mainMenu;
        ProjectFile = projectFile;
        StartPage = startPage;
        NetworkStatus = networkStatus;
        Preferences = preferences;
        ControlRepository = controlRepository;
    }

    private readonly ProjectSession _session;
    private readonly UndoManager _undoManager;

    // The tempo strip under the menu.
    public MasterBeatTempo Tempo { get; }

    // The footer shows the latest entry of this log.
    public Log Log { get; }

    // The preview panels show the images of the engine with these, one receiver per source.
    public PreviewReceivers PreviewReceivers { get; }

    // The sources that a preview panel can show.
    public PreviewSources PreviewSources { get; }

    // The item that the preview panels show, and their pin.
    public PreviewSelection PreviewSelection { get; }

    // Each Preview panel has its own.
    public PreviewArea CreatePreviewArea() => new(PreviewSources, PreviewReceivers, PreviewSelection, Shortcuts);

    public PrefabManager ColorPaletteManager => _session.ColorPalettes;
    public PrefabManager BeatManager => _session.Beats;
    public PrefabManager LightManager => _session.Lights;
    public PrefabManager EntityManager => _session.Entities;
    public PrefabManager TextureManager => _session.Textures;
    public PrefabManager CameraManager => _session.Cameras;
    // The views bind ControlRepository from the window and from a manager with the same path.
    public ControlRepository ControlRepository { get; }
    public Project Project { get; }
    public ProjectTree ProjectTree { get; }

    // The keyboard shortcuts. The key bindings of the window and of the tree read their gestures here.
    public ShortcutMap Shortcuts { get; }

    // The settings panel edits the interface settings with this. The tree uses the same object.
    public InterfaceState Interface { get; }

    // The Add popups show and remember the last added types with this.
    public RecentAddsState RecentAdds { get; }

    public IRelayCommand UndoCommand { get; }
    public IRelayCommand RedoCommand { get; }

    public IDisposable BeginUndoCapture() => _undoManager.Capture();

    public StrokeUndoScope BeginStrokeCapture() => new(_undoManager.Capture());

    // The tree of areas of the window, from InterfaceState. A change is saved there.
    public CMiX.UI.Areas.Tree.AreaTree Areas => Interface.Areas;

    private void OnInterfacePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(InterfaceState.Areas))
            OnPropertyChanged(nameof(Areas));
    }

    private void OnStartPagePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StartPage.IsOpen))
            UpdateUndoAndRedo();
    }

    private void UpdateUndoAndRedo()
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
    }

    public AssetManager AssetManager { get; }
    public MainMenu MainMenu { get; }
    public ProjectFile ProjectFile { get; }
    public StartPage StartPage { get; }

    // The title bar, the Network panel and its bar show this.
    public NetworkStatus NetworkStatus { get; }

    // The views open the pages of Preferences with this.
    public Preferences Preferences { get; }
}
