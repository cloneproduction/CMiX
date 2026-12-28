// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Keyboard;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.Studio.Avalonia.Views.Tree.Input;
using CMiX.Studio.Avalonia.Views.Tree.Input.Drag;
using CMiX.Studio.Avalonia.Views.Tree.Input.Scroll;
using CMiX.UI.Areas;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Views.Tree;

// The screen hub of the tree. Its behaviors do the work. It gives them the context and attaches its hooks to the tree while the view is in the visual tree.
public partial class PanelProjectTree : UserControl, IFocusTarget
{
    // While an entry drag or a grab runs, the view has this class.
    public const string DraggingClass = "dragging";

    public static readonly StyledProperty<TreeViewSettings?> ViewSettingsProperty =
        AvaloniaProperty.Register<PanelProjectTree, TreeViewSettings?>(nameof(ViewSettings));

    // The toggles of the area that shows the view. Each view keeps its own. Null shows every kind of row.
    public TreeViewSettings? ViewSettings
    {
        get => GetValue(ViewSettingsProperty);
        set => SetValue(ViewSettingsProperty, value);
    }

    private readonly TreeViewHooks hooks;

    private ProjectTree? watched;

    public PanelProjectTree()
    {
        InitializeComponent();

        Context = new TreeContext(this);
        hooks = BuildHooks();
        KeyBindingTextGuard.Install(this);
    }

    private TreeViewHooks BuildHooks() =>
        new()
        {
            IsPointerOverTree = () => Context.State.IsPointerOverTree,
            IsTreeFocused = () => Context.State.IsTreeFocused,
            IsTextBoxFocused = () => Context.State.IsTextBoxFocused,
            IsFocusInOtherPanel = () => Context.State.IsFocusInOtherPanel,
            IsPanelFocused = () => Context.State.IsPanelFocused,
            IsInModeOrPopup = () => KeyHintPointer.Of(TopLevel.GetTopLevel(this))?.IsHeld == true,
            ToggleDragEntry = () => Context.Part<TreeDragSession>().ToggleNearCard(),
            CancelDrag = CancelDrag,
            CloseEntriesInView = CloseEntriesInView,
            AddAtTarget = () => Requests.AddAtTarget(),
            OpenMenuAtTarget = () => Requests.OpenMenuAtTarget(),
            CollapseOthers = () => Requests.CollapseOthers(),
            FocusTree = () => Requests.FocusTree(),
            RevealEntry = node => Requests.RevealEntry(node),
            StartGrab = node => Requests.StartGrab(node),
            StartRename = node => Requests.StartRename(node),
            ShownEntries = () => Context.Entries.ShownEntries()
        };

    // The cursor entry. The last control does not change it.
    public Control? FocusTarget(Control? last) => Requests.FocusTarget();

    private TreeScreenRequests Requests => Context.Part<TreeScreenRequests>();

    private void CancelDrag()
    {
        Context.Part<TreeEntryDrag>().Cancel();
        Context.Part<TreeGrab>().Cancel();
    }

    private void CloseEntriesInView(TreeNode? node, Func<IReadOnlyList<TreeNode>> close) =>
        Requests.CloseEntriesInView(node, close);

    internal TreeContext Context { get; }

    internal bool IsActiveView => watched?.IsActiveView(hooks) == true;

    internal TreeViewState State => Context.State;

    internal PanelTreeEntries Entries => entries;

    internal ScrollViewer Scroller => scroller;

    internal Control EndRoomSpace => endRoomSpace;

    internal TreeTooltips Tooltips => Context.Part<TreeEntryTooltips>().Tooltips;

    internal PanelAdd MenuAddPanel => Context.PanelAdd;

    internal ContextMenu? Menu => scroller.ContextMenu;

    internal TextBlock DragNote => dragNote;

    internal TreeEntryDrag EntryDrag => Context.Part<TreeEntryDrag>();

    internal TreeGrab Grab => Context.Part<TreeGrab>();

    internal TreeAutoScroll AutoScroll => Context.Part<TreeAutoScroll>();

    internal TreeHintMode HintMode => Context.Part<TreeHints>().Mode;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ViewSettingsProperty)
            entries.ViewSettings = ViewSettings;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (Context.Lifetime.IsAttached)
            watched?.DetachView(hooks);

        watched = DataContext as ProjectTree;
        if (Context.Lifetime.IsAttached)
            watched?.AttachView(hooks);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // The tree view model listens only while the view is attached.
        Context.Lifetime.Attach();
        watched?.AttachView(hooks);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        watched?.DetachView(hooks);
        Context.Lifetime.Detach();
        base.OnDetachedFromVisualTree(e);
    }
}
