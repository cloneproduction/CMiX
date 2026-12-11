// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation
{
    public class ModulatableInteger3
    {
        public ModulatableInteger3(PartFactory parts)
        {
            X = parts.Modulatable<int>().Labeled(nameof(X));
            Y = parts.Modulatable<int>().Labeled(nameof(Y));
            Z = parts.Modulatable<int>().Labeled(nameof(Z));
        }

        public ModulatableValue<int> X { get; }
        public ModulatableValue<int> Y { get; }
        public ModulatableValue<int> Z { get; }

        public string Label { get; private set; } = string.Empty;

        // Labels the vector with the name, and the parts with Name X, Name Y, Name Z.
        public ModulatableInteger3 Labeled(string name)
        {
            Label = LabelText.OfParts(name, X, Y, Z);
            return this;
        }

        public IEnumerable<IModulatorBindable> Bindables => new IModulatorBindable[] { X, Y, Z };
    }
}
