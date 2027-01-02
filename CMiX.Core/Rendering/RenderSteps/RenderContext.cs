// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Rendering.RenderSteps;

// One render context that is no output of the wall. Number: -1, -2, ... Composable: the group or the scene that it renders.
// Resolution: the live resolution of its pictures. Output: the output of a final context, 0 for the other kinds.
// Target: the target of its last step.
internal sealed record RenderContext(
    int Number,
    RenderContextKind Kind,
    ComposableBase Composable,
    Integer2 Resolution,
    int Output,
    int Target);
