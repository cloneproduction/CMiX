// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Studio.Avalonia.Tree.Add;

namespace CMiX.Studio.Avalonia.Tree.Kinds;

// The closed content types of the tree. A modifier, a modulator, a filter and a texture are open sets: they have no line here.
public static class TreeKinds
{
    private static readonly TreeKind entity = new(typeof(Entity), TreeCategory.Entity, TreeIcons.EntityKey, TreeAddIds.Entity, "Entity") { LabelInText = "an entity" };

    public static readonly IReadOnlyList<TreeKind> All =
    [
        new TreeKind(typeof(Composition), TreeCategory.Composable, TreeIcons.CompositionKey, TreeAddIds.Composition, "Composition") { LabelInText = "a group" },
        new TreeKind(typeof(Layer), TreeCategory.Composable, TreeIcons.LayerKey, TreeAddIds.Layer, "Layer") { LabelInText = "a scene" },
        entity,
        new TreeKind(typeof(FullscreenQuad), TreeCategory.Entity, TreeIcons.FullscreenQuadKey, TreeAddIds.FullscreenQuad, "Fullscreen Quad") { LabelInText = "a fullscreen quad" },
        new TreeKind(typeof(TextEntity), TreeCategory.Entity, TreeIcons.TextEntityKey, TreeAddIds.TextEntity, "Text") { LabelInText = "a text" },
        new TreeKind(typeof(Camera), TreeCategory.Camera, TreeIcons.CameraKey, TreeAddIds.Camera, "Camera") { LabelInText = "a camera" },
        new TreeKind(typeof(LightEntity), TreeCategory.Light, TreeIcons.LightKey, TreeAddIds.Light, "Light") { LabelInText = "a light" },
    ];

    private static readonly IReadOnlyDictionary<Type, TreeKind> byType = All.ToDictionary(kind => kind.Type);

    public static TreeKind? Of(Type type) => byType.GetValueOrDefault(type);

    // A content type with no line of its own is added as an entity.
    public static TreeKind OfContent(Type type) => Of(type) ?? entity;
}
