// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Modulation
{
    public class ModulatableInteger3
    {
        public ModulatableInteger3(ModulatableValue<int> x, ModulatableValue<int> y, ModulatableValue<int> z)
        {
            x.Label = "X";
            y.Label = "Y";
            z.Label = "Z";
            X = x;
            Y = y;
            Z = z;
        }

        public ModulatableValue<int> X { get; }
        public ModulatableValue<int> Y { get; }
        public ModulatableValue<int> Z { get; }

        public string Label { get; private set; } = string.Empty;

        // Labels the vector with the name, and the parts with Name X, Name Y.
        public ModulatableInteger3 Labeled(string name)
        {
            var text = LabelText.Of(name);
            Label = text;
            X.Label = text + " X";
            Y.Label = text + " Y";
            Z.Label = text + " Z";
            return this;
        }

        public IEnumerable<IModulatorBindable> Bindables => new IModulatorBindable[] { X, Y, Z };
    }
}
