// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Prefabs;

namespace CMiX.Foundation.Undo;

// A step that changes a list. Undo and Redo restore the selection of the list exactly.
public abstract class ItemListUndoCommand : IUndoCommand
{
    private IControl _selectedBefore;
    private IControl _selectedAfter;
    private IControl _selectedAtUndo;
    private bool _executedOnce;

    protected ItemListUndoCommand(IItemList list) => List = list;

    protected IItemList List { get; }

    public void Execute()
    {
        var selected = List.SelectedItem;
        if (!_executedOnce)
            _selectedBefore = selected;

        try
        {
            Change();
            if (_executedOnce)
                RestoreSelection(_selectedAfter);
        }
        catch
        {
            TakeBack(ChangeBack, selected);
            throw;
        }

        if (_executedOnce)
            return;
        _selectedAfter = List.SelectedItem;
        _executedOnce = true;
    }

    // The list finishes each change also when a listener throws, so the inverse change is always right.
    private void TakeBack(Action inverse, IControl selected)
    {
        IgnoreError(inverse);
        IgnoreError(() => RestoreSelection(selected));
    }

    // The same listener can throw again. The caller gets the first error.
    private static void IgnoreError(Action change)
    {
        try
        {
            change();
        }
        catch
        {
        }
    }

    public void Undo()
    {
        if (!_executedOnce)
            throw new InvalidOperationException("Execute the step before an undo.");
        _selectedAtUndo = List.SelectedItem;
        try
        {
            ChangeBack();
        }
        finally
        {
            RestoreSelection(_selectedBefore);
        }
    }

    public void TakeBackUndo() => TakeBack(Change, _selectedAtUndo);

    // The list change of the step.
    protected abstract void Change();

    // The inverse list change. A step that changes only the selection has none: the base restores it.
    protected virtual void ChangeBack() { }

    // Selects the item, or nothing, only when the list does not show it already.
    private void RestoreSelection(IControl item)
    {
        if (ReferenceEquals(List.SelectedItem, item))
            return;
        if (item is null) { List.ClearSelection(); return; }
        var index = List.IndexOf(item);
        if (index >= 0)
            List.SelectAt(index);
    }
}
