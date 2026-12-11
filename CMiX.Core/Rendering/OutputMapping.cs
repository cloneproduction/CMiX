// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Rendering
{
    public class OutputMapping : ControlBase
    {
        public OutputMapping(PartFactory parts)
        {
            Name = parts.Value<string>();
            Resolution = parts.Make<Integer2>();
            TexcoordSemantic = parts.Value<TexcoordSemantic>();
        }

        public GenericValue<string> Name { get; set; }
        public Integer2 Resolution { get; set; }

        // The UV channel of this slot. It is the index of the slot, so the user cannot edit it.
        public GenericValue<TexcoordSemantic> TexcoordSemantic { get; set; }

        public override string ToString() => Name.Value;
    }
}
