// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Rendering.RenderSteps;

// What a render context renders.
internal enum RenderContextKind
{
    // A composable that an entity wears.
    Worn,
    // The item that the Preview shows.
    Preview,
    // One output of the wall, whole.
    Final,
}
