// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The rows of the menus, of the lists to pick from and of the search lists have one look: RowItem.
    public class RowItemTests
    {
        [AvaloniaTheory]
        [InlineData("MenuItemContext")]
        [InlineData("ButtonItem")]
        [InlineData("ContentControlRow")]
        public void Theme_EveryRow_IsBasedOnRowItem(string key)
        {
            Assert.Same(Tokens.Theme("RowItem"), Tokens.Theme(key).BasedOn);
        }
    }
}
