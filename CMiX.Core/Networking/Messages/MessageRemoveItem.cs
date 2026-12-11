// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Messages
{
    public record MessageRemoveItem(Guid ID, Guid ModelID, int SelectedIndex) : IListMessage, IStructuralMessage;
}
