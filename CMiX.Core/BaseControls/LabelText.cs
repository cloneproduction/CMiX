// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text;
using CMiX.Core.Modulation;

namespace CMiX.Core.BaseControls
{
    // Makes the display name of a value from its property name.
    public static class LabelText
    {
        // Puts a space before each capital that follows a lower case letter or a digit, and before each digit that
        // follows a letter. A text with a space is kept as it is.
        public static string Of(string name)
        {
            if (name.Contains(' '))
                return name;

            var text = new StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (i > 0 && StartsAWord(c, name[i - 1]))
                    text.Append(' ');
                text.Append(c);
            }
            return text.ToString();
        }

        // Labels each part of a vector with the name and its letter, for example Scale X. Gives the label of the vector.
        public static string OfParts<T>(string name, params ModulatableValue<T>[] parts)
        {
            var text = Of(name);
            for (var i = 0; i < parts.Length; i++)
                parts[i].Label = text + " " + "XYZW"[i];
            return text;
        }

        private static bool StartsAWord(char c, char previous)
        {
            if (char.IsUpper(c))
                return char.IsLower(previous) || char.IsDigit(previous);
            return char.IsDigit(c) && char.IsLetter(previous);
        }
    }
}
