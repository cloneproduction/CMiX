// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of ColorMatrix: the old ColorMatrix, TransformColor and the 16 modes of the old Invert.
    public static class ColorMatrixPresets
    {
        // The half turn around the grey axis (1, 1, 1), in cycles, in the angle order of TransformSRT.
        private static readonly float HalfTurnPitch = (float)(-Math.Asin(2.0 / 3.0) / (2.0 * Math.PI));
        private static readonly float HalfTurnYawRoll = (float)(Math.Atan2(2.0, -1.0) / (2.0 * Math.PI));

        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("ColorMatrix", new ColorMatrixModel()),
            Preset.Named("TransformColor", new ColorMatrixModel { Clip = NoClip() }),
            Preset.Named("Invert RGB", new ColorMatrixModel { Scale = Vector(-1f, -1f, -1f, 1f), Clip = NoClip() }),
            Preset.Named("Invert Red", new ColorMatrixModel { Scale = Vector(-1f, 1f, 1f, 1f), Clip = NoClip() }),
            Preset.Named("Invert Green", new ColorMatrixModel { Scale = Vector(1f, -1f, 1f, 1f), Clip = NoClip() }),
            Preset.Named("Invert Blue", new ColorMatrixModel { Scale = Vector(1f, 1f, -1f, 1f), Clip = NoClip() }),
            Preset.Named("Invert Red Green", new ColorMatrixModel { Scale = Vector(-1f, -1f, 1f, 1f), Clip = NoClip() }),
            Preset.Named("Invert Red Blue", new ColorMatrixModel { Scale = Vector(-1f, 1f, -1f, 1f), Clip = NoClip() }),
            Preset.Named("Invert Green Blue", new ColorMatrixModel { Scale = Vector(1f, -1f, -1f, 1f), Clip = NoClip() }),
            Preset.Named("Invert Value", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.HSV), Scale = Vector(1f, 1f, -1f, 1f), Clip = NoClip(),
            }),
            Preset.Named("Invert Lightness", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.HSL), Scale = Vector(1f, 1f, -1f, 1f), Clip = NoClip(),
            }),
            Preset.Named("Invert Saturation", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.HSL), Scale = Vector(1f, -1f, 1f, 1f), Clip = NoClip(),
            }),
            Preset.Named("Invert Hue", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.HSV), Translate = Vector(0.5f, 0f, 0f, 0f), Clip = NoClip(),
            }),
            Preset.Named("Invert Lightness RGB", new ColorMatrixModel
            {
                Rotation = ModulatableVector3Model.Of(HalfTurnPitch, HalfTurnYawRoll, HalfTurnYawRoll),
                Scale = Vector(-1f, -1f, -1f, 1f), Clip = NoClip(),
            }),
            Preset.Named("Invert Cyan", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.CMYK), Scale = Vector(-1f, 1f, 1f, 1f), Clip = NoClip(),
            }),
            Preset.Named("Invert Magenta", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.CMYK), Scale = Vector(1f, -1f, 1f, 1f), Clip = NoClip(),
            }),
            Preset.Named("Invert Yellow", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.CMYK), Scale = Vector(1f, 1f, -1f, 1f), Clip = NoClip(),
            }),
            Preset.Named("Invert Black", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.CMYK), Scale = Vector(1f, 1f, 1f, -1f), Clip = NoClip(),
            }),
        };

        private static ModulatableVector4Model Vector(float x, float y, float z, float w) =>
            ModulatableVector4Model.Of(x, y, z, w);

        private static GenericValueModel<ColorSpace> SpaceOf(ColorSpace value) => new(value);

        private static ModulatableValueModel<float> NoClip() => ModulatableValueModel<float>.Of(0f);
    }
}
