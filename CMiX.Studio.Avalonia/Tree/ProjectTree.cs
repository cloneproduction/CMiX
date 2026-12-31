// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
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
    private readonly TransactionManager transactions;
    private readonly PrefabManager compositions;
    private readonly Project project;
    private readonly VisibilityProcessor visibility;
    private readonly TreeNode root;
    private readonly TreeAddCatalogue adds;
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
        this.transactions = transactions;
        this.languageWatcher = languageWatcher;
        this.log = log;
        this.stackRules = stackRules;
        this.visibility = visibility;
        Shortcuts = shortcuts;
        Interface = interfaceState;
        this.project = project;
        compositions = project.CompositionManager;
        Views = new TreeViewSet();
        adds = new TreeAddCatalogue(repository, stackRules);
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

    public ShortcutMap Shortcuts { get; }

    public InterfaceState Interface { get; }

    public ObservableCollection<TreeNode> Roots => root.Children;

    public IReadOnlyList<TreeNode> VisibleNodes() => TreeWalk.VisibleEntries(Roots);

    // The entries that the active view shows. With no view, every entry under an open entry.
    public IReadOnlyList<TreeEntry> ShownEntries() => Views.ShownEntriesOfActiveView() ?? TreeSnapshot.Of(Roots).VisibleEntries();

    // No node gives the adds of the root stack.
    public IReadOnlyList<TreeAddGroup> GetAddGroups(TreeNode? node) => adds.GroupsFor(node ?? root);

    // No node gives the places from the root stack.
    public TreeAddPlaces PlacesOf(TreeAdd add, TreeNode? node) => TreeAddCatalogue.PlacesOf(add, node ?? root);

    // Runs the add at one of its places, as one undo step. Selects and inspects the new row under the owner row that the add used. A group can have two rows.
    // Gives the new row. When it is hidden, the selection, the cursor and the inspector stay and the result is null.
    // A search that does not show the new row ends.
    public TreeNode? AddItemAndSelect(TreeAdd add, TreeAddPlace place, Func<TreeNode, bool> isHidden)
    {
        if (ActionAt(add, place) is not { } execute)
            return null;

        var selected = Selection.SelectedNode;
        var cursor = Selection.CursorNode;
        var rowsBefore = place.Owner.Children.ToHashSet();
        using (transactions.Begin())
        {
            execute();
            if (NewRowOf(add, place, rowsBefore) is not { } row)
                return null;

            if (!isHidden(row))
            {
                Selection.Select(row, SelectionOrigin.Program);
                // The search can move the cursor to a match during the add.
                Selection.CursorNode = row;
                Inspector.Inspect(row);
                Search.ClearSearchThatHides(row);
                return row;
            }

            Selection.Select(selected, SelectionOrigin.Program);
            Selection.CursorNode = cursor;
            Search.ClearSearchThatHides(row);
            return null;
        }
    }

    // The step that an undo takes back next.
    public IUndoCommand? LastStep => transactions.LastStep;

    // Undoes the add when it is the last step, and selects its target again, or the nearest parent that is still in the tree. Else false.
    // The inspector shows that row when the undo removes the shown row.
    public bool TakeBackAdd(TreeAddStep add)
    {
        if (!ReferenceEquals(LastStep, add.Step))
            return false;

        var shown = Inspector.InspectedNode;
        transactions.Undo();
        var target = add.Target is null ? null : TreeWalk.NearestInTree(add.Target);
        if (ReferenceEquals(target, root))
            target = null;

        // A selection can be an undo step. This one is a part of the undo.
        using (transactions.Suspend())
            Selection.Select(target, SelectionOrigin.Program);
        Selection.CursorNode = target;
        if (!ReferenceEquals(shown, Inspector.InspectedNode))
            Inspector.Inspect(target);
        return true;
    }

    private Action? ActionAt(TreeAdd add, TreeAddPlace place)
    {
        if (place == add.Places.Default)
            return add.Execute;

        return add.Type is { } type ? () => adds.AddAt(place, type) : null;
    }

    // A content that came in a new scene is the row inside the new row.
    private static TreeNode? NewRowOf(TreeAdd add, TreeAddPlace place, IReadOnlySet<TreeNode> rowsBefore)
    {
        var added = place.Owner.Children.FirstOrDefault(row => !rowsBefore.Contains(row));
        if (!place.IsInNewScene)
            return added;

        return added?.Children.FirstOrDefault(row => row.Item?.GetType() == add.Type);
    }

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
