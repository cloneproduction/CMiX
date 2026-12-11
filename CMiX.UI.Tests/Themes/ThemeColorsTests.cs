// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.UI.ColorMath;
using CMiX.UI.Themes;
using Xunit;

namespace CMiX.UI.Tests.Themes
{
    public class ThemeColorsTests
    {
        [AvaloniaFact]
        public void Apply_OneRole_WritesTheColorTheBrushAndTheHoverKeys()
        {
            var resources = new ResourceDictionary();
            var roles = new[] { KeyValuePair.Create("SurfaceRaised", "#FF112233"), KeyValuePair.Create("OutlineTooltip", "bad") };

            var skipped = ThemeColors.Apply(resources, roles);

            var color = Color.Parse("#FF112233");
            Assert.Equal(color, resources["SurfaceRaised"]);
            Assert.Equal(color, Assert.IsType<SolidColorBrush>(resources["SurfaceRaisedBrush"]).Color);
            Assert.Equal(HoverRules.Fill(color), Assert.IsType<SolidColorBrush>(resources["SurfaceRaisedHoverBrush"]).Color);
            Assert.Equal(HoverRules.Pressed(color), resources["SurfaceRaisedPressed"]);
            Assert.Equal(new[] { "OutlineTooltip" }, skipped);
            Assert.False(resources.ContainsKey("OutlineTooltip"));
        }
    }
}
