// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.UI.Areas.Tree
{
    public abstract class AreaNode : ObservableObject
    {
        // Raised at a change of the node or of a node below it.
        internal event EventHandler? Changed;

        // The split that holds the node, or null for the root.
        public AreaSplit? Parent { get; internal set; }

        // The node and the nodes below it, in reading order.
        internal virtual IEnumerable<AreaNode> Nodes() => new[] { this };

        public abstract T Match<T>(Func<AreaSplit, T> split, Func<AreaLeaf, T> leaf);

        public abstract void Match(Action<AreaSplit> split, Action<AreaLeaf> leaf);

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            Changed?.Invoke(this, EventArgs.Empty);
            Parent?.RaiseChanged();
        }
    }
}
