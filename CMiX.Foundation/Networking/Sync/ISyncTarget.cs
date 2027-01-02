// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.Messages;

namespace CMiX.Foundation.Networking.Sync;

// The local state a peer syncs. Capture, ApplySnapshot and Apply run on the dispatcher thread.
public interface ISyncTarget
{
    // Returns the model of the whole local state.
    IControlModel Capture();

    // Replaces the local state with the model of a snapshot.
    void ApplySnapshot(IControlModel model);

    void Apply(IMessage message);

    // Returns true when the two models hold the same state. It runs off the dispatcher thread.
    bool AreSame(IControlModel local, IControlModel stored);
}
