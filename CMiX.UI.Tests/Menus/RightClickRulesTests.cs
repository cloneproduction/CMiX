// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.Menus;
using Xunit;

namespace CMiX.UI.Tests.Menus
{
    public class RightClickRulesTests
    {
        [AvaloniaFact]
        public void IsKeptBelow_ATextBoxBelowTheHost_IsTrue()
        {
            var part = new TextBox();
            var host = new Border { Child = new Border { Child = part } };

            Assert.True(RightClickRules.IsKeptBelow(part, host));
        }

        [AvaloniaFact]
        public void IsKeptBelow_APartInAControlWithASetContextMenuAndNoOpenerBelowTheHost_IsFalse()
        {
            var part = new Border();
            var host = new Border { Child = new Border { ContextMenu = new ContextMenu(), Child = part } };

            Assert.False(RightClickRules.IsKeptBelow(part, host));
        }

        [AvaloniaFact]
        public void IsKeptBelow_APartInAControlWithAnOpenerMenuBelowTheHost_IsTrue()
        {
            var part = new Border();
            var inner = new Border { Child = part };
            ContextMenuOpener.Attach(inner, () => new ContextMenu());
            var host = new Border { Child = inner };

            Assert.True(RightClickRules.IsKeptBelow(part, host));
        }

        [AvaloniaFact]
        public void IsKeptBelow_AHostWithAMenuAndAPlainPart_IsFalse()
        {
            var part = new Border();
            var host = new Border { Child = new Border { Child = part } };
            ContextMenuOpener.Attach(host, () => new ContextMenu());

            Assert.False(RightClickRules.IsKeptBelow(part, host));
            Assert.False(RightClickRules.IsKeptBelow(host, host));
        }

        [AvaloniaFact]
        public void IsKeptBelow_APartOutsideTheHost_IsFalse()
        {
            var part = new TextBox();
            var host = new Border();

            Assert.False(RightClickRules.IsKeptBelow(part, host));
        }
    }
}
