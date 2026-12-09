// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Modulation
{
    public class ModulatableVector4 : IControl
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

        public Guid ID { get; set; } = Guid.NewGuid();
        public ModulatableValue<float> X { get; }
        public ModulatableValue<float> Y { get; }
        public ModulatableValue<float> Z { get; }
        public ModulatableValue<float> W { get; }

        public string Label { get; private set; } = string.Empty;

        // Labels the vector with the name, and the parts with Name X, Name Y.
        public ModulatableVector4 Labeled(string name)
        {
            var text = LabelText.Of(name);
            Label = text;
            X.Label = text + " X";
            Y.Label = text + " Y";
            Z.Label = text + " Z";
            W.Label = text + " W";
            return this;
        }

        public IControlModel ToModel() => new ModulatableVector4Model
        {
            ID = ID,
            X = (ModulatableValueModel<float>)X.ToModel(),
            Y = (ModulatableValueModel<float>)Y.ToModel(),
            Z = (ModulatableValueModel<float>)Z.ToModel(),
            W = (ModulatableValueModel<float>)W.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (ModulatableVector4Model)model;
            ID = m.ID;
            X.FromModel(m.X);
            Y.FromModel(m.Y);
            Z.FromModel(m.Z);
            W.FromModel(m.W);
        }
    }
}
