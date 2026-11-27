// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.UI.Themes;
using Xunit;

namespace CMiX.UI.Tests
{
    public class ThemeBrushesTests
    {
        private static readonly string[] Roles =
        {
            "SurfaceRaised", "SurfaceInput", "Accent", "SliderFill", "OutlineWidget", "OutlineInput", "Text", "ModulatorInternal", "ModulatorExternal",
        };

        private static string HoverKeyOf(string role)
        {
            if (role.StartsWith("Modulator"))
                return role + "Highlight";
            return role + "Hover";
        }

        private static double Lightness(Color color) => color.ToHsl().L;

        [AvaloniaFact]
        public void Derive_TheHoverOfEveryRole_IsLighterThanItsRest()
        {
            var resources = new ResourceDictionary();
            foreach (var role in Roles)
                resources[role] = Color.Parse("#FF4C4C4F");

            ThemeBrushes.Derive(resources);

            foreach (var role in Roles)
            {
                var hover = Assert.IsType<Color>(resources[HoverKeyOf(role)]);
                Assert.True(Lightness(hover) > Lightness((Color)resources[role]!), $"{role} has no lighter hover.");
                Assert.Equal(hover, Assert.IsType<SolidColorBrush>(resources[HoverKeyOf(role) + "Brush"]).Color);
            }
        }

        [AvaloniaFact]
        public void Derive_APressedRole_IsDarkerThanItsRest()
        {
            var resources = new ResourceDictionary { ["SurfaceRaised"] = Color.Parse("#FF4C4C4F") };

            ThemeBrushes.Derive(resources);

            var pressed = Assert.IsType<Color>(resources["SurfaceRaisedPressed"]);
            Assert.True(Lightness(pressed) < Lightness((Color)resources["SurfaceRaised"]!));
            Assert.Equal(pressed, Assert.IsType<SolidColorBrush>(resources["SurfaceRaisedPressedBrush"]).Color);
        }

        [AvaloniaFact]
        public void Derive_AMissingRole_WritesNothing()
        {
            var resources = new ResourceDictionary();

            ThemeBrushes.Derive(resources);

            Assert.Empty(resources);
        }
    }
}
