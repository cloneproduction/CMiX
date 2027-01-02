// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;

namespace CMiX.Studio.Avalonia.Tests.Support;

// A sync target that cannot apply a project.
public sealed class ThrowingSyncTarget : ISyncTarget
{
    public IControlModel Capture() => throw new InvalidOperationException("The capture failed.");

    public void ApplySnapshot(IControlModel model) => throw new InvalidOperationException("The apply failed.");

    public void Apply(IMessage message) => throw new InvalidOperationException("The apply failed.");

    public bool AreSame(IControlModel local, IControlModel stored) => throw new InvalidOperationException("The compare failed.");
}
