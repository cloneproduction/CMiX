// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Sources
{
    public class TypeWriter : TextureSourceBase, ITextureSource
    {
        public TypeWriter(PrefabManager textureModifierManager,
                          ModulatorHost modulators,
                          PrefabService prefabService,
                          GenericValue<string> stringControl,
                          GenericValue<string> fontFamily,
                          GenericValue<float> fontSize,
                          GenericValue<TextStyle> fontStyle,
                          GenericValue<string> fontColor,
                          GenericValue<string> backgroundColor,
                          Integer2 resolution,
                          GenericValue<bool> useCompositionResolution,
                          Vector2 position)
            : base(prefabService, textureModifierManager, modulators, useCompositionResolution)
        {
            StringControl = stringControl;
            FontFamily = fontFamily;
            FontSize = fontSize;
            Style = fontStyle;
            FontColor = fontColor;
            BackgroundColor = backgroundColor;
            Resolution = resolution;
            Position = position;
        }

        public GenericValue<string> StringControl { get; set; }
        public GenericValue<TextStyle> Style { get; set; }
        public GenericValue<string> FontFamily { get; set; }
        public GenericValue<float> FontSize { get; set; }
        public GenericValue<string> FontColor { get; set; }
        public GenericValue<string> BackgroundColor { get; set; }
        public Integer2 Resolution { get; set; }
        public Vector2 Position { get; set; }
    }
}
