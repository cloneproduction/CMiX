// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tree.Kinds;

// The kind of an item. Each kind has one color, at every depth.
public enum TreeCategory
{
    Composition,
    Layer,
    Entity,
    Camera,
    Light,
    Texture,
    Filter,
    Modifier,
    Modulator
}
