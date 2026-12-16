// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using VL.Lib.Collections;

namespace CMiX.Core.Texturing.Luts
{
    // The table of a .cube file as a strip: Size slices of blue side by side, red along x, green along y.
    // Colors holds r, g, b, 1 for each texel, row by row. Error is empty when the file is good.
    public sealed class CubeLutFile
    {
        private CubeLutFile(int size, Spread<float> colors, string error)
        {
            Size = size;
            Colors = colors;
            Error = error;
        }

        public int Size { get; }
        public Spread<float> Colors { get; }
        public string Error { get; }

        // True when the file could not be read from the disk. A later read can succeed.
        public bool IsUnreadable { get; private init; }

        // No file: no table and no error.
        public static CubeLutFile None { get; } = new(0, Spread<float>.Empty, string.Empty);

        public static CubeLutFile Of(int size, Spread<float> colors) => new(size, colors, string.Empty);

        public static CubeLutFile Refused(string error) => new(0, Spread<float>.Empty, error);

        public static CubeLutFile Unreadable(string error) => new(0, Spread<float>.Empty, error) { IsUnreadable = true };
    }
}
