// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Prefabs
{
    // The model of an item of a list. Only an item saves its ID (see ItemIds).
    public interface IItemModel : IControlModel
    {
        Guid ID { get; set; }
    }
}
