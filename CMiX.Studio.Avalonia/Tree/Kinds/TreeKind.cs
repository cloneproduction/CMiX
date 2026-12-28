// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.Studio.Avalonia.Tree.Kinds;

public sealed record TreeKind(Type Type, TreeCategory Category, string IconKey, string AddId, string Label)
{
    // One row of the kind inside a sentence: "a camera".
    public required string LabelInText { get; init; }
}
