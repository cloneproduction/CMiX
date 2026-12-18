// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Text;
using CMiX.Studio.Avalonia.Themes;
using CMiX.UI.Themes;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Themes
{
    public class StudioIconsTests
    {
        [AvaloniaFact]
        public void Register_EveryValueOfTextHorizontalAlignment_HasARegisteredIcon()
        {
            AssertEveryValueHasAnIcon<TextHorizontalAlignment>();
        }

        [AvaloniaFact]
        public void Register_EveryValueOfText3DHorizontalAlignment_HasARegisteredIcon()
        {
            AssertEveryValueHasAnIcon<Text3DHorizontalAlignment>();
        }

        [AvaloniaFact]
        public void Register_EveryValueOfParagraphAlignment_HasARegisteredIcon()
        {
            AssertEveryValueHasAnIcon<ParagraphAlignment>();
        }

        [AvaloniaFact]
        public void Register_EveryValueOfTextAnchor_HasARegisteredIcon()
        {
            AssertEveryValueHasAnIcon<TextAnchor>();
        }

        [AvaloniaFact]
        public void Register_EveryValueOfMeshType_HasARegisteredIcon()
        {
            AssertEveryValueHasAnIcon<MeshType>();
        }

        [AvaloniaFact]
        public void Register_EveryValueOfStepDirection_HasARegisteredIcon()
        {
            AssertEveryValueHasAnIcon<StepDirection>();
        }

        private static void AssertEveryValueHasAnIcon<T>() where T : struct, Enum
        {
            StudioIcons.Register();

            foreach (var value in Enum.GetValues<T>())
            {
                Assert.True(Icons.HasValueIcon(value), $"{typeof(T).Name}.{value} has no icon.");
                Assert.True(Icons.Contains(Icons.KeyOfValue(value)), $"{typeof(T).Name}.{value} has an unknown key.");
            }
        }
    }
}
