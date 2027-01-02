// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Rendering.RenderSteps;

// What one step of the render list does.
public enum RenderStepKind
{
    // Render one scene, then its own filters.
    Scene,
    // Take the picture of one texture source. DrawTextures made it, with its own filters.
    Texture,
    // Blend the items over the target below them.
    Blend,
    // Run a row of filters on one target.
    Filter,
}
