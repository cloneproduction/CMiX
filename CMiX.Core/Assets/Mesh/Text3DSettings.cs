// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Assets.Mesh
{
    public class Text3DSettings : ControlBase
    {
        public Text3DSettings(PartFactory parts)
        {
            Text = parts.Value<string>();
            FontSize = parts.Value<int>();
            ExtrudeAmount = parts.Value<float>();
            FontFamily = parts.Value<string>();
            HorizontalAlignment = parts.Value<Text3DHorizontalAlignment>();
            ParagraphAlignment = parts.Value<ParagraphAlignment>();
        }

        public GenericValue<string> Text { get; set; }
        public GenericValue<int> FontSize { get; set; }
        public GenericValue<float> ExtrudeAmount { get; set; }
        public GenericValue<string> FontFamily { get; set; }
        public GenericValue<Text3DHorizontalAlignment> HorizontalAlignment { get; set; }
        public GenericValue<ParagraphAlignment> ParagraphAlignment { get; set; }
    }
}
