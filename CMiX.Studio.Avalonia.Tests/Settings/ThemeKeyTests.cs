// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Themes;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Settings
{
    // The keys that the code builds by name. The compiler does not check them, so this test pins them to the theme.
    public class ThemeKeyTests
    {
        // The keys of ModulatorStateToBrushConverter.
        private static IEnumerable<string> ModulatorBrushKeys()
        {
            yield return "IconMutedBrush";
            yield return "ModulatorBrush";
            yield return "ModulatorHighlightBrush";
        }

        // The keys of CategoryPalette: Category + kind, and the wheel of the composables.
        private static IEnumerable<string> CategoryColorKeys()
        {
            foreach (var category in Enum.GetValues<TreeCategory>())
                yield return CategoryPalette.ColorKey(category, 0);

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
