// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Assets.Mesh;

public record Text3DSettingsModel : IControlModel
{
    public GenericValueModel<string> Text { get; set; } = new("CMiX");
    public GenericValueModel<float> FontSize { get; set; } = new(10.0f);
    public GenericValueModel<float> ExtrudeAmount { get; set; } = new(4.0f);
    public GenericValueModel<string> FontFamily { get; set; } = new("Arial");
    public GenericValueModel<Text3DHorizontalAlignment> HorizontalAlignment { get; set; } = new(Text3DHorizontalAlignment.Center);
    public GenericValueModel<ParagraphAlignment> ParagraphAlignment { get; set; } = new(Mesh.ParagraphAlignment.Center);
}
