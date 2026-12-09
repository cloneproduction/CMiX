// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Compositing;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Transformation.Modifiers;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(LightEntity))]
    [ModifierPanel(typeof(Entity))]
    public class ColorModifier : Modifier, ISpreadableModifier
    {
        public ColorModifier(PrefabService prefabService,
                           ModulatorHost modulators,
                           ControlRepository controlRepository,
                           ModifierModeSelector modifierModeSelector,
                           GenericValue<ColorMode> colorMode,
                           ModulatableValue<float> hue,
                           ModulatableValue<float> saturation,
                           ModulatableValue<float> value,
                           ModulatableValue<float> alpha)
            : base(prefabService, modulators, controlRepository, modifierModeSelector.Bindables)
        {
            ModifierModeSelector = modifierModeSelector;
            ColorMode = colorMode;

            Bindables = new List<ModulatableValue<float>> { hue, saturation, value, alpha };
            Hue.Labeled(nameof(Hue));
            Saturation.Labeled(nameof(Saturation));
            Value.Labeled(nameof(Value));
            Alpha.Labeled(nameof(Alpha));

            // A mode switch updates the captions of the three channels.
            ColorMode.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName != nameof(GenericValue<ColorMode>.Value)) return;

                // TODO: convert Hue/Saturation/Value's current numbers into the new
                // mode's channels here, before the UI re-reads them.

                OnPropertyChanged(nameof(FirstCaption));
                OnPropertyChanged(nameof(SecondCaption));
                OnPropertyChanged(nameof(ThirdCaption));
            };
        }

        public ModulatableValue<float> Hue => Bindables[0];
        public ModulatableValue<float> Saturation => Bindables[1];
        public ModulatableValue<float> Value => Bindables[2];
        public ModulatableValue<float> Alpha => Bindables[3];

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

        public override IControlModel ToModel()
        {
            var model = new ColorModifierModel
            {
                ModifierModeSelector = (ModifierModeSelectorModel)ModifierModeSelector.ToModel(),
                ColorMode = (GenericValueModel<ColorMode>)ColorMode.ToModel(),
                Hue = (ModulatableValueModel<float>)Hue.ToModel(),
                Saturation = (ModulatableValueModel<float>)Saturation.ToModel(),
                Value = (ModulatableValueModel<float>)Value.ToModel(),
                Alpha = (ModulatableValueModel<float>)Alpha.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ColorModifierModel)model;
            LoadBaseModel(m);
            Hue.FromModel(m.Hue);
            Saturation.FromModel(m.Saturation);
            Value.FromModel(m.Value);
            Alpha.FromModel(m.Alpha);
            ModifierModeSelector.FromModel(m.ModifierModeSelector);
            ColorMode.FromModel(m.ColorMode);
        }
    }
}
