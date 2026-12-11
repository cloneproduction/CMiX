// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.Studio.Avalonia.Views.Tree.Input;
using CMiX.Studio.Avalonia.Views.Tree.Input.Scroll;
using CMiX.UI.FileDrop;

namespace CMiX.Studio.Avalonia.FileDrop
{
    // Files from disk over the entries of the tree, with the rules of TreeFileDropRules.
    internal sealed class TreeFileDropInput : TreeBehavior
    {
        private ProjectTree? tree;
        private DropFiles? dropFiles;

        private Control Host => Context.Scroller;

        private PanelTreeEntries Entries => Context.Entries;

        protected override void OnWatch(ProjectTree attached)
        {
            tree = attached;
            DragDrop.SetAllowDrop(Host, true);
            Host.AddHandler(DragDrop.DragEnterEvent, OnDragEnter);
            Host.AddHandler(DragDrop.DragOverEvent, OnDragOver);
            Host.AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
            Host.AddHandler(DragDrop.DropEvent, OnDrop);
        }

        protected override void OnUnwatch()
        {
            Host.RemoveHandler(DragDrop.DragEnterEvent, OnDragEnter);
            Host.RemoveHandler(DragDrop.DragOverEvent, OnDragOver);
            Host.RemoveHandler(DragDrop.DragLeaveEvent, OnDragLeave);
            Host.RemoveHandler(DragDrop.DropEvent, OnDrop);
            Entries.Surfaces.MarkDropTarget(null);
            dropFiles = null;
            tree = null;
        }

        private static bool IsFileDrag(DragEventArgs e) => e.Data.Contains(DataFormats.Files);

        // DragOver reads no disk.
        private DropFiles? FilesOf(DragEventArgs e)
        {
            if (tree is not { } shown)
                return null;

            if (dropFiles == null || !ReferenceEquals(dropFiles.Data, e.Data))
                dropFiles = DropFiles.Classify(e.Data, FileDropMode.FilesAndFolders, shown.AcceptsPath);
            return dropFiles;
        }

        private void OnDragEnter(object? sender, DragEventArgs e)
        {
            if (IsFileDrag(e))
                FilesOf(e);
        }

        // Over a child of a layer, or under the entries, nothing is marked.
        private void OnDragOver(object? sender, DragEventArgs e)
        {
            if (!IsFileDrag(e))
                return;

            e.Handled = true;
            e.DragEffects = DragDropEffects.None;
            Entries.Surfaces.MarkDropTarget(null);
            if (tree is not { } shown || FilesOf(e) is not { IsAccepted: true })
            {
                Part<TreeAutoScroll>().Stop();
                return;
            }

            Part<TreeAutoScroll>().Track(e.GetPosition(Host).Y);
            e.DragEffects = DragDropEffects.Copy;
            if (EntryTree.Of(e.Source)?.DataContext is TreeNode hovered && shown.IsPathTarget(hovered))
                Entries.Surfaces.MarkDropTarget(hovered);
        }

        // A leave of one entry inside the tree keeps the record.
        private void OnDragLeave(object? sender, DragEventArgs e)
        {
            Entries.Surfaces.MarkDropTarget(null);
            if (!DropFiles.LeavesControl(Host, e))
                return;

            dropFiles = null;
            Part<TreeAutoScroll>().Stop();
        }

        private void OnDrop(object? sender, DragEventArgs e)
        {
            if (!IsFileDrag(e))
                return;

            e.Handled = true;
            Entries.Surfaces.MarkDropTarget(null);
            Part<TreeAutoScroll>().Stop();
            var files = FilesOf(e);
            dropFiles = null;
            if (tree is { } shown && files != null)
                shown.DropPaths(EntryTree.Of(e.Source)?.DataContext as TreeNode, files.Accepted);
        }
    }
}
