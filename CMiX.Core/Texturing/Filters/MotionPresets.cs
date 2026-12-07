// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Motion. The values are for a 1080 composition.
    public static class MotionPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("BlurDirectional", new MotionModel()),
            Factory("BlurRadialPass", new MotionModel
            {
                Length = Of("Length", 0f), Zoom = Of("Zoom", -0.69f), Spread = Of("Spread", 0.71875f),
            }),
            Factory("BlurFlow", new MotionModel
            {
                Length = Of("Length", 0f), Flow = Of("Flow", 0.5f), Spread = Of("Spread", 0.96875f),
            }),
            Factory("Blur_Radial_3D", new MotionModel
            {
                Length = Of("Length", 0f), Spread = Of("Spread", 0.015625f), Samples = new GenericValueModel<int>(32),
            }),
            Factory("Glow_Radial", new MotionModel
            {
                Length = Of("Length", 0f), Center = ModulatableVector2Model.Of(0.8889f, -0.5f), Zoom = Of("Zoom", 0.35f),
                Spread = Of("Spread", 0f), Samples = new GenericValueModel<int>(32), Blend = BlendOf(BlendMode.Add),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static BlendModel BlendOf(BlendMode mode) => new()
        {
            IsEnabled = new GenericValueModel<bool>(true),
            BlendMode = new GenericValueModel<BlendMode>(mode),
        };

        private static Preset Factory(string name, MotionModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
