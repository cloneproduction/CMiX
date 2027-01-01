// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Undo;

public interface IUndoCommand
{
    // An execute that throws leaves no change.
    void Execute();

    // An undo that throws still finishes its change, then the first error goes out.
    void Undo();

    // Makes the state again that an undo that threw found. It throws nothing: the caller has the first error.
    void TakeBackUndo();
}
