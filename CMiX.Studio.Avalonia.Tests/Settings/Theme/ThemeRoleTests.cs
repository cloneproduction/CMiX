// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Settings.Theme
{
    // The roles of the theme: every role is a color and a brush of the same color.
    public class ThemeRoleTests
    {
        private static readonly string[] Roles =
        {
            "SurfaceWindow", "SurfaceSide", "SurfacePanel", "SurfaceCard", "SurfaceToolbar", "SurfaceRaised", "SurfaceInput", "SurfacePopup",
            "SurfaceOn", "SurfaceOpen", "SurfaceSelected",
            "OutlineWidget", "OutlineInput", "OutlinePopup", "OutlineTooltip", "OutlinePanel",
            "Separator",
            "Text", "TextQuiet", "TextMuted", "TextOn",
            "IconMuted",
            "Accent", "AccentMuted",
            "StatusDanger", "StatusWarning", "StatusSuccess",
            "SoloOn",
            "SliderFill"
        };

        [AvaloniaFact]
        public void Roles_EveryRole_HasAColorAndABrush()
        {
            var application = Application.Current!;

            foreach (var role in Roles)
            {
                Assert.True(application.TryGetResource(role, application.ActualThemeVariant, out var color), $"The color {role} is missing.");
                Assert.True(application.TryGetResource(role + "Brush", application.ActualThemeVariant, out var brush), $"The brush {role}Brush is missing.");
                Assert.Equal(Assert.IsType<Color>(color), Assert.IsType<SolidColorBrush>(brush).Color);
            }
        }
    }
}
