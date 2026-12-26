// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Foundation;

namespace CMiX.Studio.Avalonia.Tree.Add;

public static class TreeAddIds
{
    private const string Prefix = "entry.add-";

    public const string Composition = "entry.add-composition";
    public const string Layer = "entry.add-layer";
    public const string Entity = "entry.add-entity";
    public const string FullscreenQuad = "entry.add-fullscreen-quad";
    public const string TextEntity = "entry.add-text-entity";
    public const string Camera = "entry.add-camera";
    public const string Light = "entry.add-light";
    public const string ExistingEntity = "entry.add-existing-entity";
    public const string ExistingCamera = "entry.add-existing-camera";
    public const string ExistingLight = "entry.add-existing-light";

    public static string ForType(Type type) => Prefix + type.Name;

    // One item of the project that an Existing entry puts into a scene.
    public static string ForExistingItem(IControl item) => Prefix + "existing-" + item.ID;

    public static string ForKindMenu(string kindName) => Prefix + kindName.ToLowerInvariant();
}
