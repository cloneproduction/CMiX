// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.Messages;

namespace CMiX.Foundation.Undo;

// Makes one action of the user one undo step and one message.
public sealed class TransactionManager
{
    private readonly UndoManager _undoManager;
    private readonly ControlMessenger _messenger;

    public TransactionManager(UndoManager undoManager, ControlMessenger messenger)
    {
        _undoManager = undoManager;
        _messenger = messenger;
    }

    public IUndoCommand LastStep => _undoManager.LastStep;

    // The changes in the scope are no undo step.
    public DepthScope Suspend() => _undoManager.Suspend();

    // A transaction in a transaction joins the outer one.
    public Transaction Begin()
    {
        var hold = _messenger.Hold();
        try
        {
            return new Transaction(hold, _undoManager.Capture());
        }
        catch
        {
            hold.Dispose();
            throw;
        }
    }

    // Runs the command and records it, as one undo step and one message. A command that throws leaves no change and no step.
    public void Run(IUndoCommand command)
    {
        using (var transaction = Begin())
        {
            try
            {
                command.Execute();
            }
            catch
            {
                transaction.Revert();
                _undoManager.DropCommand(command);
                throw;
            }

            _undoManager.Push(command);
        }
    }

    public void Undo()
    {
        using (_messenger.Hold())
            _undoManager.Undo();
    }

    public void Redo()
    {
        using (_messenger.Hold())
            _undoManager.Redo();
    }

    public void RecordAsOneStep(IControl control, Action action)
    {
        using (_messenger.Hold())
            _undoManager.RecordAsOneStep(control, action);
    }
}
