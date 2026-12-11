// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Transactions;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree
{
    public sealed class TreeEdit
    {
        private readonly TransactionManager transactions;

        public TreeEdit(TransactionManager transactions) => this.transactions = transactions;

        public void ToggleHide(TreeNode target)
        {
            if (target.HiddenValue is not { } value)
                return;

            value.Value = !value.Value;
        }

        public void ShowAll(IEnumerable<TreeNode> roots)
        {
            var hidden = TreeWalk.AllEntries(roots).Select(node => node.HiddenValue).Where(value => value is { Value: true }).Distinct().ToList();
            if (hidden.Count == 0)
                return;

            using (transactions.Begin())
            {
                foreach (var value in hidden)
                    value!.Value = false;
            }
        }
    }
}
