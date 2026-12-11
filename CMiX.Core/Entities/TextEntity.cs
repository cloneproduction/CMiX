// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Text;
using CMiX.Core.Transformation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Entities
{
    public partial class TextEntity : Item, IModelEntity, IModifiable, IDisposable
    {
        public TextEntity(PartFactory parts)
        {
            ModifierManager = parts.Make<PrefabManager>();
            TransformSRT = parts.Make<TransformSRT>();
            Text = parts.Value<string>();
            Size = parts.Value<float>();
            Color = parts.Value<string>();
            Style = parts.Value<TextStyle>();
            FontFamily = parts.Value<string>();
            LineHeight = parts.Value<float>();
            Width = parts.Value<float>();
            HorizontalAlignment = parts.Value<TextHorizontalAlignment>();
            Anchor = parts.Value<TextAnchor>();
        }

        public PrefabManager ModifierManager { get; set; }
        public TransformSRT TransformSRT { get; set; }
        public GenericValue<string> Text { get; set; }
        public GenericValue<float> Size { get; set; }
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
        private bool modifierManagerIsExpanded = true;

        [ObservableProperty]
        private bool settingsIsExpanded = true;

        public void Dispose()
        {
            ModifierManager.Dispose();
        }
    }
}
