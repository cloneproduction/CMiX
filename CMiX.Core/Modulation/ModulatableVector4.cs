// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation;

public class ModulatableVector4 : ControlBase
{
    public ModulatableVector4(PartFactory parts)
    {
        X = parts.Modulatable<float>().Labeled(nameof(X));
        Y = parts.Modulatable<float>().Labeled(nameof(Y));
        Z = parts.Modulatable<float>().Labeled(nameof(Z));
        W = parts.Modulatable<float>().Labeled(nameof(W));
    }

    public ModulatableValue<float> X { get; }
    public ModulatableValue<float> Y { get; }
    public ModulatableValue<float> Z { get; }
    public ModulatableValue<float> W { get; }

    public string Label { get; private set; } = string.Empty;

    // Labels the vector with the name, and the parts with Name X, Name Y, Name Z, Name W.
    public ModulatableVector4 Labeled(string name)
    {
        Label = LabelText.OfParts(name, X.ValueSource, Y.ValueSource, Z.ValueSource, W.ValueSource);
        return this;
    }

    public IEnumerable<ModulatableValue<float>> Bindables => [X, Y, Z, W];
}
