// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Media;
using CMiX.UI.Mathematics;

namespace CMiX.UI.Themes
{
    // Writes the hover and pressed Color and SolidColorBrush of every role from HoverRules. A missing role is skipped.
    public static class ThemeBrushes
    {
        private static readonly string[] FillRoles = { "SurfaceRaised", "SurfaceInput", "Accent", "SliderFill" };
        private static readonly string[] OutlineRoles = { "OutlineWidget", "OutlineInput" };
        private static readonly string[] HighlightRoles = { "ModulatorInternal", "ModulatorExternal" };

        // The keys that Derive writes, the Color and the Brush of each: for a test that scans the AXAML for definitions.
        public static IEnumerable<string> Keys()
        {
            var colors = FillRoles.SelectMany(role => new[] { role + "Hover", role + "Pressed" })
                .Concat(OutlineRoles.Select(role => role + "Hover"))
                .Append("TextHover")
                .Concat(HighlightRoles.Select(role => role + "Highlight"));
            return colors.SelectMany(key => new[] { key, key + "Brush" });
        }

        public static void Derive(IResourceDictionary resources)
        {
            foreach (var role in FillRoles)
            {
                Write(resources, role, role + "Hover", HoverRules.Fill);
                Write(resources, role, role + "Pressed", HoverRules.Pressed);
            }

            foreach (var role in OutlineRoles)
                Write(resources, role, role + "Hover", HoverRules.Outline);

            Write(resources, "Text", "TextHover", HoverRules.Text);

            foreach (var role in HighlightRoles)
                Write(resources, role, role + "Highlight", HoverRules.Fill);
        }

        private static void Write(IResourceDictionary resources, string role, string key, Func<Color, Color> rule)
        {
            if (!resources.TryGetResource(role, null, out var value) || value is not Color rest)
                return;

            var color = rule(rest);
            resources[key] = color;
            resources[key + "Brush"] = new SolidColorBrush(color);
        }
    }
}
