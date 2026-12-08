// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Shaders;

// The value of Voronoi. The order matches the switch of CMiXVoronoi_TextureFX.sdsl.
public enum VoronoiOutput
{
    Distance,
    Border,
    CellId,
    Inside
}
