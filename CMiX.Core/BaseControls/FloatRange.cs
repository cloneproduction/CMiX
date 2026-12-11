// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Transactions;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.BaseControls
{
    public partial class FloatRange : ControlBase
    {
        private readonly TransactionManager _transactions;

        public FloatRange(PartFactory parts, TransactionManager transactions)
        {
            _transactions = transactions;

            Minimum = parts.Value<float>();
            Maximum = parts.Value<float>();
        }

        public GenericValue<float> Minimum { get; set; }
        public GenericValue<float> Maximum { get; set; }

        [RelayCommand]
        private void ResetAll()
        {
            using (_transactions.Begin())
            {
                Minimum.Reset();
                Maximum.Reset();
            }
        }
    }
}
