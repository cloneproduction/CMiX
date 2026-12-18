// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Rendering.Lights;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(LightEntity))]
    [ModifierPanel(typeof(Entity))]
    public class ColorModifier : Modifier, ISpreadableModifier
    {
        public ColorModifier(PartFactory parts) : base(parts)
        {
            ModifierModeSelector = parts.Make<ModifierModeSelector>();
            Modulators.Add(ModifierModeSelector.Bindables);
            ColorMode = parts.Value<ColorMode>();

            Hue = parts.Modulatable<float>().Labeled(nameof(Hue));
            Saturation = parts.Modulatable<float>().Labeled(nameof(Saturation));
            Value = parts.Modulatable<float>().Labeled(nameof(Value));
            Alpha = parts.Modulatable<float>().Labeled(nameof(Alpha));
            Bindables = new List<ModulatableValue<float>> { Hue, Saturation, Value, Alpha };

            // A mode switch updates the captions of the three channels.
            ColorMode.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName != nameof(GenericValue<ColorMode>.Value))
                    return;

                // TODO: convert Hue/Saturation/Value's current numbers into the new
                // mode's channels here, before the UI re-reads them.

                OnPropertyChanged(nameof(FirstCaption));
                OnPropertyChanged(nameof(SecondCaption));
                OnPropertyChanged(nameof(ThirdCaption));
            };
        }

        public ModulatableValue<float> Hue { get; }
        public ModulatableValue<float> Saturation { get; }
        public ModulatableValue<float> Value { get; }
        public ModulatableValue<float> Alpha { get; }

        public ModifierModeSelector ModifierModeSelector { get; set; }
        public GenericValue<ColorMode> ColorMode { get; set; }

        public string FirstCaption => ColorMode.Value switch
        {
            Colors.ColorMode.RGB => "Red",
            Colors.ColorMode.HSL => "Hue",
            Colors.ColorMode.HSV => "Hue",
            _ => "Hue",
        };

        public string SecondCaption => ColorMode.Value switch
        {
            Colors.ColorMode.RGB => "Green",
            Colors.ColorMode.HSL => "Saturation",
            Colors.ColorMode.HSV => "Saturation",
            _ => "Saturation",
        };

        public string ThirdCaption => ColorMode.Value switch
        {
            Colors.ColorMode.RGB => "Blue",
            Colors.ColorMode.HSL => "Lightness",
            Colors.ColorMode.HSV => "Value",
            _ => "Value",
        };
    }
}
