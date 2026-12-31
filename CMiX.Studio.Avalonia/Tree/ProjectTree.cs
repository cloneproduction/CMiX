// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using CMiX.Core;
using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.Engine;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Shell.FileDrop;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree;

public sealed partial class ProjectTree : ObservableObject, IDisposable, ITreeNodeOwner
{
    private readonly PrefabManager compositions;
    private readonly Project project;
    private readonly VisibilityProcessor visibility;
    private readonly TreeNode root;
    private readonly TreeFileDropRules fileDrop;
    private readonly TreeEdit edit;
    private readonly TreeOpenState openState;
    private readonly Log log;
    private readonly StackRules stackRules;
    private readonly LanguageWatcher languageWatcher;

    public ProjectTree(Project project, TransactionManager transactions, Log log,
        ShortcutMap shortcuts, PathDropRules pathDrop, InterfaceState interfaceState, VisibilityProcessor visibility,
        StackRules stackRules, ControlRepository repository, OutputRules outputRules,
        LanguageWatcher languageWatcher, UndoManager undo)
    {
        this.languageWatcher = languageWatcher;
        this.log = log;
        this.stackRules = stackRules;
        this.visibility = visibility;
        Shortcuts = shortcuts;
        Interface = interfaceState;
        this.project = project;
        compositions = project.CompositionManager;
        Views = new TreeViewSet();
        fileDrop = new TreeFileDropRules(pathDrop, compositions, transactions);
        edit = new TreeEdit(transactions);
        openState = new TreeOpenState(Views);
        Selection = new TreeSelection(transactions, GetRoot);
        Selection.AfterPropertyChanged += OnSelectionChanged;
        Inspector = new TreeInspector(Selection, repository, outputRules, project.OutputMappingManager, undo);
        Search = new TreeSearch(() => Roots, () => Drag.IsDragging);
        Search.ActiveChanged += OnSearchActiveChanged;
        SearchCursor = new TreeSearchCursor(Selection, Search, openState, Views);
        var dropRules = new TreeDropRules();
        Drag = new TreeDragState(dropRules, Search, GetRoot);
        Drag.DraggingChanged += OnDraggingChanged;
        Drops = new TreeDropEdit(transactions, new TreeDrop(dropRules, log, stackRules, transactions), Selection, Inspector, GetRoot);
        Adds = new TreeAddEdit(transactions, new TreeAddCatalogue(repository, stackRules), Selection, Inspector, Search, GetRoot);
        // The rows under the root are the items of the root stack: no Project row.
        root = new TreeNode(this, null, null, null, "Project", TreeGroup.GroupsOf(project));
        languageWatcher.Changed += OnLanguageChanged;
    }

    // These keys change only the open state: no undo step and no wire message.

    public IReadOnlyList<TreeNode> CloseOtherEntries()
    {
        if (Drag.IsDragging || Selection.TargetNode is not { } target)
            return [];

        return openState.CollapseOthers(Roots, target);
    }

    // A view that goes takes back only its own hooks, so the other view keeps working.
    public void AttachView(TreeViewHooks view) => Views.Attach(view);

    public void DetachView(TreeViewHooks view) => Views.Detach(view);

    public bool IsActiveView(TreeViewHooks view) => Views.IsActiveView(view);

    public TreeViewSet Views { get; }

    public TreeSelection Selection { get; }

    public TreeInspector Inspector { get; }

    public TreeSearch Search { get; }

    public TreeSearchCursor SearchCursor { get; }

    public TreeDragState Drag { get; }

    public TreeDropEdit Drops { get; }

    public TreeAddEdit Adds { get; }

    public ShortcutMap Shortcuts { get; }

    public InterfaceState Interface { get; }

    public ObservableCollection<TreeNode> Roots => root.Children;

    public IReadOnlyList<TreeNode> VisibleNodes() => TreeWalk.VisibleEntries(Roots);

    // The entries that the active view shows. With no view, every entry under an open entry.
    public IReadOnlyList<TreeEntry> ShownEntries() => Views.ShownEntriesOfActiveView() ?? TreeSnapshot.Of(Roots).VisibleEntries();

    private TreeNode GetRoot() => root;

    private TargetPlace? PlaceOfTarget() => TargetPlace.Of(Selection.TargetNode?.Owner, Selection.TargetNode?.Item);

    private void OnSelectionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TreeSelection.TargetNode))
            RefreshCommands();
        else if (e.PropertyName == nameof(TreeSelection.CursorNode))
            OpenSelectedCommand.NotifyCanExecuteChanged();
    }

    private void OnSearchActiveChanged() => ClearSearchCommand.NotifyCanExecuteChanged();

    private void OnDraggingChanged()
    {
        FocusSearchCommand.NotifyCanExecuteChanged();
        ClearSearchCommand.NotifyCanExecuteChanged();
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        if (Search.RefreshNames())
            SearchCursor.KeepCursorOnMatch();
    }

    // A list or a name changed.
    private void RefreshSearchAfterEdit()
    {
        Search.Refresh();
        SearchCursor.KeepCursorShown();
    }

    void ITreeNodeOwner.SelectFromModel(TreeNode node) => Selection.SelectFromModel(node);

    void ITreeNodeOwner.ListChanged()
    {
        RefreshCommands();
        RefreshSearchAfterEdit();
    }

    // The order: the selected rows, the inspector, the cursor, the selected row.
    void ITreeNodeOwner.NodeRemoved(TreeNode node)
    {
        Selection.ForgetSelectedUnder(node);
        Inspector.LeaveRemoved(node);
        SearchCursor.LeaveRemoved(node);
        Selection.LeaveRemoved(node);
    }

    void ITreeNodeOwner.EntryExpandedChanged(TreeNode node) => SearchCursor.LeaveClosed(node);

    bool ITreeNodeOwner.IsLoading => project.IsLoading;

    VisibilityProcessor ITreeNodeOwner.Visibility => visibility;

    void ITreeNodeOwner.RefreshSearch() => RefreshSearchAfterEdit();

    public bool IsPathTarget(TreeNode node) => fileDrop.IsTarget(node);

    public bool AcceptsPath(string path) => fileDrop.Accepts(path);

    public bool CanDropPaths(IEnumerable<string> paths) => fileDrop.CanDrop(paths);

    public void DropPaths(TreeNode? hovered, IReadOnlyList<string> paths) => fileDrop.Drop(hovered, paths);

    public void Dispose()
    {
        languageWatcher.Changed -= OnLanguageChanged;
        Inspector.Dispose();
        root.Dispose();
    }
}
