// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia;
using CMiX.Core.Assets;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.FileDrop;

namespace CMiX.Studio.Avalonia.FileDrop
{
    // Files and folders dropped on the control become items of the prefab manager.
    // PathDropRules holds the rules. A drop of several paths is one undo step and one message.
    public abstract class PrefabFileDropBehavior : FileDropBehavior
    {
        static PrefabFileDropBehavior()
        {
            ModeProperty.OverrideDefaultValue<PrefabFileDropBehavior>(FileDropMode.FilesAndFolders);
        }

        public static readonly StyledProperty<PrefabManager> PrefabManagerProperty =
            AvaloniaProperty.Register<PrefabFileDropBehavior, PrefabManager>(nameof(PrefabManager));

        public PrefabManager PrefabManager
        {
            get => GetValue(PrefabManagerProperty);
            set => SetValue(PrefabManagerProperty, value);
        }

        public static readonly StyledProperty<PathDropRules?> PathDropRulesProperty =
            AvaloniaProperty.Register<PrefabFileDropBehavior, PathDropRules?>(nameof(PathDropRules));

        // The rules. When this is not set, the behavior uses the rules of the window (see WindowContext).
        public PathDropRules? PathDropRules
        {
            get => GetValue(PathDropRulesProperty);
            set => SetValue(PathDropRulesProperty, value);
        }

        protected PathDropRules? Rules => PathDropRules ?? WindowContext.Of(AssociatedObject)?.PathDropRules;

        // True when Add makes an item from this path. DragOver uses it, once per path and drag.
        protected abstract override bool Accepts(string path);

        // Adds the item of one path. Rules and PrefabManager are not null here.
        protected abstract void Add(string path);

        protected override void OnPathsDropped(IReadOnlyList<string> paths)
        {
            base.OnPathsDropped(paths);

            if (PrefabManager == null || Rules == null)
                return;

            using (PrefabManager.Transactions.Begin())
            {
                foreach (var path in paths)
                    Add(path);
            }
        }
    }
}
