// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Modulation
{
    public class ModulatableVector2 : IControl
    {
        public ModulatableVector2(ModulatableValue<float> x, ModulatableValue<float> y)
        {
            x.Label = "X";
            y.Label = "Y";
            X = x;
            Y = y;
        }

        public Guid ID { get; set; } = Guid.NewGuid();
        public ModulatableValue<float> X { get; }
        public ModulatableValue<float> Y { get; }

        public string Label { get; private set; } = string.Empty;

        // Labels the vector with the name, and the parts with Name X, Name Y.
        public ModulatableVector2 Labeled(string name)
        {
            var text = LabelText.Of(name);
            Label = text;
            X.Label = text + " X";
            Y.Label = text + " Y";
            return this;
        }

        public IControlModel ToModel() => new ModulatableVector2Model
        {
            ID = ID,
            X = (ModulatableValueModel<float>)X.ToModel(),
            Y = (ModulatableValueModel<float>)Y.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (ModulatableVector2Model)model;
            ID = m.ID;
            X.FromModel(m.X);
            Y.FromModel(m.Y);
        }
    }
}
