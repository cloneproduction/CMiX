// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;

namespace CMiX.Core.Networking.Messages
{
    // Push sends this with the full project, so running peers adopt it.
    public record MessageProjectSnapshot(Guid ID, ProjectModel Model) : IStructuralMessage;
}
