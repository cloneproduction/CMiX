// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of UndistortOpenCV.
    public static class UndistortOpenCVPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Undistort_OpenCV", new UndistortOpenCVModel()),
        };
    }
}
