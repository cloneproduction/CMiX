// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering
{
    public class OutputMapping : ObservableObject, IControl
    {
        public OutputMapping(GenericValue<string> name,
                             Integer2 resolution,
                             GenericValue<TexcoordSemantic> texcoordSemantic)
        {
            Name = name;
            Resolution = resolution;
            TexcoordSemantic = texcoordSemantic;
        }

        public Guid ID { get; set; } = Guid.NewGuid();
        public GenericValue<string> Name { get; set; }
        public Integer2 Resolution { get; set; }

        // The UV channel of this slot. It is the index of the slot, so the user cannot edit it.
        public GenericValue<TexcoordSemantic> TexcoordSemantic { get; set; }

        public IControlModel ToModel() => new OutputMappingModel
        {
            ID = ID,
            Name = (GenericValueModel<string>)Name.ToModel(),
            Resolution = (Integer2Model)Resolution.ToModel(),
            TexcoordSemantic = (GenericValueModel<TexcoordSemantic>)TexcoordSemantic.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (OutputMappingModel)model;
            ID = m.ID;
            Name.FromModel(m.Name);
            Resolution.FromModel(m.Resolution);
            TexcoordSemantic.FromModel(m.TexcoordSemantic);
        }

        public override string ToString() => Name.Value;
    }
}
