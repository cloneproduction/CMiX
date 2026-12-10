// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Assets.Mesh
{
    public class Text3DSettings : ControlBase
    {
        public Text3DSettings(GenericValue<string> text,
                              GenericValue<int> fontSize,
                              GenericValue<float> extrudeAmount,
                              GenericValue<string> fontFamily, 
                              GenericValue<Text3DHorizontalAlignment> horizontalAlignment, 
                              GenericValue<ParagraphAlignment> paragraphAlignment)
        {
            Text = text;
            FontSize = fontSize;
            ExtrudeAmount = extrudeAmount;
            FontFamily = fontFamily;
            HorizontalAlignment = horizontalAlignment;
            ParagraphAlignment = paragraphAlignment;
        }

        public GenericValue<string> Text { get; set; }
        public GenericValue<int> FontSize { get; set; }
        public GenericValue<float> ExtrudeAmount { get; set; }
        public GenericValue<string> FontFamily { get; set; }
        public GenericValue<Text3DHorizontalAlignment> HorizontalAlignment { get; set; }
        public GenericValue<ParagraphAlignment> ParagraphAlignment { get; set; }
    }
}
