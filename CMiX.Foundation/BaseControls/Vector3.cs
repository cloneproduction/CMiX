// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Factories;
using CMiX.Foundation.Undo;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Foundation.BaseControls;

public partial class Vector3 : ControlBase
{
    private readonly TransactionManager _transactions;

    public Vector3(PartFactory parts, TransactionManager transactions)
    {
        _transactions = transactions;

        X = parts.Value<float>().Labeled(nameof(X));
        Y = parts.Value<float>().Labeled(nameof(Y));
        Z = parts.Value<float>().Labeled(nameof(Z));
    }

    public GenericValue<float> X { get; set; }
    public GenericValue<float> Y { get; set; }
    public GenericValue<float> Z { get; set; }

    public string Label { get; private set; } = string.Empty;

    // Labels the vector with the name, and the parts with Name X, Name Y, Name Z.
    public Vector3 Labeled(string name)
    {
        Label = LabelText.OfParts(name, X, Y, Z);
        return this;
    }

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
