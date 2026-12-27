// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Text;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Entities;

public partial class TextEntity : ItemModifiable, IModelEntity
{
    public TextEntity(PartFactory parts) : base(parts)
    {
        TransformSRT = parts.Make<TransformSRT>();
        Text = parts.Value<string>();
        FontSize = parts.Value<float>().Labeled(nameof(FontSize));
        Color = parts.Value<string>();
        Style = parts.Value<TextStyle>();
        FontFamily = parts.Value<string>().Labeled(nameof(FontFamily));
        LineHeight = parts.Value<float>();
        Width = parts.Value<float>();
        HorizontalAlignment = parts.Value<TextHorizontalAlignment>();
        Anchor = parts.Value<TextAnchor>();
    }

    public TransformSRT TransformSRT { get; set; }
    public GenericValue<string> Text { get; set; }
    public GenericValue<float> FontSize { get; set; }
    public GenericValue<string> Color { get; set; }
    public GenericValue<TextStyle> Style { get; set; }
    public GenericValue<string> FontFamily { get; set; }
    public GenericValue<float> LineHeight { get; set; }
    public GenericValue<float> Width { get; set; }
    public GenericValue<TextHorizontalAlignment> HorizontalAlignment { get; set; }
    public GenericValue<TextAnchor> Anchor { get; set; }

    [ObservableProperty]
    private bool transformSRTIsExpanded = true;

    [ObservableProperty]
    private bool settingsIsExpanded = true;
}
