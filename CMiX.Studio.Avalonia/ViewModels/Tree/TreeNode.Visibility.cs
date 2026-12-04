// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using System.Linq;
using CMiX.Core;
using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.ViewModels.Tree
{
    // Hidden and solo: the eye of the row, a solo of a sibling, and the hidden rows under it.
    public sealed partial class TreeNode
    {
        // The engine draws nothing under a hidden row, but the rows under it keep their own state.
        private readonly INotifyPropertyChanged? hiddenSource;

        private static INotifyPropertyChanged? HiddenSourceOf(TreeGroup? group, IControl? item) =>
            group != null ? group.Manager.Hidden : (item as IPrefab)?.PrefabService.Visibility;

        public bool IsHidden => hiddenSource switch
        {
            GenericValue<bool> value => value.Value,
            _ => false
        };

        public GenericValue<bool>? HiddenValue => hiddenSource as GenericValue<bool>;

        // A sibling is soloed and this item is not. The engine draws nothing of it, and its eye does not change.
        private bool isMutedBySolo;

        public bool IsMutedBySolo
        {
            get => isMutedBySolo;
            private set
            {
                if (SetProperty(ref isMutedBySolo, value))
                    RaiseUnderHiddenParentChanged();
            }
        }

        private void OnVisibilityChanged() => IsMutedBySolo = host.Visibility.IsMutedBySolo(Item!.ID);

        // The toggles look greyed but work: the row keeps its own visibility.
        public bool IsUnderHiddenParent => TreeWalk.ParentsOf(this).Any(parent => parent.IsHidden || parent.IsMutedBySolo);

        private void OnHiddenChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != "Value")
                return;

            OnPropertyChanged(nameof(IsHidden));
            RaiseUnderHiddenParentChanged();
            counts.RecountHiddenAbove();
        }

        public int HiddenCount => counts.HiddenCount;

        public bool HasHiddenRows => counts.HasHiddenRows;

        internal void RaiseHiddenCountChanged() => OnPropertyChanged(nameof(HiddenCount));

        internal void RaiseHasHiddenRowsChanged()
        {
            OnPropertyChanged(nameof(HasHiddenRows));
            OnPropertyChanged(nameof(ShowsKindCounts));
            OnPropertyChanged(nameof(ShowsBadges));
        }

        private void RaiseUnderHiddenParentChanged()
        {
            foreach (var child in Children)
            {
                child.OnPropertyChanged(nameof(IsUnderHiddenParent));
                child.RaiseUnderHiddenParentChanged();
            }
        }
    }
}
