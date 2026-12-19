// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking.Messages;

// Push sends this with the full project, so running peers adopt it.
public record MessageProjectSnapshot(Guid ID, IControlModel Model) : IStructuralMessage;
