// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation;

public class ModulatableVector2 : ControlBase
{
    public ModulatableVector2(PartFactory parts)
    {
        X = parts.Modulatable<float>().Labeled(nameof(X));
        Y = parts.Modulatable<float>().Labeled(nameof(Y));
    }

    public ModulatableValue<float> X { get; }
    public ModulatableValue<float> Y { get; }

    public string Label { get; private set; } = string.Empty;

    // Labels the vector with the name, and the parts with Name X, Name Y.
    public ModulatableVector2 Labeled(string name)
    {
        Label = LabelText.OfParts(name, X.ValueSource, Y.ValueSource);
        return this;
    }

    public IEnumerable<ModulatableValue<float>> Bindables => [X, Y];
}
