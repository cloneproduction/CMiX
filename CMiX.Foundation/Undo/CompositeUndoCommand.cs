// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.ExceptionServices;

namespace CMiX.Foundation.Undo;

public class CompositeUndoCommand : IUndoCommand, IDisposable
{
    private readonly List<IUndoCommand> _commands;

    public CompositeUndoCommand(List<IUndoCommand> commands)
    {
        _commands = commands;
    }

    // A command that throws takes back its own part, so only the commands before it are undone here.
    public void Execute()
    {
        var executed = new Stack<IUndoCommand>();
        try
        {
            foreach (var cmd in _commands)
            {
                cmd.Execute();
                executed.Push(cmd);
            }
        }
        catch
        {
            UndoAll(executed);
            throw;
        }
    }

    public void Undo()
    {
        if (UndoAll(_commands.AsEnumerable().Reverse()) is { } error)
            ExceptionDispatchInfo.Throw(error);
    }

    public void TakeBackUndo()
    {
        foreach (var cmd in _commands)
            cmd.TakeBackUndo();
    }

    // A command that throws does not stop the commands after it. Gives the first error, or null.
    private static Exception UndoAll(IEnumerable<IUndoCommand> commands)
    {
        Exception first = null;
        foreach (var cmd in commands)
        {
            try
            {
                cmd.Undo();
            }
            catch (Exception error)
            {
                first ??= error;
            }
        }

        return first;
    }

    // Ownership of the removed controls sits on the grouped commands, so dropping the group
    // has to hand the disposal down to them.
    public void Dispose()
    {
        foreach (var cmd in _commands)
            if (cmd is IDisposable disposable)
                disposable.Dispose();
    }
}
