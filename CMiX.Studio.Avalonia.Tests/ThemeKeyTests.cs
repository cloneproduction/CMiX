// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Headless.XUnit;
using CMiX.Core.Modulation.Modulators;
using CMiX.Studio.Avalonia.Themes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The keys that the code builds by name. The compiler does not check them, so this test pins them to the theme.
    public class ThemeKeyTests
    {
        // The keys of ModulatorStateToBrushConverter: Modulator + category + (Highlight) + Brush, and the key of no modulator.
        private static IEnumerable<string> ModulatorBrushKeys()
        {
            yield return "ModulatorUnassignedBrush";

            foreach (var category in Enum.GetValues<ModulatorCategory>())
            {
                yield return $"Modulator{category}Brush";
                yield return $"Modulator{category}HighlightBrush";
            }
        }

        // The keys of CategoryPalette: Category + kind, and the wheel of the composables.
        private static IEnumerable<string> CategoryColorKeys()
        {
            foreach (var category in Enum.GetValues<TreeCategory>())
                yield return CategoryPalette.ColorKey(category);

            for (var depth = 0; depth < CategoryPalette.WheelSize; depth++)
                yield return CategoryPalette.ColorKey(TreeCategory.Composable, depth);
        }

        [AvaloniaFact]
        public void Keys_BuiltByCode_ExistInTheTheme()
        {
            var application = Application.Current!;

            foreach (var key in ModulatorBrushKeys().Concat(CategoryColorKeys()).Distinct())
                Assert.True(application.TryGetResource(key, application.ActualThemeVariant, out _), $"The theme has no resource named {key}.");
        }

        [AvaloniaFact]
        public void FromApplication_OnTheTheme_FindsTheBackground()
        {
            var palette = CategoryPalette.FromApplication();

            Assert.NotNull(palette);
        }
    }
}
