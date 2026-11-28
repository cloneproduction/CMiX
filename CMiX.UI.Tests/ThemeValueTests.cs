// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.UI.Mathematics;
using Xunit;

namespace CMiX.UI.Tests
{
    // The values of the roles: the surfaces are a ladder from the window up to the raised control, and Text reads on every surface.
    public class ThemeValueTests
    {
        private static int Sum(Color color) => color.R + color.G + color.B;

        [AvaloniaFact]
        public void Surfaces_TheLadder_GoesUpFromTheWindowToTheRaisedControl()
        {
            var window = Sum(Tokens.Get<Color>("SurfaceWindow"));
            var side = Sum(Tokens.Get<Color>("SurfaceSide"));
            var panel = Sum(Tokens.Get<Color>("SurfacePanel"));
            var card = Sum(Tokens.Get<Color>("SurfaceCard"));
            var raised = Sum(Tokens.Get<Color>("SurfaceRaised"));

            Assert.True(window < side);
            Assert.True(side <= panel);
            Assert.True(panel < card);
            Assert.True(card < raised);
        }

        [AvaloniaTheory]
        [InlineData("SurfaceWindow")]
        [InlineData("SurfaceSide")]
        [InlineData("SurfacePanel")]
        [InlineData("SurfaceCard")]
        [InlineData("SurfaceRaised")]
        [InlineData("SurfaceInput")]
        [InlineData("SurfacePopup")]
        [InlineData("SurfaceOn")]
        [InlineData("SurfaceOpen")]
        public void Text_OnEverySurface_HasAContrastOfFourAndAHalf(string surface)
        {
            Assert.True(ColorMix.Contrast(Tokens.Get<Color>("Text"), Tokens.Get<Color>(surface)) >= 4.5);
        }

        [AvaloniaFact]
        public void Separator_TheRoleAndItsBrush_AreTheValueOfCMiX()
        {
            var separator = Color.Parse("#FF414141");

            Assert.Equal(separator, Tokens.Get<Color>("Separator"));
            Assert.Equal(separator, Tokens.Color("SeparatorBrush"));
        }

        [AvaloniaTheory]
        [InlineData("SurfaceOn", "#FF555555")]
        [InlineData("SurfaceOpen", "#FF555555")]
        [InlineData("SurfaceSelected", "#1FFFFFFF")]
        public void OnStates_EveryRoleAndItsBrush_HaveTheValueOfCMiX(string role, string value)
        {
            var color = Color.Parse(value);

            Assert.Equal(color, Tokens.Get<Color>(role));
            Assert.Equal(color, Tokens.Color(role + "Brush"));
        }

        [AvaloniaFact]
        public void SurfaceSelected_TheRole_IsTheBandOfASelectedRow()
        {
            Assert.Equal(Tokens.Get<Color>("RowSelected"), Tokens.Get<Color>("SurfaceSelected"));
        }

        [AvaloniaTheory]
        [InlineData("WindowGapThickness", 2, 0, 2, 2)]
        [InlineData("PanelGapThickness", 2, 0, 2, 0)]
        [InlineData("TabGapThickness", 0, 2, 0, 2)]
        public void GapThickness_EveryGap_HasItsValue(string key, double left, double top, double right, double bottom)
        {
            Assert.Equal(new Thickness(left, top, right, bottom), Tokens.Get<Thickness>(key));
        }

        [AvaloniaTheory]
        [InlineData("SeparatorThicknessTop", 0, 1, 0, 0)]
        [InlineData("SeparatorThicknessBottom", 0, 0, 0, 1)]
        public void SeparatorThickness_EverySide_HasItsValue(string key, double left, double top, double right, double bottom)
        {
            Assert.Equal(new Thickness(left, top, right, bottom), Tokens.Get<Thickness>(key));
        }
    }
}
