// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.Studio.Avalonia.Tree.Add
{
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

        public static string ForType(Type type) => Prefix + type.Name;

        public static string ForKindMenu(string kindName) => Prefix + kindName.ToLowerInvariant();
    }
}
