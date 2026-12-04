// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Core.Compositing;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    public sealed class CamerasGroup : LayerGroup
    {
        public const string Title = "Cameras";
        private static readonly Type[] addable = { typeof(Camera) };

        public CamerasGroup(Layer layer, PrefabManager manager) : base(layer, manager) { }

        public override string Header => Title;
        public override string IconKey => TreeIcons.CameraKey;
        public override TreeCategory Category => TreeCategory.Camera;
        public override IReadOnlyList<Type> AddableTypes => addable;
    }
}
