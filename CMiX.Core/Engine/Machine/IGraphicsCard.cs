// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Engine.Machine;

// The driver of the graphics card. The calls of one card never overlap.
internal interface IGraphicsCard
{
    // Opens the driver when it is not open. Throws when the driver is missing or gives an error.
    GraphicsCardNumbers Read();

    // Closes the driver when it is open. The next read opens it again.
    void Free();
}
