// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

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
            foreach (var cmd in executed)
                cmd.Undo();
            throw;
        }
    }

    public void Undo()
    {
        foreach (var cmd in _commands.AsEnumerable().Reverse())
            cmd.Undo();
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
