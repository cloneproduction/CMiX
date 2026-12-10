// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Modulation
{
    public class ModulatableVector4 : ControlBase
    {
        public ModulatableVector4(ModulatableValue<float> x, ModulatableValue<float> y, ModulatableValue<float> z, ModulatableValue<float> w)
        {
            x.Label = "X";
            y.Label = "Y";
            z.Label = "Z";
            w.Label = "W";
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        public ModulatableValue<float> X { get; }
        public ModulatableValue<float> Y { get; }
        public ModulatableValue<float> Z { get; }
        public ModulatableValue<float> W { get; }

        public string Label { get; private set; } = string.Empty;

        // Labels the vector with the name, and the parts with Name X, Name Y, Name Z, Name W.
        public ModulatableVector4 Labeled(string name)
        {
            Label = LabelText.OfParts(name, X, Y, Z, W);
            return this;
        }
    }
}
