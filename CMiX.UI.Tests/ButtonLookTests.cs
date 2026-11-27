// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.Boolean;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // A container sets ButtonLook.Surface once. The icon buttons inside it take that value. Flat is the default.
    public class ButtonLookTests
    {
        [AvaloniaFact]
        public void Surface_Default_IsFlat()
        {
            var button = new ButtonIcon { IconKey = "Add" };
            TestWindow.Show(button, 100, 100);

            Assert.Equal(ButtonSurface.Flat, ButtonLook.GetSurface(button));
        }

        [AvaloniaFact]
        public void Surface_Inherits_FromTheContainer()
        {
            var button = new ButtonIcon { IconKey = "Add" };
            var inner = new Border { Child = button };
            var container = new StackPanel { Children = { inner } };
            ButtonLook.SetSurface(container, ButtonSurface.Raised);
            TestWindow.Show(container, 100, 100);

            Assert.Equal(ButtonSurface.Raised, ButtonLook.GetSurface(button));

            ButtonLook.SetSurface(container, ButtonSurface.Flat);
            Assert.Equal(ButtonSurface.Flat, ButtonLook.GetSurface(button));
        }
    }
}
