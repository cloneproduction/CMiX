// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia.Data;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Areas;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Panels
{
    // KeyToPanelChoiceConverter: the key of an area gives its PanelChoice, and a PanelChoice gives its key, never its caption.
    public class KeyToPanelChoiceConverterTests
    {
        private readonly KeyToPanelChoiceConverter converter = new();

        [Fact]
        public void Convert_TheKeySettings_GivesTheChoiceSettings()
        {
            Assert.Same(PanelChoice.Settings, converter.Convert("Settings", typeof(PanelChoice), null, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void Convert_AnUnknownKey_GivesTheTree()
        {
            Assert.Same(PanelChoice.Tree, converter.Convert("Unknown", typeof(PanelChoice), null, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void ConvertBack_TheChoiceSettings_GivesTheKeySettings()
        {
            Assert.Equal("Settings", converter.ConvertBack(PanelChoice.Settings, typeof(string), null, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void ConvertBack_NoChoice_DoesNothing()
        {
            Assert.Same(BindingOperations.DoNothing, converter.ConvertBack(null, typeof(string), null, CultureInfo.InvariantCulture));
        }
    }
}
