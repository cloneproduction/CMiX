// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.Engine;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.FileDrop;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Commands;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree;

// The rows of the project. It makes the parts of the tree and connects them.
public sealed class ProjectTree : IDisposable, ITreeNodeOwner
{
    private readonly Project project;
    private readonly VisibilityProcessor visibility;
    private readonly LanguageWatcher languageWatcher;
    private readonly TreeFileDropRules fileDrop;
    private readonly TreeNode root;

    public ProjectTree(Project project, TransactionManager transactions, Log log,
        ShortcutMap shortcuts, PathDropRules pathDrop, InterfaceState interfaceState, VisibilityProcessor visibility,
        StackRules stackRules, ControlRepository repository, OutputRules outputRules,
        LanguageWatcher languageWatcher, UndoManager undo)
    {
        this.project = project;
        this.visibility = visibility;
        this.languageWatcher = languageWatcher;
        Shortcuts = shortcuts;
        Interface = interfaceState;
        Views = new TreeViewSet();
        fileDrop = new TreeFileDropRules(pathDrop, project.CompositionManager, transactions);
        var openState = new TreeOpenState(Views);
        Selection = new TreeSelection(transactions, GetRoot);
        Inspector = new TreeInspector(Selection, repository, outputRules, project.OutputMappingManager, undo);
        Search = new TreeSearch(() => Roots, () => Drag.IsDragging);
        SearchCursor = new TreeSearchCursor(Selection, Search, openState, Views);
        var dropRules = new TreeDropRules();
        Drag = new TreeDragState(dropRules, Search, GetRoot);
        Drops = new TreeDropEdit(transactions, new TreeDrop(dropRules, log, stackRules, transactions), Selection, Inspector, GetRoot);
        Adds = new TreeAddEdit(transactions, new TreeAddCatalogue(repository, stackRules), Selection, Inspector, Search, GetRoot);
        var keyRules = new TreeKeyRules(Drag, Views);
        ItemCommands = new TreeItemCommands(Selection, Inspector, Drag, Views, keyRules, stackRules, log, GetRoot);
        OpenCommands = new TreeOpenCommands(Selection, openState, Drag, Views, keyRules, GetRoot, ShownEntries);
        HideCommands = new TreeHideCommands(Selection, new TreeEdit(transactions), Drag, keyRules, GetRoot);
        SearchCommands = new TreeSearchCommands(Search, SearchCursor, Drag, Views, keyRules);
        ViewCommands = new TreeViewCommands(Selection, Inspector, openState, Drag, Views, keyRules);
        // The rows under the root are the items of the root stack: no Project row.
        root = new TreeNode(this, null, null, null, "Project", TreeGroup.GroupsOf(project));
        languageWatcher.Changed += OnLanguageChanged;
    }

    public TreeViewSet Views { get; }

    public TreeSelection Selection { get; }

    public TreeInspector Inspector { get; }

    public TreeSearch Search { get; }

    public TreeSearchCursor SearchCursor { get; }

    public TreeDragState Drag { get; }

    public TreeDropEdit Drops { get; }

    public TreeAddEdit Adds { get; }

    public TreeItemCommands ItemCommands { get; }

    public TreeOpenCommands OpenCommands { get; }

    public TreeHideCommands HideCommands { get; }

    public TreeSearchCommands SearchCommands { get; }

    public TreeViewCommands ViewCommands { get; }

    public ShortcutMap Shortcuts { get; }

    public InterfaceState Interface { get; }

    public ObservableCollection<TreeNode> Roots => root.Children;

    public IReadOnlyList<TreeNode> VisibleNodes() => TreeWalk.VisibleEntries(Roots);

    // The entries that the active view shows. With no view, every entry under an open entry.
    public IReadOnlyList<TreeEntry> ShownEntries() => Views.ShownEntriesOfActiveView() ?? TreeSnapshot.Of(Roots).VisibleEntries();

    // A view that goes takes back only its own hooks, so the other view keeps working.
    public void AttachView(TreeViewHooks view) => Views.Attach(view);

    public void DetachView(TreeViewHooks view) => Views.Detach(view);

    public bool IsActiveView(TreeViewHooks view) => Views.IsActiveView(view);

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

    void ITreeNodeOwner.SelectFromModel(TreeNode node) => Selection.SelectFromModel(node);

    void ITreeNodeOwner.ListChanged()
    {
        ItemCommands.RefreshCommands();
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

    private TreeNode GetRoot() => root;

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
}
