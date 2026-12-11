// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Transactions;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.BaseControls
{
    public partial class Vector3 : ControlBase
    {
        private readonly TransactionManager _transactions;

        public Vector3(PartFactory parts, TransactionManager transactions)
        {
            _transactions = transactions;

            X = parts.Value<float>();
            Y = parts.Value<float>();
            Z = parts.Value<float>();
        }

        public GenericValue<float> X { get; set; }
        public GenericValue<float> Y { get; set; }
        public GenericValue<float> Z { get; set; }

        [RelayCommand]
        private void ResetAll()
        {
            using (_transactions.Begin())
            {
                X.Reset();
                Y.Reset();
                Z.Reset();
            }
        }
    }
}
