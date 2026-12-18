// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.KeyHints;
using Xunit;

namespace CMiX.UI.Tests.KeyHints
{
    public class KeyHintSourceTests
    {
        [AvaloniaFact]
        public void Nearest_ASourceThatDoesNotApplyToThePart_GivesNull()
        {
            var part = new Border();
            var other = new Border();
            var source = new StackPanel { Children = { part, other } };
            KeyHintSource.SetHints(source, Array.Empty<KeyHint>());
            KeyHintSource.SetAppliesTo(source, at => at != part);

            Assert.Null(KeyHintSource.Nearest(part));
            Assert.Same(source, KeyHintSource.Nearest(other));
        }
    }
}
