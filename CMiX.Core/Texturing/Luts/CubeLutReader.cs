// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using VL.Lib.Collections;

namespace CMiX.Core.Texturing.Luts
{
    // Reads a 3D table from a .cube file (Adobe Cube LUT Specification 1.0). The values stay as the file gives them.
    public static class CubeLutReader
    {
        public const int MinSize = 2;

        // The width of the strip is Size * Size, and 128 * 128 is the largest width of a texture.
        public const int MaxSize = 128;

        public static CubeLutFile Read(string path)
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                return CubeLutFile.Refused($"the file cannot be read: {e.Message}");
            }

            return Parse(lines);
        }

        private static CubeLutFile Parse(string[] lines)
        {
            var size = 0;
            var values = new List<float>();

            for (var number = 1; number <= lines.Length; number++)
            {
                var tokens = TokensOf(lines[number - 1]);
                if (tokens.Length == 0)
                    continue;

                if (char.IsLetter(tokens[0][0]))
                {
                    var error = ReadKeyword(tokens, number, ref size);
                    if (error.Length > 0)
                        return CubeLutFile.Refused(error);
                    continue;
                }

                if (tokens.Length != 3)
                    return CubeLutFile.Refused($"line {number} has {tokens.Length} values, a line of the table has 3");

                foreach (var token in tokens)
                {
                    if (!TryNumber(token, out var value))
                        return CubeLutFile.Refused($"line {number}: \"{token}\" is not a number");
                    values.Add(value);
                }
            }

            if (size == 0)
                return CubeLutFile.Refused("the file gives no LUT_3D_SIZE");

            var count = values.Count / 3;
            var expected = size * size * size;
            if (count != expected)
                return CubeLutFile.Refused($"the table has {count} lines, LUT_3D_SIZE {size} needs {expected}");

            return CubeLutFile.Of(size, StripOf(values, size));
        }

        // Gives the error of the keyword line, or an empty text.
        private static string ReadKeyword(string[] tokens, int number, ref int size)
        {
            switch (tokens[0])
            {
                case "LUT_3D_SIZE":
                    if (tokens.Length != 2 || !int.TryParse(tokens[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
                        return $"line {number}: LUT_3D_SIZE needs one whole number";
                    if (value < MinSize || value > MaxSize)
                        return $"LUT_3D_SIZE is {value}, the size must be {MinSize} to {MaxSize}";
                    size = value;
                    return string.Empty;
                case "LUT_1D_SIZE":
                    return "the file holds a 1D table, only a 3D table is supported";
                case "DOMAIN_MIN":
                    return RangeError(tokens, number, 0f);
                case "DOMAIN_MAX":
                    return RangeError(tokens, number, 1f);
                case "LUT_3D_INPUT_RANGE":
                    if (tokens.Length == 3 && IsNumber(tokens[1], 0f) && IsNumber(tokens[2], 1f))
                        return string.Empty;
                    return $"line {number}: only a LUT_3D_INPUT_RANGE of 0 1 is supported";
                default:
                    return string.Empty;
            }
        }

        private static string RangeError(string[] tokens, int number, float expected)
        {
            if (tokens.Length == 4 && IsNumber(tokens[1], expected) && IsNumber(tokens[2], expected) && IsNumber(tokens[3], expected))
                return string.Empty;
            return $"line {number}: only a domain of 0 to 1 is supported";
        }

        private static bool IsNumber(string token, float expected) => TryNumber(token, out var value) && value == expected;

        private static bool TryNumber(string token, out float value)
        {
            if (!float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return false;
            return float.IsFinite(value);
        }

        // The tokens of the line, with no comment.
        private static string[] TokensOf(string line)
        {
            var text = line;
            var comment = text.IndexOf('#');
            if (comment >= 0)
                text = text.Substring(0, comment);

            return text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        }

        // Line i of the table has red i % n, green (i / n) % n and blue i / (n * n). It goes to x = red + blue * n, y = green.
        private static Spread<float> StripOf(List<float> values, int size)
        {
            var width = size * size;
            var colors = new float[width * size * 4];

            for (var line = 0; line < values.Count / 3; line++)
            {
                var red = line % size;
                var green = line / size % size;
                var blue = line / width;
                var x = red + blue * size;
                var y = green;
                var index = (y * width + x) * 4;

                colors[index] = values[line * 3];
                colors[index + 1] = values[line * 3 + 1];
                colors[index + 2] = values[line * 3 + 2];
                colors[index + 3] = 1f;
            }

            return Spread.Create(colors);
        }
    }
}
