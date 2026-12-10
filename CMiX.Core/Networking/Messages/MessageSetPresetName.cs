// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Messages
{
    // Gives the preset name of a filter in the list. The preset values travel as MessageValueChanged.
    public record MessageSetPresetName(Guid ID, Guid ControlID, string Name) : IMessage;
}
