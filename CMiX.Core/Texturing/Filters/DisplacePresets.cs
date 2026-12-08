// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Displace.
    public static class DisplacePresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Displace", new DisplaceModel()),
            Factory("Displace Normal", new DisplaceModel
            {
                Mode = new(DisplaceMode.Normal), Amount = Of("Amount", 0.025f),
            }),
            Factory("Displace Height", new DisplaceModel
            {
                Mode = new(DisplaceMode.Radial), MapRead = new(Read.Luma),
                Neutral = Of("Neutral", 0f), Amount = Of("Amount", 0.5f),
            }),
            Factory("Distort Flow", new DisplaceModel
            {
                Mode = new(DisplaceMode.Height), MapRead = new(Read.Max),
                Angle = Of("Angle", -0.25f), Step = Of("Step", 8f), Amount = Of("Amount", 0.1f),
            }),
            Factory("Displace Warp", new DisplaceModel
            {
                Mode = new(DisplaceMode.Direction), MapRead = new(Read.Red),
                Neutral = Of("Neutral", 0.5f), Angle = Of("Angle", -0.125f), Amount = Of("Amount", 0.089f),
            }),
            Factory("Displace Hue", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Hue) }),
            Factory("Displace Saturation", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Saturation) }),
            Factory("Displace Value", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Value) }),
            Factory("Displace Lightness", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Lightness) }),
            Factory("Displace Cyan", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Cyan) }),
            Factory("Displace Magenta", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Magenta) }),
            Factory("Displace Yellow", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Yellow) }),
            Factory("Displace Black", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Black) }),
        };

        private static Preset Factory(string name, DisplaceModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static BlendModel BlendOf(BlendMode mode) => new()
        {
            IsEnabled = new GenericValueModel<bool>(true),
            BlendMode = new GenericValueModel<BlendMode>(mode),
        };
    }
}
