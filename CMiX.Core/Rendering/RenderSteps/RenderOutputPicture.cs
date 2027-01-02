// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Rendering.RenderSteps;

// One picture on the venue mesh: the target of a root item, and the output that it shows on.
public sealed record RenderOutputPicture(Guid ItemId, int Target, int Output);
