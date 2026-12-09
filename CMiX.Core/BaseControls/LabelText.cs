// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text;

namespace CMiX.Core.BaseControls
{
    // Makes the display name of a value from its property name.
    public static class LabelText
    {
        // Puts a space before each capital that follows a lower case letter or a digit. A text with a space is kept as it is.
        public static string Of(string name)
        {
            if (name.Contains(' '))
                return name;

            var text = new StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (i > 0 && char.IsUpper(c) && IsLowerCaseOrDigit(name[i - 1]))
                    text.Append(' ');
                text.Append(c);
            }
            return text.ToString();
        }

        private static bool IsLowerCaseOrDigit(char previous) => char.IsLower(previous) || char.IsDigit(previous);
    }
}
