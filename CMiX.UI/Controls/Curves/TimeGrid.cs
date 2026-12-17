// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;

namespace CMiX.UI.Controls.Curves
{
    // The grid of the Time axis of a curve graph. Length counts units: beats or seconds.
    // A band holds the first step of BandSteps that gives MaxBands bands at most. A unit has CellsPerUnit cells, the snap of the points.
    public sealed record TimeGrid(double Length, IReadOnlyList<double> BandSteps, int MaxBands, int CellsPerUnit)
    {
        private const int DefaultMaxBands = 16;
        private const int DefaultCellsPerUnit = 4;
        private static readonly double[] BeatSteps = { 1, 4, 16 };
        private static readonly double[] SecondSteps = { 1, 5, 10 };

        // A band is a beat, a bar of 4 beats, or 4 bars.
        public static TimeGrid Beats(double beats) => new(beats, BeatSteps, DefaultMaxBands, DefaultCellsPerUnit);

        // A band is 1, 5 or 10 seconds.
        public static TimeGrid Seconds(double seconds) => new(seconds, SecondSteps, DefaultMaxBands, DefaultCellsPerUnit);

        public bool HasLength => Length > 0;

        public double UnitsPerBand
        {
            get
            {
                foreach (var step in BandSteps)
                {
                    if (Length / step <= MaxBands)
                        return step;
                }
                return BandSteps[^1];
            }
        }

        // One column for each cell, one column at least.
        public int Columns
        {
            get
            {
                if (!HasLength)
                    return 1;
                return Math.Max(1, (int)Math.Round(Length * Math.Max(1, CellsPerUnit)));
            }
        }
    }
}
