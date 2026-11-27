// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Assets.Mesh;
using CMiX.Studio.Avalonia.Resources;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    public class EnumProvidersTests
    {
        [AvaloniaFact]
        public void HorizontalAlignment_Values_HoldEveryValueOnce()
        {
            Assert.Equal(Enum.GetValues<Text3DHorizontalAlignment>().OrderBy(v => v), EnumProviders.HorizontalAlignment.OrderBy(v => v));
        }

        [AvaloniaFact]
        public void ParagraphAlignment_Values_HoldEveryValueOnce()
        {
            Assert.Equal(Enum.GetValues<ParagraphAlignment>().OrderBy(v => v), EnumProviders.ParagraphAlignment.OrderBy(v => v));
        }
    }
}
