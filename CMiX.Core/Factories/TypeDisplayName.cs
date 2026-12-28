// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using System.Reflection;
using System.Text.RegularExpressions;
using CMiX.Core.Modulation.Modifiers;

namespace CMiX.Core.Factories;

public static class TypeDisplayName
{
    // The ModifierLabel of a type, or null when it has none.
    public static string LabelOf(Type type) => type.GetCustomAttribute<ModifierLabelAttribute>()?.Label;

    // The DisplayName of a type, else its name with spaces: BubbleNoise gives Bubble Noise.
    public static string Of(Type type) =>
        type.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName ?? PascalCaseToDisplay(type.Name);

    // The name of a new item of a type, with no number: Blur, Translate Modifier, Visibility Modifier.
    public static string DefaultNameOf(Type type)
    {
        if (LabelOf(type) is { } label)
            return label + " Modifier";

        return Of(type);
    }

    // The Description of an enum value, else its name with spaces: ColorBurn gives Color Burn.
    public static string OfValue(Enum value)
    {
        var name = value.ToString();
        var description = value.GetType().GetField(name)?.GetCustomAttribute<DescriptionAttribute>();
        if (description is not null)
            return description.Description;

        return PascalCaseToDisplay(name);
    }

    public static string PascalCaseToDisplay(string name) =>
        Regex.Replace(
            Regex.Replace(name, @"(\P{Ll})(\P{Ll}\p{Ll})", "$1 $2"),
            @"(\p{Ll})(\P{Ll})", "$1 $2");
}
