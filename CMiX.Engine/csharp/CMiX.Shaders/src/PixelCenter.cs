// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Shaders;

// Where the center of a texel is in the calibration of Undistort OpenCV. The order matches the switch of CMiXUndistortOpenCV_TextureFX.sdsl.
public enum PixelCenter
{
    Integer,
    Half
}
