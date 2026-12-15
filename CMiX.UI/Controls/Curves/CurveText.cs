// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CMiX.UI.Controls.Curves
{
    // The points of a curve as text, for Copy and Paste: one x,y,shape,bend per point, semicolon separated.
    // The shape is S (Smooth), C (Corner) or H (Hold).
    internal static class CurveText
    {
        private const char PointSeparator = ';';
        private const char FieldSeparator = ',';
        private const string Smooth = "S";
        private const string Corner = "C";
        private const string Hold = "H";

        public static string Format(CurveEdit curve) =>
            string.Join(PointSeparator, curve.Points.Select(FormatPoint));

        // The first X is 0, the last X is 1, and each X is MinimumGap after the X before it. Y is from 0 to 1, Bend from -1 to 1.
        // An unknown shape letter gives Smooth.
        public static bool TryParse(string? text, out IReadOnlyList<CurvePoint> points)
        {
            var parsed = new List<CurvePoint>();
            points = parsed;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            foreach (var part in text.Split(PointSeparator))
            {
                if (!TryParsePoint(part, out var point))
                    return false;
                parsed.Add(point);
            }

            if (parsed.Count < CurveEdit.MinimumCount)
                return false;

            if (parsed[0].X != 0f || parsed[^1].X != 1f)
                return false;

            for (var i = 1; i < parsed.Count; i++)
            {
                if (parsed[i].X - parsed[i - 1].X < CurveEdit.MinimumGap)
                    return false;
            }

            return true;
        }

        private static string FormatPoint(CurvePoint point) =>
            string.Join(FieldSeparator,
                point.X.ToString("R", CultureInfo.InvariantCulture),
                point.Y.ToString("R", CultureInfo.InvariantCulture),
                Letter(point.Shape),
                point.Bend.ToString("R", CultureInfo.InvariantCulture));

        private static string Letter(CurvePointShape shape)
        {
            if (shape == CurvePointShape.Corner)
                return Corner;
            if (shape == CurvePointShape.Hold)
                return Hold;
            return Smooth;
        }

        private static CurvePointShape ShapeOf(string letter)
        {
            if (letter == Corner)
                return CurvePointShape.Corner;
            if (letter == Hold)
                return CurvePointShape.Hold;
            return CurvePointShape.Smooth;
        }

        private static bool TryParsePoint(string part, out CurvePoint point)
        {
            point = new CurvePoint(0f, 0f, CurvePointShape.Smooth, 0f);
            var fields = part.Trim().Split(FieldSeparator);
            if (fields.Length != 4)
                return false;

            if (!TryParseNumber(fields[0], 0f, 1f, out var x))
                return false;
            if (!TryParseNumber(fields[1], 0f, 1f, out var y))
                return false;
            if (!TryParseNumber(fields[3], -1f, 1f, out var bend))
                return false;

            point = new CurvePoint(x, y, ShapeOf(fields[2].Trim().ToUpperInvariant()), bend);
            return true;
        }

        private static bool TryParseNumber(string field, float minimum, float maximum, out float value)
        {
            if (!float.TryParse(field.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return false;

            return value >= minimum && value <= maximum;
        }
    }
}
