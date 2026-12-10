// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Text;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Transformation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Compositing
{
    public partial class TextEntity : ControlBase, IModelEntity, IModifiable, IHasCompositionID, IDisposable
    {
        public TextEntity(PrefabService prefabService,
                          PrefabManager prefabManager,
                          TransformSRT transformSRT,
                          GenericValue<string> text,
                          GenericValue<float> size,
                          GenericValue<string> color,
                          GenericValue<TextStyle> style,
                          GenericValue<string> fontFamily,
                          GenericValue<float> lineHeight,
                          GenericValue<float> width,
                          GenericValue<TextHorizontalAlignment> horizontalAlignment,
                          GenericValue<TextAnchor> anchor)
        {
            PrefabService = prefabService;
            ModifierManager = prefabManager;
            TransformSRT = transformSRT;
            Text = text;
            Size = size;
            Color = color;
            Style = style;
            FontFamily = fontFamily;
            LineHeight = lineHeight;
            Width = width;
            HorizontalAlignment = horizontalAlignment;
            Anchor = anchor;
        }

        public PrefabService PrefabService { get; set; }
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

        private Guid _compositionID;
        public Guid CompositionID
        {
            get => _compositionID;
            set
            {
                _compositionID = value;
                ModifierManager.CompositionID = value;
            }
        }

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
