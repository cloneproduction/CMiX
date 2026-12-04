// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using CMiX.UI.ColorMath;
using CMiX.UI.Themes;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Settings.Theme
{
    // A role from theme.json goes into Application.Resources. It shadows the theme, and a key the file does not name keeps the theme value.
    public class ThemeSettingsColorsTests
    {
        private static readonly string[] WrittenKeys =
        {
            "SurfaceRaised", "SurfaceRaisedBrush", "SurfaceRaisedHover", "SurfaceRaisedHoverBrush", "SurfaceRaisedPressed", "SurfaceRaisedPressedBrush"
        };

        [AvaloniaFact]
        public void Apply_AFileWithOneRole_ChangesThatBrushOnly()
        {
            var application = Application.Current!;
            var cardBefore = Brush(application, "SurfaceCardBrush").Color;
            var border = new Border();
            border[!Border.BackgroundProperty] = new DynamicResourceExtension("SurfaceRaisedBrush");
            var window = new Window { Content = border };
            window.Show();
            try
            {
                var skipped = ThemeColors.Apply(application.Resources, new[] { KeyValuePair.Create("SurfaceRaised", "#FF112233") });

                var color = Color.Parse("#FF112233");
                Assert.Empty(skipped);
                Assert.Equal(color, Assert.IsType<SolidColorBrush>(border.Background).Color);
                Assert.Equal(HoverRules.Fill(color), Brush(application, "SurfaceRaisedHoverBrush").Color);
                Assert.Equal(cardBefore, Brush(application, "SurfaceCardBrush").Color);
            }
            finally
            {
                window.Close();
                foreach (var key in WrittenKeys)
                    application.Resources.Remove(key);
            }
        }

        [AvaloniaFact]
        public void Apply_ABadColor_IsSkippedAndReported()
        {
            var application = Application.Current!;
            var before = Brush(application, "SurfaceCardBrush").Color;

            var skipped = ThemeColors.Apply(application.Resources, new[] { KeyValuePair.Create("SurfaceCard", "not a color") });

            Assert.Equal(new[] { "SurfaceCard" }, skipped);
            Assert.False(application.Resources.ContainsKey("SurfaceCard"));
            Assert.Equal(before, Brush(application, "SurfaceCardBrush").Color);
        }

        private static SolidColorBrush Brush(Application application, string key)
        {
            Assert.True(application.TryGetResource(key, application.ActualThemeVariant, out var value), $"The brush {key} is missing.");
            return Assert.IsType<SolidColorBrush>(value);
        }
    }
}
