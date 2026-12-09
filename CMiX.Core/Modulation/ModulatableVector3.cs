// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Modulation
{
    public class ModulatableVector3 : IControl
    {
        public ModulatableVector3(ModulatableValue<float> x, ModulatableValue<float> y, ModulatableValue<float> z)
        {
            x.Label = "X";
            y.Label = "Y";
            z.Label = "Z";
            X = x;
            Y = y;
            Z = z;
        }

        public Guid ID { get; set; } = Guid.NewGuid();
        public ModulatableValue<float> X { get; }
        public ModulatableValue<float> Y { get; }
        public ModulatableValue<float> Z { get; }

        public string Label { get; private set; } = string.Empty;

        // Labels the vector with the name, and the parts with Name X, Name Y.
        public ModulatableVector3 Labeled(string name)
        {
            var text = LabelText.Of(name);
            Label = text;
            X.Label = text + " X";
            Y.Label = text + " Y";
            Z.Label = text + " Z";
            return this;
        }

        public IControlModel ToModel() => new ModulatableVector3Model
        {
            ID = ID,
            X = (ModulatableValueModel<float>)X.ToModel(),
            Y = (ModulatableValueModel<float>)Y.ToModel(),
            Z = (ModulatableValueModel<float>)Z.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (ModulatableVector3Model)model;
            ID = m.ID;
            X.FromModel(m.X);
            Y.FromModel(m.Y);
            Z.FromModel(m.Z);
        }
    }
}
